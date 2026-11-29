namespace AtariGo.Server.Application.Matchmaking;

public sealed record MatchCountdownStartedNotification(
    string OpponentName, DateTimeOffset CountdownEndsAt) : MatchmakingNotification;
