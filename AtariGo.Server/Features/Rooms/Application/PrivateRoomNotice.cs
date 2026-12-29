namespace AtariGo.Server.Features.Rooms.Application;

public enum PrivateRoomNotice
{
    None,
    HostDisconnected,
    OpponentDisconnected,
    StartRecovery,
    StartExpired,
    SavedStartDisconnected,
    ParticipantSuspended,
    HostClosedRoom,
    RoomExpired
}
