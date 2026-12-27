using Microsoft.EntityFrameworkCore;

using Grpc.Core;

using AtariGo.Server.Infrastructure.Grpc;
using AtariGo.Server.Infrastructure.Concurrency;
using AtariGo.Contracts;
using AtariGo.Contracts.Diagnostics;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Features.Social.Application;
using AtariGo.Server.Infrastructure.Configuration;

namespace AtariGo.Server.Features.Sessions.Transport;

public sealed class SessionGrpcService : Session.SessionBase
{
    private readonly ISessionService _sessionService;
    private readonly ISessionConnectionRegistry _connectionRegistry;
    private readonly ILogger<SessionGrpcService> _logger;
    private readonly FriendMutationCoordinator _mutations;

    public SessionGrpcService(
        ISessionService sessionService,
        ISessionConnectionRegistry connectionRegistry,
        ILogger<SessionGrpcService> logger,
        FriendMutationCoordinator mutations)
    {
        ArgumentNullException.ThrowIfNull(sessionService);
        ArgumentNullException.ThrowIfNull(connectionRegistry);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(mutations);

        _sessionService = sessionService;
        _connectionRegistry = connectionRegistry;
        _logger = logger;
        _mutations = mutations;
    }

    private async Task<SessionConnectionLease> OpenConnectionAsync(
        string sessionToken,
        CancellationToken cancellationToken)
    {
        using AsyncOperationLease lease = await _mutations.EnterAsync(cancellationToken);
        SessionConnectionInfo? info = await _sessionService.OpenConnectionAsync(
            sessionToken, cancellationToken);
        if (info is null)
        {
            throw SessionRequestAuthentication.CreateUnauthenticatedException();
        }

        using AsyncOperationLease access = await _connectionRegistry.EnterAccessAsync(info.UserId,
            cancellationToken);
        SessionIdentity? identity = await _sessionService.ValidateSessionAsync(sessionToken,
            cancellationToken);
        if (identity is null)
        {
            throw SessionRequestAuthentication.CreateUnauthenticatedException();
        }
        SessionConnectionLease? connection = _connectionRegistry.Register(info);
        if (connection is null)
        {
            throw SessionRequestAuthentication.CreateUnauthenticatedException();
        }
        try
        {
            identity = await _sessionService.ValidateSessionAsync(sessionToken,
                cancellationToken);
            if (identity is null)
            {
                throw SessionRequestAuthentication.CreateUnauthenticatedException();
            }
            return connection;
        }
        catch
        {
            _connectionRegistry.Remove(connection);
            connection.Dispose();
            throw;
        }
    }

