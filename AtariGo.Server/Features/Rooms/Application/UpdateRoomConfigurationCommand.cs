namespace AtariGo.Server.Features.Rooms.Application;

public sealed record UpdateRoomConfigurationCommand(
    int RoomId,
    LobbyConfiguration Configuration,
    int ExpectedVersion);
