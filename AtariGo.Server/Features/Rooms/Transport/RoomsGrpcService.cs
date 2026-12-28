using Grpc.Core;

using AtariGo.Server.Features.Moderation.Transport;
using AtariGo.Server.Infrastructure.Grpc;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Contracts;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Features.Rooms.Transport;

public sealed class RoomsGrpcService : AtariGo.Contracts.Rooms.RoomsBase
{
    private readonly IRoomsService _roomsService;
    private readonly ISessionService _sessionService;
    private readonly IAccountSanctionService _sanctions;
    private readonly ILogger<RoomsGrpcService> _logger;

    public RoomsGrpcService(
        IRoomsService roomsService,
        ISessionService sessionService,
        IAccountSanctionService sanctions,
        ILogger<RoomsGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(roomsService);
        ArgumentNullException.ThrowIfNull(sessionService);
        ArgumentNullException.ThrowIfNull(sanctions);

        _roomsService = roomsService;
        _sessionService = sessionService;
        _sanctions = sanctions;
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    private async Task<LobbyParticipant> GetParticipantAsync(ServerCallContext context)
    {
        try
        {
            string sessionToken = SessionRequestAuthentication.GetSessionToken(context, _logger);
            SessionIdentity? identity = await _sessionService.ValidateSessionAsync(
                sessionToken, context.CancellationToken);
            if (identity is null)
            {
                throw SessionRequestAuthentication.CreateUnauthenticatedException();
            }

            return new LobbyParticipant(identity.UserId, identity.UserName);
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

    private async Task EnsureGameAccessAsync(int userId, CancellationToken cancellationToken)
    {
        try
        {
            AccountSuspension? suspension = await _sanctions.FindActiveSuspensionAsync(
                userId, cancellationToken);
            if (suspension is not null)
            {
                throw AccountSanctionGrpcErrors.CreateAccountSuspended(suspension);
            }
        }
        catch (Exception exception)
            when (DatabaseConnectionSettings.IsOperationFailure(exception))
        {
            DatabaseConnectionSettings.ReportOperationFailure(exception, _logger,
                "Check account suspension before room access");
            throw new RpcException(new Status(StatusCode.Unavailable,
                DatabaseConnectionSettings.OperationFailureMessage), new Metadata
                {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable }
                });
        }
    }

    public override async Task<CreatePrivateRoomResponse> CreatePrivateRoom(
        CreatePrivateRoomRequest request,
        ServerCallContext context)
    {
        LobbyParticipant host = await GetParticipantAsync(context);
        await EnsureGameAccessAsync(host.UserId, context.CancellationToken);
        if (request.Configuration is null)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument, "Room configuration is required."));
        }

        var configuration = new LobbyConfiguration(
            request.Configuration.CaptureGoal,
            request.Configuration.GameTimeSeconds,
            request.Configuration.TurnTimeSeconds);
        RoomOperationResult result = _roomsService.CreatePrivateRoom(host, configuration);
        return new CreatePrivateRoomResponse
        {
            Room = RoomGrpcMapping.MapRoom(result)
        };
    }

    public override async Task<JoinRoomResponse> JoinRoom(
        JoinRoomRequest request,
        ServerCallContext context)
    {
        LobbyParticipant participant = await GetParticipantAsync(context);
        await EnsureGameAccessAsync(participant.UserId, context.CancellationToken);
        var locator = new RoomLocator(request.RoomId, request.InvitationCode);
        RoomOperationResult result = _roomsService.JoinRoom(participant, locator);
        PrivateRoom room = RoomGrpcMapping.RequireRoom(result);
        return new JoinRoomResponse
        {
            Room = RoomGrpcMapping.MapRoom(room),
            AssignedParticipant = RoomGrpcMapping.MapParticipant(
                participant, room.Host.UserId == participant.UserId)
        };
    }

    public override async Task<LeaveRoomResponse> LeaveRoom(
        LeaveRoomRequest request,
        ServerCallContext context)
    {
        LobbyParticipant participant = await GetParticipantAsync(context);
        RoomOperationResult result = _roomsService.LeaveRoom(participant.UserId, request.RoomId);
        return new LeaveRoomResponse
        {
            UpdatedRoom = RoomGrpcMapping.MapRoom(result)
        };
    }

    public override async Task WatchRoom(
        WatchRoomRequest request,
        IServerStreamWriter<RoomSnapshot> responseStream,
        ServerCallContext context)
    {
        LobbyParticipant participant = await GetParticipantAsync(context);
        var observation = new RoomObservation(
            participant.UserId, request.RoomId, request.FromVersion);
        await foreach (RoomOperationResult result in _roomsService.WatchRoomAsync(
            observation, context.CancellationToken))
        {
            PrivateRoom room = RoomGrpcMapping.RequireRoom(result);
            await GetParticipantAsync(context);
            await responseStream.WriteAsync(
                RoomGrpcMapping.MapRoom(room), context.CancellationToken);
        }
    }

    public override async Task<ConfirmRoomStartResponse> ConfirmRoomStart(
        ConfirmRoomStartRequest request, ServerCallContext context)
    {
        LobbyParticipant participant = await GetParticipantAsync(context);
        if (!Guid.TryParseExact(request.AttemptId, "N", out Guid attemptId))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                "Invalid start attempt."));
        }

        RoomOperationStatus status = _roomsService.ConfirmStart(request.RoomId, attemptId,
            participant.UserId);
        if (status != RoomOperationStatus.Success)
        {
            throw RoomGrpcMapping.CreateRoomFailure(status);
        }
        return new ConfirmRoomStartResponse();
    }

    public override async Task<UpdateRoomConfigurationResponse> UpdateRoomConfiguration(
        UpdateRoomConfigurationRequest request,
        ServerCallContext context)
    {
        LobbyParticipant participant = await GetParticipantAsync(context);
        if (request.Configuration is null)
        {
            throw new RpcException(new Status(
                StatusCode.InvalidArgument, "Room configuration is required."));
        }

        var configuration = new LobbyConfiguration(
            request.Configuration.CaptureGoal,
            request.Configuration.GameTimeSeconds,
            request.Configuration.TurnTimeSeconds);
        var command = new UpdateRoomConfigurationCommand(
            request.RoomId, configuration, request.ExpectedVersion);
        RoomOperationResult result = _roomsService.UpdateRoomConfiguration(
            command, participant.UserId);
        _logger.LogInformation(
            "Room configuration request for room {RoomId} by user {UserId}: {Status}.",
            request.RoomId, participant.UserId, result.Status);
        return new UpdateRoomConfigurationResponse { Room = RoomGrpcMapping.MapRoom(result) };
    }
}