    private async Task RequireClientConnectionAsync(
        IAsyncStreamReader<SessionClientEvent> requestStream,
        CancellationToken cancellationToken)
    {
        bool hasInitialEvent = await requestStream.MoveNext(cancellationToken);
        if (!hasInitialEvent
            || requestStream.Current.EventCase
                != SessionClientEvent.EventOneofCase.ClientConnected)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "The real-time connection event is required."));
        }
    }

    private async Task SendPresenceSnapshotAsync(
        SessionConnectionInfo connectionInfo,
        IServerStreamWriter<SessionServerEvent> responseStream,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<FriendPresenceEntry> friends =
            _connectionRegistry.CreatePresenceSnapshot(connectionInfo);
        var snapshot = new FriendPresenceSnapshot();
        foreach (FriendPresenceEntry friend in friends)
        {
            snapshot.Friends.Add(CreateFriendPresence(friend));
        }

        await responseStream.WriteAsync(new SessionServerEvent
        {
            FriendPresenceSnapshot = snapshot
        }, cancellationToken);
    }

    private async Task RunDuplexStreamAsync(
        SessionDuplexStreams streams,
        SessionConnectionLease connection,
        CancellationToken callCancellationToken)
    {
        using CancellationTokenSource streamCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(
                callCancellationToken,
                connection.CancellationToken);
        Task receiveTask = DrainClientEventsAsync(
            streams.RequestStream,
            streamCancellation.Token);
        Task sendTask = SendQueuedEventsAsync(
            connection,
            streams.ResponseStream,
            streamCancellation.Token);

        await Task.WhenAny(receiveTask, sendTask);
        await streamCancellation.CancelAsync();
        await ObserveStreamTasksAsync(
            receiveTask,
            sendTask,
            streamCancellation.Token);
    }

    private static async Task DrainClientEventsAsync(
        IAsyncStreamReader<SessionClientEvent> requestStream,
        CancellationToken cancellationToken)
    {
        if (await requestStream.MoveNext(cancellationToken))
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument,
                "No additional client events are supported yet."));
        }
    }

    private static async Task SendQueuedEventsAsync(
        SessionConnectionLease connection,
        IServerStreamWriter<SessionServerEvent> responseStream,
        CancellationToken cancellationToken)
    {
        await foreach (SessionServerEvent serverEvent in
            connection.OutboundEvents.Reader.ReadAllAsync(cancellationToken))
        {
            await responseStream.WriteAsync(serverEvent, cancellationToken);
        }
    }

    private async Task ObserveStreamTasksAsync(
        Task receiveTask,
        Task sendTask,
        CancellationToken cancellationToken)
    {
        try
        {
            await Task.WhenAll(receiveTask, sendTask);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogInformation("Real-time session stream stopped by cancellation.");
        }
        catch (RpcException exception)
            when (cancellationToken.IsCancellationRequested
                && exception.StatusCode == StatusCode.Cancelled)
        {
            _logger.LogInformation("Real-time session RPC ended by cancellation.");
        }
        catch (IOException exception)
        {
            _logger.LogInformation("Real-time session transport ended when the client closed "
                + "the stream. {ExceptionTrace}",
                DiagnosticLogFormatter.FormatException(exception));
        }
    }

    private async Task RemoveConnectionAsync(
        SessionConnectionLease connection, bool suppressFailure)
    {
        try
        {
            bool wasCurrentConnection = _connectionRegistry.Remove(connection);
            if (wasCurrentConnection)
            {
                await _sessionService.CloseConnectionAsync(
                    connection.ConnectionInfo.SessionId,
                    CancellationToken.None);
            }
        }
        catch (DbUpdateConcurrencyException) when (suppressFailure)
        {
            _logger.LogWarning("Real-time connection cleanup had a concurrency conflict.");
        }
        catch (Exception exception) when (suppressFailure
            && DatabaseConnectionSettings.IsOperationFailure(exception))
        {
            DatabaseConnectionSettings.ReportOperationFailure(exception, _logger,
                $"Close real-time connection; SessionId: {connection.ConnectionInfo.SessionId}");
        }
        finally
        {
            connection.Dispose();
        }
    }

    private static FriendPresence CreateFriendPresence(
        FriendPresenceEntry friend)
    {
        return new FriendPresence
        {
            UserId = friend.UserId,
            UserName = friend.UserName,
            IsOnline = friend.IsOnline
        };
    }

    private RpcException TranslateDatabaseFailure(Exception exception, string operation)
    {
        DatabaseConnectionSettings.ReportOperationFailure(exception, _logger, operation);
        return new RpcException(new Status(StatusCode.Unavailable,
            DatabaseConnectionSettings.OperationFailureMessage), new Metadata
            {
                { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable }
            });
    }

    public override async Task Connect(
        IAsyncStreamReader<SessionClientEvent> requestStream,
        IServerStreamWriter<SessionServerEvent> responseStream,
        ServerCallContext context)
    {
        try
        {
            string sessionToken = SessionRequestAuthentication.GetSessionToken(context, _logger);
            await RequireClientConnectionAsync(requestStream, context.CancellationToken);
            SessionConnectionLease connection = await OpenConnectionAsync(
                sessionToken, context.CancellationToken);
            bool completed = false;
            try
            {
                await SendPresenceSnapshotAsync(
                    connection.ConnectionInfo,
                    responseStream,
                    context.CancellationToken);
                await RunDuplexStreamAsync(
                    new SessionDuplexStreams(requestStream, responseStream),
                    connection,
                    context.CancellationToken);
                if (connection.IsRevoked)
                {
                    throw SessionRequestAuthentication.CreateRevokedException(
                        connection.WasPasswordChanged);
                }
                completed = true;
            }
            catch (Exception exception) when (connection.IsRevoked
                && exception is OperationCanceledException or IOException or RpcException)
            {
                _logger.LogInformation("Real-time access revoked. UserId: {UserId}.",
                    connection.ConnectionInfo.UserId);
                throw SessionRequestAuthentication.CreateRevokedException(
                    connection.WasPasswordChanged);
            }
            finally
            {
                await RemoveConnectionAsync(connection, !completed);
            }
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Real-time session persistence had a concurrency conflict.");
            throw new RpcException(new Status(StatusCode.Aborted,
                "The session data changed during the operation."));
        }
        catch (Exception exception)
            when (DatabaseConnectionSettings.IsOperationFailure(exception))
        {
            throw TranslateDatabaseFailure(exception, context.Method);
        }
    }

    public override async Task<LogoutResponse> Logout(
        LogoutRequest request,
        ServerCallContext context)
    {
        try
        {
            await _sessionService.LogoutAsync(
                SessionRequestAuthentication.GetSessionToken(context, _logger),
                context.CancellationToken);
            return new LogoutResponse();
        }
        catch (Exception exception)
            when (DatabaseConnectionSettings.IsOperationFailure(exception))
        {
            throw TranslateDatabaseFailure(exception, context.Method);
        }
    }
}
