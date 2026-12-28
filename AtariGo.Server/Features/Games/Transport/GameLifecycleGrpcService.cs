using Grpc.Core;

using AtariGo.Server.Infrastructure.Grpc;
using AtariGo.Contracts;
using AtariGo.Contracts.Diagnostics;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Features.Moderation.Transport;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Transport;

namespace AtariGo.Server.Features.Games.Transport;

public sealed class GameLifecycleGrpcService : GameLifecycle.GameLifecycleBase
{
    private readonly IGameLifecycleService _gameLifecycle;
    private readonly ISessionService _sessionService;
    private readonly IAccountSanctionService _sanctions;

    private readonly ILogger<GameLifecycleGrpcService> _logger;

    public GameLifecycleGrpcService(
        IGameLifecycleService gameLifecycle,
        ISessionService sessionService,
        IAccountSanctionService sanctions,
        ILogger<GameLifecycleGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
        ArgumentNullException.ThrowIfNull(gameLifecycle);
        ArgumentNullException.ThrowIfNull(sessionService);

        _gameLifecycle = gameLifecycle;
        _sessionService = sessionService;
        ArgumentNullException.ThrowIfNull(sanctions);
        _sanctions = sanctions;
    }

    public override async Task<StartGameResponse> StartGame(
        StartGameRequest request,
        ServerCallContext context)
    {
        try
        {
            string token = SessionRequestAuthentication.GetSessionToken(context, _logger);
            SessionIdentity? identity = await _sessionService.ValidateSessionAsync(
                token, context.CancellationToken);
            if (identity is null)
            {
                throw SessionRequestAuthentication.CreateUnauthenticatedException();
            }

            var command = new RoomStartRequest(request.RoomId, request.ExpectedRoomVersion,
                identity.UserId)
            {
                RequirePlayerConfirmation = true
            };
            RoomOperationResult result = await _gameLifecycle.StartGameAsync(
                command, context.CancellationToken);
            await EnsureStartAccessAsync(result, identity.UserId, context.CancellationToken);
            RoomSnapshot room = RoomGrpcMapping.MapRoom(result);
            var response = new StartGameResponse
            {
                GameId = room.GameId,
                BoardConfig = room.Configuration,
                State = room.State
            };
            response.Players.AddRange(room.Participants);
            return response;
        }
        catch (PrivateGameConfirmationException exception)
        {
            _logger.LogError("Saved private game {GameId} could not be confirmed for room "
                + "{RoomId}. {ExceptionTrace}", exception.GameId, request.RoomId,
                DiagnosticLogFormatter.FormatException(exception));
            throw new RpcException(new Status(StatusCode.Unavailable,
                "The game could not be started. Try again."));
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

    private async Task EnsureStartAccessAsync(RoomOperationResult result, int userId,
        CancellationToken cancellationToken)
    {
        if (result.Status != RoomOperationStatus.AccountRestricted)
        {
            return;
        }
        AccountSuspension? suspension = await _sanctions.FindActiveSuspensionAsync(
            userId, cancellationToken);
        if (suspension is not null)
        {
            throw AccountSanctionGrpcErrors.CreateAccountSuspended(suspension);
        }
        throw AccountSanctionGrpcErrors.CreateParticipantSuspended();
    }
}
