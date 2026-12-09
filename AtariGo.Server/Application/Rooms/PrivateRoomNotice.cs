namespace AtariGo.Server.Application.Rooms;

public enum PrivateRoomNotice
{
    None,
    HostDisconnected,
    OpponentDisconnected,
    StartRecovery,
    StartExpired,
    SavedStartDisconnected
}
