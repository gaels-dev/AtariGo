using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Features.Rooms.Application.Invitations;

public interface IRoomInvitationsService
{
    Task<RoomInvitationResult> SendAsync(
        SendRoomInvitationCommand command,
        LobbyParticipant sender,
        CancellationToken cancellationToken);

    Task<RoomInvitationResult> RespondAsync(
        RespondRoomInvitationCommand command,
        LobbyParticipant recipient,
        CancellationToken cancellationToken);
}
