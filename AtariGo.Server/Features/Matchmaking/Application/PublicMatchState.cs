using AtariGo.Server.Features.Games.Application;

namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed class PublicMatchState
{
    private readonly TaskCompletionSource _countdownCompletion = new(
        TaskCreationOptions.RunContinuationsAsynchronously);

    internal PublicMatchState(
        MatchmakingTicket blackTicket,
        MatchmakingTicket whiteTicket,
        DateTimeOffset countdownEndsAt)
    {
        ArgumentNullException.ThrowIfNull(blackTicket);
        ArgumentNullException.ThrowIfNull(whiteTicket);
        BlackTicket = blackTicket;
        WhiteTicket = whiteTicket;
        CountdownEndsAt = countdownEndsAt;
        Entry = new PublicGameEntry(countdownEndsAt.UtcDateTime,
            countdownEndsAt.AddSeconds(PublicGameRules.EntryGraceSeconds).UtcDateTime);
        PreparationFinished = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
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

    public Task CountdownCompletion => _countdownCompletion.Task;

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

    internal void CompleteCountdown()
    {
        _countdownCompletion.TrySetResult();
    }
}
