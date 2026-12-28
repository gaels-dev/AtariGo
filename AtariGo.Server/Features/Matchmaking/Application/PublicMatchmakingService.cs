using System.Runtime.CompilerServices;

using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed class PublicMatchmakingService
{
    private static readonly TimeSpan minimumCountdownDelay = TimeSpan.FromMilliseconds(1);

    private readonly InMemoryPublicMatchmakingQueue _queue;
    private readonly IGameLifecycleService _gameLifecycle;
    private readonly TimeProvider _timeProvider;

    public PublicMatchmakingService(InMemoryPublicMatchmakingQueue queue,
        IGameLifecycleService gameLifecycle, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ArgumentNullException.ThrowIfNull(gameLifecycle);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _queue = queue;
        _gameLifecycle = gameLifecycle;
        _timeProvider = timeProvider;
    }

    public MatchmakingTicket? Join(MatchmakingPlayer player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return _queue.Join(player);
    }

    public async IAsyncEnumerable<MatchmakingNotification> ReadEventsAsync(MatchmakingTicket ticket,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        try
        {
            await foreach (MatchmakingNotification notification in
                ticket.Events.ReadAllAsync(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                yield return notification;
                if (notification is MatchCountdownStartedNotification
                    { Match: PublicMatchState match })
                {
                    await PrepareMatchAsync(match, cancellationToken);
                }
                if (notification is PublicGamePreparedNotification prepared)
                {
                    PublicGameEntryResult result = await prepared.Match.Entry.Completion
                        .WaitAsync(cancellationToken);
                    _queue.CompleteEntry(prepared, result);
                }
                if (notification is PublicGameStartedNotification)
                {
                    yield break;
                }
            }
        }
        finally
        {
            _queue.Disconnect(ticket);
        }
    }

    private async Task PrepareMatchAsync(PublicMatchState match,
        CancellationToken cancellationToken)
    {
        bool readyToPrepare = await WaitForPreparationAsync(match, cancellationToken);
        if (!readyToPrepare)
        {
            return;
        }
        cancellationToken.ThrowIfCancellationRequested();
        if (_queue.TryClaimPreparation(match))
        {
            await PersistGamePreparationAsync(match);
        }
        else
        {
            await match.PreparationFinished.Task.WaitAsync(cancellationToken);
        }
    }

    private async Task<bool> WaitForPreparationAsync(PublicMatchState match,
        CancellationToken cancellationToken)
    {
        DateTimeOffset prepareAt = match.CountdownEndsAt.AddSeconds(
            -PublicGameRules.PreparationLeadSeconds);
        TimeSpan remaining = prepareAt - _timeProvider.GetUtcNow();
        if (remaining <= TimeSpan.Zero)
        {
            return true;
        }
        using CancellationTokenSource delayCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(
                match.CountdownCancellation.Token, cancellationToken);
        bool completed = true;
        try
        {
            while (remaining > TimeSpan.Zero)
            {
                TimeSpan delay = remaining < minimumCountdownDelay
                    ? minimumCountdownDelay : remaining;
                await Task.Delay(delay, _timeProvider, delayCancellation.Token);
                remaining = prepareAt - _timeProvider.GetUtcNow();
            }
        }
        catch (OperationCanceledException)
            when (match.CountdownCancellation.IsCancellationRequested)
        {
            completed = false;
        }
        return completed;
    }

    private async Task PersistGamePreparationAsync(PublicMatchState match)
    {
        try
        {
            PublicMatchStartRequest request = new PublicMatchStartRequest(
                match.BlackTicket.Player,
                match.WhiteTicket.Player,
                CreateGameConfiguration()) { Entry = match.Entry };
            long gameId = await _gameLifecycle.StartPublicGameAsync(
                request, CancellationToken.None);
            _queue.PrepareGame(match, gameId);
        }
        catch (AccountSuspendedException exception)
        {
            _queue.FailPreparation(match, exception);
        }
        catch (Exception exception)
        {
            _queue.FailPreparation(match, exception);
            throw;
        }
    }

    private static LobbyConfiguration CreateGameConfiguration()
    {
        return new LobbyConfiguration(
            PublicGameRules.CaptureGoal,
            PublicGameRules.GameTimeSeconds,
            PublicGameRules.TurnTimeSeconds);
    }
}
