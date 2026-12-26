namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed record PublicGamePreparedNotification(long GameId, PublicMatchState Match)
    : MatchmakingNotification;
