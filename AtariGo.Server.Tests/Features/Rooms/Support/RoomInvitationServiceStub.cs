using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Application.Invitations;

namespace AtariGo.Server.Tests.Features.Rooms.Support;

internal sealed class RoomInvitationServiceStub : IRoomInvitationsService
{
    private readonly IRoomsService _rooms;

    public RoomInvitationServiceStub(IRoomsService rooms)
    {
        _rooms = rooms;
    }

    public RoomInvitationResult? Result { get; set; }

    public Task<RoomInvitationResult> SendAsync(SendRoomInvitationCommand command,
        LobbyParticipant sender, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Result ?? _rooms.SendRoomInvitation(command,
            new LobbyParticipant(command.RecipientUserId, "Friend"), sender.UserId));
    }

    public Task<RoomInvitationResult> RespondAsync(RespondRoomInvitationCommand command,
        LobbyParticipant recipient, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Result ?? _rooms.RespondRoomInvitation(command, recipient));
    }
}
