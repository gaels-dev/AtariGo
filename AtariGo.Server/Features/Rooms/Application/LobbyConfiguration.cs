namespace AtariGo.Server.Features.Rooms.Application;

public sealed record LobbyConfiguration(
    int CaptureGoal,
    int GameTimeSeconds,
    int TurnTimeSeconds);
