namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed record MatchCountdownStartedNotification(
    string OpponentName, DateTimeOffset CountdownEndsAt) : MatchmakingNotification
{
    internal PublicMatchState? Match { get; init; }
}
