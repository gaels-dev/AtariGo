using Grpc.Core;

using AtariGo.Server.Infrastructure.Grpc;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Features.Moderation.Transport;
using AtariGo.Contracts;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Application.Invitations;

namespace AtariGo.Server.Features.Rooms.Transport;

public sealed class RoomInvitationsGrpcService : RoomInvitations.RoomInvitationsBase
{
    private const int InboxRoomId = 0;
    private const int MaximumCultureNameLength = 64;

    private readonly ISessionService _sessions;
    private readonly IRoomInvitationsService _roomInvitationsService;
    private readonly IRoomsService _roomsService;
    private readonly ILogger<RoomInvitationsGrpcService> _logger;
    private readonly IAccountSanctionService _sanctions;

    public RoomInvitationsGrpcService(
        ISessionService sessions,
        IRoomInvitationsService invitations,
        IRoomsService rooms,
        IAccountSanctionService sanctions,
        ILogger<RoomInvitationsGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(sessions);
        ArgumentNullException.ThrowIfNull(invitations);
        ArgumentNullException.ThrowIfNull(rooms);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(sanctions);
        _sessions = sessions;
        _roomInvitationsService = invitations;
        _roomsService = rooms;
        _logger = logger;
        _sanctions = sanctions;
    }

    private async Task<LobbyParticipant> AuthenticateAsync(ServerCallContext context)
    {
        try
        {
            SessionIdentity? identity = await _sessions.ValidateSessionAsync(
                SessionRequestAuthentication.GetSessionToken(context, _logger),
                context.CancellationToken);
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

    private RoomInvitationEntry RequireInvitation(RoomInvitationResult result)
    {
        _logger.LogInformation(
            "Room invitation {InvitationId} for room {RoomId}: {Status}.",
            result.Invitation?.InvitationId, result.Invitation?.RoomId, result.Status);
        if (result.Status != RoomInvitationOperationStatus.Success)
        {
            StatusCode code = result.Status switch
            {
                RoomInvitationOperationStatus.NotFound => StatusCode.NotFound,
                RoomInvitationOperationStatus.PermissionDenied => StatusCode.PermissionDenied,
                RoomInvitationOperationStatus.NotFriends => StatusCode.PermissionDenied,
                _ => StatusCode.FailedPrecondition
            };
            throw new RpcException(new Status(code, result.Status.ToString()));
        }

        return result.Invitation
            ?? throw new InvalidOperationException("Invitation result is missing.");
    }

    private static RoomInvitation MapInvitation(RoomInvitationEntry entry)
    {
        return new RoomInvitation
        {
            InvitationId = entry.InvitationId,
            RoomId = entry.RoomId,
            RoomCode = entry.RoomCode,
            SenderUserId = entry.Sender.UserId,
            SenderName = entry.Sender.UserName,
            RecipientUserId = entry.Recipient.UserId,
            RecipientName = entry.Recipient.UserName,
            ExpiresAtUnixMilliseconds = entry.ExpiresAt.ToUnixTimeMilliseconds(),
            State = MapState(entry.State)
        };
    }

    private static RoomInvitationState MapState(RoomInvitationStatus invitationStatus)
    {
        return invitationStatus switch
        {
            RoomInvitationStatus.Pending => RoomInvitationState.Pending,
            RoomInvitationStatus.Accepted => RoomInvitationState.Accepted,
            RoomInvitationStatus.Rejected => RoomInvitationState.Rejected,
            RoomInvitationStatus.Cancelled => RoomInvitationState.Cancelled,
            RoomInvitationStatus.Expired => RoomInvitationState.Expired,
            _ => RoomInvitationState.Unavailable
        };
    }

    private static RoomInvitationDeliveryStatus MapDelivery(RoomInvitationResult result)
    {
        return result.Status switch
        {
            RoomInvitationOperationStatus.EmailAccepted =>
                RoomInvitationDeliveryStatus.EmailAccepted,
            RoomInvitationOperationStatus.EmailUnconfirmed =>
                RoomInvitationDeliveryStatus.EmailUnconfirmed,
            RoomInvitationOperationStatus.EmailUnavailable =>
                RoomInvitationDeliveryStatus.EmailUnavailable,
            RoomInvitationOperationStatus.RateLimited => RoomInvitationDeliveryStatus.RateLimited,
            _ => RoomInvitationDeliveryStatus.InApp
        };
    }

    public override async Task<SendRoomInvitationResponse> SendRoomInvitation(
        SendRoomInvitationRequest request, ServerCallContext context)
    {
        try
        {
            LobbyParticipant sender = await AuthenticateAsync(context);
            if (request.RoomId <= 0 || request.RecipientUserId <= 0
                || !Enum.IsDefined(request.DeliveryChannel)
                || request.CultureName.Length > MaximumCultureNameLength)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "InvalidInvitation"));
            }
            var command = new SendRoomInvitationCommand(request.RoomId, request.RecipientUserId)
            {
                SendByEmail = request.DeliveryChannel == RoomInvitationDeliveryChannel.Email,
                CultureName = request.CultureName
            };
            RoomInvitationResult result = await _roomInvitationsService.SendAsync(
                command, sender, context.CancellationToken);
            _logger.LogInformation("Invitation send in room {RoomId}: {Status}.",
                request.RoomId, result.Status);
            var response = new SendRoomInvitationResponse
            {
                DeliveryStatus = MapDelivery(result),
                RetryAfterSeconds = result.RetryAfterSeconds
            };
            if (result.Status == RoomInvitationOperationStatus.Success)
            {
                response.Invitation = MapInvitation(RequireInvitation(result));
            }
            else if (result.Status is RoomInvitationOperationStatus.EmailAccepted
                or RoomInvitationOperationStatus.EmailUnconfirmed
                or RoomInvitationOperationStatus.EmailUnavailable
                or RoomInvitationOperationStatus.RateLimited)
            {
                if (result.Invitation is not null)
                {
                    response.Invitation = MapInvitation(result.Invitation);
                }
            }
            else
            {
                RequireInvitation(result);
            }
            return response;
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

    public override async Task<ListRoomInvitationsResponse> ListRoomInvitations(
        ListRoomInvitationsRequest request, ServerCallContext context)
    {
        LobbyParticipant user = await AuthenticateAsync(context);
        var response = new ListRoomInvitationsResponse();
        int? roomId = request.RoomId == InboxRoomId ? null : request.RoomId;
        response.Invitations.AddRange(_roomsService.ListRoomInvitations(user.UserId, roomId)
            .Select(MapInvitation));
        return response;
    }

    public override async Task<RespondRoomInvitationResponse> RespondRoomInvitation(
        RespondRoomInvitationRequest request, ServerCallContext context)
    {
        try
        {
            LobbyParticipant recipient = await AuthenticateAsync(context);
            if (request.Accept)
            {
                AccountSuspension? suspension = await _sanctions.FindActiveSuspensionAsync(
                    recipient.UserId, context.CancellationToken);
                if (suspension is not null)
                {
                    throw AccountSanctionGrpcErrors.CreateAccountSuspended(suspension);
                }
            }
            var command = new RespondRoomInvitationCommand(request.InvitationId, request.Accept);
            RoomInvitationResult result = await _roomInvitationsService.RespondAsync(
                command, recipient, context.CancellationToken);
            var response = new RespondRoomInvitationResponse
            {
                Invitation = MapInvitation(RequireInvitation(result))
            };
            if (result.Room is not null)
            {
                response.Room = RoomGrpcMapping.MapRoom(result.Room);
            }

            return response;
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

    public override async Task<CancelRoomInvitationResponse> CancelRoomInvitation(
        CancelRoomInvitationRequest request, ServerCallContext context)
    {
        LobbyParticipant sender = await AuthenticateAsync(context);
        RoomInvitationResult result = _roomsService.CancelRoomInvitation(
            request.InvitationId, sender.UserId);
        return new CancelRoomInvitationResponse
        {
            Invitation = MapInvitation(RequireInvitation(result))
        };
    }
}
