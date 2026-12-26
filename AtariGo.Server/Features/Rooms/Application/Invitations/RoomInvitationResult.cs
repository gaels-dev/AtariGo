using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Features.Rooms.Application.Invitations;

public sealed record RoomInvitationResult(
    RoomInvitationOperationStatus Status,
    RoomInvitationEntry? Invitation = null,
    PrivateRoom? Room = null)
{
    public int RetryAfterSeconds
    {
        get; init;
    }
}
