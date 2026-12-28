namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed record MatchCountdownCancelledNotification : MatchmakingNotification
{
    public bool ParticipantSuspended { get; init; }
}
