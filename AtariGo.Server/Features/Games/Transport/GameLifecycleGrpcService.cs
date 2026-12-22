using Grpc.Core;

using AtariGo.Server.Infrastructure.Grpc;
using AtariGo.Contracts;
using AtariGo.Contracts.Diagnostics;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Transport;

namespace AtariGo.Server.Features.Games.Transport;

public sealed class GameLifecycleGrpcService : GameLifecycle.GameLifecycleBase
{
    private readonly IGameLifecycleService _gameLifecycle;
    private readonly ISessionService _sessionService;

    private readonly ILogger<GameLifecycleGrpcService> _logger;

    public GameLifecycleGrpcService(
        IGameLifecycleService gameLifecycle,
        ISessionService sessionService,
        ILogger<GameLifecycleGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
        ArgumentNullException.ThrowIfNull(gameLifecycle);
        ArgumentNullException.ThrowIfNull(sessionService);

        _gameLifecycle = gameLifecycle;
        _sessionService = sessionService;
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
}
