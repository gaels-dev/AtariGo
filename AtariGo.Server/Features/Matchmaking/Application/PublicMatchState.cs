using AtariGo.Server.Features.Games.Application;

namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed class PublicMatchState
{
    internal PublicMatchState(
        MatchmakingTicket blackTicket,
        MatchmakingTicket whiteTicket,
        DateTimeOffset countdownEndsAt)
    {
        ArgumentNullException.ThrowIfNull(blackTicket);
        ArgumentNullException.ThrowIfNull(whiteTicket);
        MatchId = Guid.NewGuid();
        BlackTicket = blackTicket;
        WhiteTicket = whiteTicket;
        CountdownEndsAt = countdownEndsAt;
        Entry = new PublicGameEntry(countdownEndsAt.UtcDateTime,
            countdownEndsAt.AddSeconds(PublicGameRules.EntryGraceSeconds).UtcDateTime);
        CountdownCancellation = new CancellationTokenSource();
        PreparationFinished = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public Guid MatchId
    {
        get;
    }

    public MatchmakingTicket BlackTicket
    {
        get;
    }

    public MatchmakingTicket WhiteTicket
    {
        get;
    }

    public DateTimeOffset CountdownEndsAt
    {
        get;
    }

    public CancellationTokenSource CountdownCancellation
    {
        get;
    }

    public PublicGameEntry Entry { get; }

    public TaskCompletionSource PreparationFinished
    {
        get;
    }

    public bool IsPreparing
    {
        get; set;
    }

    public bool IsCompleted
    {
        get; set;
    }
}
