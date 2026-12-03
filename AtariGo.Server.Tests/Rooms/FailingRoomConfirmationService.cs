using AtariGo.Server.Application.RoomInvitations;
using AtariGo.Server.Application.Rooms;

namespace AtariGo.Server.Tests.Rooms;

internal sealed class FailingRoomConfirmationService : IRoomsService
{
    private readonly IRoomsService _rooms;

    public FailingRoomConfirmationService(IRoomsService rooms)
    {
        _rooms = rooms;
    }

    public bool FailConfirmation { get; set; } = true;

    public RoomOperationResult CreatePrivateRoom(LobbyParticipant host,
        LobbyConfiguration configuration) => throw new NotSupportedException();

    public RoomOperationResult UpdateRoomConfiguration(UpdateRoomConfigurationCommand command,
        int userId) => throw new NotSupportedException();

    public RoomOperationResult JoinRoom(LobbyParticipant participant, RoomLocator locator)
        => throw new NotSupportedException();

    public RoomInvitationResult SendRoomInvitation(SendRoomInvitationCommand command,
        LobbyParticipant recipient, int senderId) => throw new NotSupportedException();

    public IReadOnlyList<RoomInvitationEntry> ListRoomInvitations(int userId, int? roomId)
        => throw new NotSupportedException();

    public RoomInvitationResult RespondRoomInvitation(RespondRoomInvitationCommand command,
        LobbyParticipant participant) => throw new NotSupportedException();

    public RoomInvitationResult CancelRoomInvitation(long invitationId, int senderId)
        => throw new NotSupportedException();

    public RoomInvitationEntry? FindRoomInvitation(long invitationId, int recipientId)
        => throw new NotSupportedException();

    public void RemoveExpiredRoomsAndInvitations() => throw new NotSupportedException();

    public RoomOperationResult LeaveRoom(int userId, int roomId)
        => throw new NotSupportedException();

    public RoomStartReservationResult ReserveStart(RoomStartRequest startRequest)
    {
        return _rooms.ReserveStart(startRequest);
    }

    public void RecordSavedStart(RoomStartReservation reservation, long gameId)
    {
        _rooms.RecordSavedStart(reservation, gameId);
    }

    public RoomOperationResult CompleteStart(RoomStartReservation reservation, long gameId,
        Action? initializeGame = null)
    {
        if (FailConfirmation)
        {
            throw new InvalidOperationException("Simulated confirmation failure.");
        }
        return _rooms.CompleteStart(reservation, gameId, initializeGame);
    }

    public void CancelStart(RoomStartReservation reservation)
    {
        _rooms.CancelStart(reservation);
    }

    public IAsyncEnumerable<RoomOperationResult> WatchRoomAsync(RoomObservation observation,
        CancellationToken cancellationToken) => throw new NotSupportedException();
}
