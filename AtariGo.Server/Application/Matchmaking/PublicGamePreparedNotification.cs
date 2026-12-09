namespace AtariGo.Server.Application.Matchmaking;

public sealed record PublicGamePreparedNotification(long GameId, PublicMatchState Match)
    : MatchmakingNotification;
