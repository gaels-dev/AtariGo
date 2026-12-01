using Microsoft.EntityFrameworkCore;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Matchmaking;
using AtariGo.Server.Application.Sessions;
using SessionSnapshotModel = AtariGo.Server.Application.Games.GameSessionSnapshot;
using ProtoSessionSnapshot = AtariGo.Contracts.GameSessionSnapshot;
using ProtoChatRejectionReason = AtariGo.Contracts.ChatMessageRejectionReason;
using DomainChatRejectionReason = AtariGo.Server.Application.Games.ChatMessageRejectionReason;
using AtariGo.Server.Configuration;

namespace AtariGo.Server.Services;

public sealed class GameSessionGrpcService : GameSession.GameSessionBase
{
    private readonly IGameSessionCatalog _gameSessionCatalog;
    private readonly GameCoordinator _coordinator;
    private readonly IGuestIdentityRegistry _guestIdentityRegistry;
    private readonly ISessionService _sessionService;
    private readonly ILogger<GameSessionGrpcService> _logger;

    public GameSessionGrpcService(
        IGameSessionCatalog gameSessionCatalog,
        GameCoordinator gameCoordinator,
        IGuestIdentityRegistry guestIdentityRegistry,
        ISessionService sessionService,
        ILogger<GameSessionGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(gameSessionCatalog);
        ArgumentNullException.ThrowIfNull(gameCoordinator);
        ArgumentNullException.ThrowIfNull(guestIdentityRegistry);
        ArgumentNullException.ThrowIfNull(sessionService);
        ArgumentNullException.ThrowIfNull(logger);
        _gameSessionCatalog = gameSessionCatalog;
        _coordinator = gameCoordinator;
        _guestIdentityRegistry = guestIdentityRegistry;
        _sessionService = sessionService;
        _logger = logger;
    }

    private async Task<GameSessionConnection> OpenConnectionAsync(
        IAsyncStreamReader<GameSessionClientEvent> requestStream, ServerCallContext context)
    {
        GameSessionClientEvent joinEvent = await ReadJoinEventAsync(
            requestStream, context.CancellationToken);
        GameSessionPlayerRequest request = await IdentifyPlayerAsync(joinEvent.JoinGame.GameId,
            context);
        GameSessionDefinition definition = await FindGameAsync(request, context.CancellationToken);
        GameSessionConnection connection = await _coordinator.ConnectAsync(definition,
            context.CancellationToken);
        try
        {
            await RevalidatePlayerAsync(request, context);
            return connection;
        }
        catch
        {
            await CloseConnectionAsync(connection, true);
            throw;
        }
    }

    private async Task RevalidatePlayerAsync(GameSessionPlayerRequest request,
        ServerCallContext context)
    {
        if (request.UserId is null)
        {
            string credential = SessionRequestAuthentication.GetGuestCredential(context, _logger)
                ?? throw SessionRequestAuthentication.RejectAccess(context, _logger,
                    "The guest credential is missing during revalidation.");
            if (_guestIdentityRegistry.Find(credential)?.GuestId != request.GuestIdentityId)
            {
                throw SessionRequestAuthentication.CreateUnauthenticatedException();
            }
            return;
        }
        string token = SessionRequestAuthentication.GetSessionToken(context, _logger);
        SessionIdentity? identity = await _sessionService.ValidateSessionAsync(token,
            context.CancellationToken);
        if (identity is null)
        {
            throw SessionRequestAuthentication.CreateUnauthenticatedException();
        }
    }

