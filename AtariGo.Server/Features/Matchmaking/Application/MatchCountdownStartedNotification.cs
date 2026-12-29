namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed record MatchCountdownStartedNotification(
    string OpponentName, DateTimeOffset CountdownEndsAt) : MatchmakingNotification
{
    public int? OpponentAvatarId { get; init; }

    internal PublicMatchState? Match { get; init; }
}
