namespace AtariGo.Server.Features.Rooms.Application.Invitations;

public sealed record SendRoomInvitationCommand(int RoomId, int RecipientUserId)
{
    public bool SendByEmail
    {
        get; init;
    }

    public string CultureName { get; init; } = string.Empty;
}
