namespace AtariGo.Server.Features.Rooms.Application;

public sealed record RoomOperationResult(
    RoomOperationStatus Status,
    PrivateRoom? Room = null);
