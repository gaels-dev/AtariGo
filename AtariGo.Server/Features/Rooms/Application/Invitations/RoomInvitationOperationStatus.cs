namespace AtariGo.Server.Features.Rooms.Application.Invitations;

public enum RoomInvitationOperationStatus
{
    Success,
    NotFound,
    PermissionDenied,
    NotFriends,
    RecipientOffline,
    RoomUnavailable,
    InvitationUnavailable,
    AlreadyInRoom,
    EmailAccepted,
    EmailUnconfirmed,
    EmailUnavailable,
    RateLimited
}
