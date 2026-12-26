namespace AtariGo.Server.Features.Rooms.Application.Invitations;

public interface IRoomInvitationNotifier
{
    bool IsUserConnected(int userId);

    void NotifyRoomInvitationsChanged(int userId);
}
