namespace AtariGo.Server.Features.Rooms.Application;

public sealed record RoomObservation(int UserId, int RoomId, int FromVersion);