    private static async Task<GameSessionClientEvent> ReadJoinEventAsync(
        IAsyncStreamReader<GameSessionClientEvent> requestStream,
        CancellationToken cancellationToken)
    {
        bool hasEvent = await requestStream.MoveNext(cancellationToken);
        if (!hasEvent
            || requestStream.Current.EventCase
                != GameSessionClientEvent.EventOneofCase.JoinGame
            || requestStream.Current.JoinGame.GameId <= 0)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "The game session requires a valid join event."));
        }

        return requestStream.Current;
    }

    private async Task<GameSessionPlayerRequest> IdentifyPlayerAsync(
        long gameId,
        ServerCallContext context)
    {
        string? guestCredential = SessionRequestAuthentication.GetGuestCredential(context, _logger);
        if (guestCredential is not null)
        {
            return IdentifyGuest(gameId, guestCredential);
        }

        return await IdentifyRegisteredPlayerAsync(
            gameId,
            context,
            context.CancellationToken);
    }

    private GameSessionPlayerRequest IdentifyGuest(
        long gameId,
        string guestCredential)
    {
        GuestIdentity? identity = _guestIdentityRegistry.Find(guestCredential);
        if (identity is null)
        {
            throw SessionRequestAuthentication.CreateUnauthenticatedException();
        }

        return new GameSessionPlayerRequest(gameId, null, identity.GuestId);
    }

    private async Task<GameSessionPlayerRequest> IdentifyRegisteredPlayerAsync(
        long gameId,
        ServerCallContext context,
        CancellationToken cancellationToken)
    {
        string sessionToken = SessionRequestAuthentication.GetSessionToken(context, _logger);
        SessionIdentity? identity = await _sessionService.ValidateSessionAsync(
            sessionToken,
            cancellationToken);
        if (identity is null)
        {
            throw SessionRequestAuthentication.CreateUnauthenticatedException();
        }

        return new GameSessionPlayerRequest(gameId, identity.UserId, null);
    }

    private async Task<GameSessionDefinition> FindGameAsync(
        GameSessionPlayerRequest playerRequest,
        CancellationToken cancellationToken)
    {
        GameSessionDefinition? definition = await _gameSessionCatalog.FindForPlayerAsync(
            playerRequest,
            cancellationToken);

        if (definition is null)
        {
            throw new RpcException(new Status(
                StatusCode.PermissionDenied,
                "The game session is unavailable to this player."));
        }

        return definition;
    }

    private async Task RunDuplexStreamAsync(
        GameSessionStreamContext streamContext,
        GameSessionConnection connection)
    {
        using CancellationTokenSource streamCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(
                streamContext.CancellationToken, connection.RevocationToken);
        Task receiveTask = ReceiveClientEventsAsync(
            streamContext.RequestStream,
            connection,
            streamCancellation.Token);
        Task sendTask = SendSessionEventsAsync(
            connection,
            streamContext.ResponseStream,
            streamCancellation.Token);
        Task completedTask = await Task.WhenAny(receiveTask, sendTask);
        Task remainingTask = ReferenceEquals(completedTask, receiveTask)
            ? sendTask
            : receiveTask;
        try
        {
            await completedTask;
            if (connection.IsGracefulClosure && ReferenceEquals(completedTask, receiveTask))
            {
                connection.CompleteOutput();
                await sendTask;
            }
        }
        finally
        {
            await streamCancellation.CancelAsync();
            await ObserveCancelledTaskAsync(
                remainingTask,
                completedTask,
                streamCancellation.Token);
        }
    }

    private async Task ReceiveClientEventsAsync(
        IAsyncStreamReader<GameSessionClientEvent> requestStream,
        GameSessionConnection connection,
        CancellationToken cancellationToken)
    {
        while (await requestStream.MoveNext(cancellationToken))
        {
            GameSessionClientEvent clientEvent = requestStream.Current;
            if (clientEvent.EventCase
                == GameSessionClientEvent.EventOneofCase.SendChatMessage)
            {
                await _coordinator.PublishChatMessageAsync(
                    connection,
                    clientEvent.SendChatMessage.Text,
                    cancellationToken);
                continue;
            }

            if (clientEvent.EventCase
                == GameSessionClientEvent.EventOneofCase.AcknowledgeTurn)
            {
                await _coordinator.AcknowledgeTurnAsync(connection,
                    clientEvent.AcknowledgeTurn.Version, cancellationToken);
                continue;
            }

            if (clientEvent.EventCase == GameSessionClientEvent.EventOneofCase.ConfirmGameEntry)
            {
                await _coordinator.ConfirmPublicEntryAsync(connection, cancellationToken);
                continue;
            }

            GameActionCommand command = MapAction(clientEvent);
            await _coordinator.ProcessAsync(connection, command, cancellationToken);
        }
        cancellationToken.ThrowIfCancellationRequested();
        connection.IsGracefulClosure = true;
    }

    private static GameActionCommand MapAction(GameSessionClientEvent clientEvent)
    {
        if (clientEvent.EventCase == GameSessionClientEvent.EventOneofCase.SubmitMove)
        {
            SubmitGameMove move = clientEvent.SubmitMove;
            return new GameActionCommand
            {
                ActionId = move.ActionId,
                ExpectedVersion = move.ExpectedVersion,
                Row = move.Row,
                Column = move.Column
            };
        }
        if (clientEvent.EventCase == GameSessionClientEvent.EventOneofCase.Surrender)
        {
            return new GameActionCommand
            {
                ActionId = clientEvent.Surrender.ActionId,
                IsSurrender = true
            };
        }
        throw new RpcException(new Status(StatusCode.InvalidArgument,
            "The game action is unsupported."));
    }

    private static async Task SendSessionEventsAsync(
        GameSessionConnection connection,
        IServerStreamWriter<GameSessionServerEvent> responseStream,
        CancellationToken cancellationToken)
    {
        await foreach (GameSessionDelivery delivery in
            connection.Events.ReadAllAsync(cancellationToken))
        {
            GameSessionServerEvent serverEvent = MapDelivery(delivery);
            await responseStream.WriteAsync(serverEvent, cancellationToken);
        }
    }

    private async Task ObserveCancelledTaskAsync(
        Task task,
        Task completedTask,
        CancellationToken cancellationToken)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogDebug("The paired game stream task stopped after cancellation.");
        }
        catch (RpcException exception)
            when (cancellationToken.IsCancellationRequested
                && exception.StatusCode == StatusCode.Cancelled)
        {
            _logger.LogDebug("The paired game RPC stopped after cancellation.");
        }
        catch (Exception exception) when (completedTask.IsFaulted
            && DatabaseConnectionSettings.IsOperationFailure(exception))
        {
            DatabaseConnectionSettings.ReportOperationFailure(exception, _logger,
                "Process the paired game stream task");
        }
        catch (Exception exception) when (completedTask.IsFaulted)
        {
            _logger.LogWarning("The paired game stream also failed with {ErrorType}.",
                exception.GetType().Name);
        }
    }

    private static GameSessionServerEvent MapDelivery(GameSessionDelivery delivery)
    {
        if (delivery.ActionResult is GameActionResult action)
        {
            return new GameSessionServerEvent
            {
                ActionResult = new GameActionResponse
                {
                    ActionId = action.ActionId,
                    IsAccepted = action.IsAccepted,
                    Rejection = action.Rejection,
                    Version = action.Version
                }
            };
        }

        if (delivery.Snapshot is not null)
        {
            return new GameSessionServerEvent
            {
                Snapshot = MapSnapshot(delivery.Snapshot)
            };
        }

        if (delivery.ChatMessage is not null)
        {
            return new GameSessionServerEvent
            {
                ChatMessage = MapChatMessage(
                    delivery.ChatMessage,
                    delivery.RecipientPlayerKey)
            };
        }

        if (delivery.RejectionReason is DomainChatRejectionReason rejectionReason)
        {
            return new GameSessionServerEvent
            {
                ChatMessageRejected = new ChatMessageRejected
                {
                    Reason = MapRejectionReason(rejectionReason)
                }
            };
        }

        throw new InvalidOperationException(
            "The game session delivery does not contain an event.");
    }

    private static ProtoSessionSnapshot MapSnapshot(
        SessionSnapshotModel snapshot)
    {
        ProtoSessionSnapshot responseSnapshot = new ProtoSessionSnapshot
        {
            GameId = snapshot.GameId,
            BoardSize = snapshot.BoardSize,
            CaptureGoal = snapshot.CaptureGoal,
            TurnTimeSeconds = snapshot.TurnTimeSeconds,
            PlayerName = snapshot.Player.DisplayName,
            PlayerStoneColor = snapshot.Player.StoneColor,
            OpponentName = snapshot.Opponent.DisplayName,
            OpponentStoneColor = snapshot.Opponent.StoneColor,
            OpponentConnected = snapshot.OpponentConnected,
            OpponentDisconnected = snapshot.OpponentDisconnected,
            MaximumChatMessageLength = snapshot.MaximumChatMessageLength,
            EntryConfirmationRequired = snapshot.RequiresEntryConfirmation
        };
        foreach (GameSessionBoardCell cell in snapshot.Cells)
        {
            responseSnapshot.Cells.Add(MapCell(cell));
        }

        foreach (GameSessionChatMessage chatMessage in snapshot.ChatHistory)
        {
            responseSnapshot.ChatHistory.Add(MapChatMessage(
                chatMessage,
                snapshot.Player.PlayerKey));
        }

        GameSessionGameplayMapping.Apply(responseSnapshot, snapshot, snapshot.ServerTimeUtc);
        return responseSnapshot;
    }

    private static GameChatMessage MapChatMessage(
        GameSessionChatMessage chatMessage,
        string recipientPlayerKey)
    {
        return new GameChatMessage
        {
            SenderName = chatMessage.SenderName,
            Text = chatMessage.Text,
            SentAtUnixMilliseconds = chatMessage.SentAtUnixMilliseconds,
            IsSender = chatMessage.SenderPlayerKey == recipientPlayerKey
        };
    }

    private static ProtoChatRejectionReason MapRejectionReason(
        DomainChatRejectionReason reason)
    {
        return reason switch
        {
            DomainChatRejectionReason.Empty => ProtoChatRejectionReason.Empty,
            DomainChatRejectionReason.TooLong => ProtoChatRejectionReason.TooLong,
            DomainChatRejectionReason.Muted => ProtoChatRejectionReason.Muted,
            DomainChatRejectionReason.GuestNotAllowed
                => ProtoChatRejectionReason.GuestNotAllowed,
            _ => ProtoChatRejectionReason.Unspecified
        };
    }

    private static GameBoardCell MapCell(GameSessionBoardCell cell)
    {
        return new GameBoardCell
        {
            Row = cell.Row,
            Column = cell.Column,
            Stone = MapStone(cell.Stone)
        };
    }

    private static GameStoneState MapStone(string stone)
    {
        if (stone == GameSessionRules.BlackStoneColor)
        {
            return GameStoneState.Black;
        }

        if (stone == GameSessionRules.WhiteStoneColor)
        {
            return GameStoneState.White;
        }

        return GameStoneState.Empty;
    }

    private static void RequireActiveConnection(GameSessionConnection connection)
    {
        if (connection.IsRevoked)
        {
            throw SessionRequestAuthentication.CreateRevokedException();
        }
        if (connection.IsReplaced)
        {
            throw new RpcException(new Status(StatusCode.AlreadyExists,
                "This player opened a newer game connection."));
        }
    }

    private static bool IsClientCancellation(Exception exception,
        CancellationToken cancellationToken)
    {
        return cancellationToken.IsCancellationRequested
            && exception is OperationCanceledException or IOException
                or RpcException { StatusCode: StatusCode.Cancelled };
    }

    private void LogClientCancellation(Exception exception, long? gameId)
    {
        switch (exception)
        {
            case OperationCanceledException:
                _logger.LogDebug("Game session stream closed by client. GameId: {GameId}", gameId);
                break;
            case RpcException:
                _logger.LogDebug("Game session RPC cancelled by client. GameId: {GameId}", gameId);
                break;
            default:
                _logger.LogDebug(exception,
                    "Game session transport closed by client. GameId: {GameId}", gameId);
                break;
        }
    }

    private async Task CloseConnectionAsync(GameSessionConnection? connection,
        bool suppressFailure)
    {
        if (connection is null)
        {
            return;
        }
        try
        {
            await _coordinator.DisconnectAsync(connection);
        }
        catch (DbUpdateConcurrencyException) when (suppressFailure)
        {
            _logger.LogWarning("Game disconnection had a concurrency conflict during cleanup.");
        }
        catch (Exception exception) when (suppressFailure
            && DatabaseConnectionSettings.IsOperationFailure(exception))
        {
            DatabaseConnectionSettings.ReportOperationFailure(exception, _logger,
                $"Persist game disconnection; GameId: {connection.GameId}");
        }
        finally
        {
            connection.Dispose();
        }
    }

    public override async Task Connect(
        IAsyncStreamReader<GameSessionClientEvent> requestStream,
        IServerStreamWriter<GameSessionServerEvent> responseStream,
        ServerCallContext context)
    {
        try
        {
            GameSessionConnection? connection = null;
            bool completed = false;
            try
            {
                connection = await OpenConnectionAsync(requestStream, context);
                GameSessionStreamContext streamContext = new GameSessionStreamContext(
                    requestStream,
                    responseStream,
                    context.CancellationToken);
                await RunDuplexStreamAsync(streamContext, connection);
                RequireActiveConnection(connection);
                completed = true;
            }
            catch (Exception exception) when (connection?.IsRevoked == true
                && exception is OperationCanceledException or IOException or RpcException)
            {
                _logger.LogInformation("Game access revoked. GameId: {GameId}.", connection.GameId);
                throw SessionRequestAuthentication.CreateRevokedException();
            }
            catch (TimeoutException)
            {
                _logger.LogInformation("Game reconnection grace expired. GameId: {GameId}.",
                    connection?.GameId);
                throw new RpcException(new Status(StatusCode.FailedPrecondition,
                    "The game reconnection period expired."));
            }
            catch (Exception exception)
                when (IsClientCancellation(exception, context.CancellationToken))
            {
                LogClientCancellation(exception, connection?.GameId);
            }
            catch (IOException exception)
            {
                _logger.LogDebug(exception, "Game transport failed. GameId: {GameId}.",
                    connection?.GameId);
                _logger.LogWarning("Game transport failed with {ErrorType}. GameId: {GameId}",
                    exception.GetType().Name, connection?.GameId);
                throw new RpcException(new Status(StatusCode.Unavailable,
                    "The game connection was interrupted. Reconnect to recover its result."));
            }
            finally
            {
                await CloseConnectionAsync(connection, !completed);
            }
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Game persistence had a concurrency conflict. "
                + "Operation: {Operation}.",
                context.Method);
            throw new RpcException(new Status(StatusCode.Aborted,
                "The game data changed during the operation."));
        }
        catch (Exception exception)
            when (DatabaseConnectionSettings.IsOperationFailure(exception))
        {
            DatabaseConnectionSettings.ReportOperationFailure(exception, _logger, context.Method);
            throw new RpcException(new Status(StatusCode.Unavailable,
                DatabaseConnectionSettings.OperationFailureMessage), new Metadata
                {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable }
                });
        }
    }
}
