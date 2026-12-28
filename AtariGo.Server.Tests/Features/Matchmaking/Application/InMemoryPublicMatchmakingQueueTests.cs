using AtariGo.Server.Tests.Support;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Tests.Features.Matchmaking.Support;
using AtariGo.Server.Features.Games.Application;

namespace AtariGo.Server.Tests.Features.Matchmaking.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class InMemoryPublicMatchmakingQueueTests
{
    private readonly InMemoryPublicMatchmakingQueue _queue =
        new InMemoryPublicMatchmakingQueue(new ManualTimeProvider());

    [TestMethod]
    public async Task FailPreparation_SuspendedOpponent_RequeuesEligiblePlayerAtFrontAsync()
    {
        // Arrange
        var time = new ManualTimeProvider();
        var queue = new InMemoryPublicMatchmakingQueue(time);
        var lifecycle = new ControlledPublicGameLifecycleService
        {
            CreationHandler = SuspendOpponentAsync
        };
        var service = new PublicMatchmakingService(queue, lifecycle, time);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        MatchmakingTicket eligible = queue.Join(new MatchmakingPlayer
        {
            PlayerKey = "eligible", DisplayName = "Eligible", UserId = 1
        })!;
        queue.Join(new MatchmakingPlayer
        {
            PlayerKey = "suspended", DisplayName = "Suspended", UserId = 2
        });
        queue.Join(CreatePlayer("waiting", "Waiting"));
        await using IAsyncEnumerator<MatchmakingNotification> reader =
            service.ReadEventsAsync(eligible, timeout.Token).GetAsyncEnumerator();
        await reader.MoveNextAsync();
        await reader.MoveNextAsync();
        time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));

        // Act
        await reader.MoveNextAsync();
        await reader.MoveNextAsync();
        await reader.MoveNextAsync();
        time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        await reader.MoveNextAsync();
        var replacement = (PublicGamePreparedNotification)reader.Current;

        // Assert
        Assert.AreSame(eligible, replacement.Match.BlackTicket);
    }

    [TestMethod]
    public void Join_SecondPlayerArrives_NotifiesBothOpponents()
    {
        // Arrange
        MatchmakingTicket firstTicket = JoinPlayer("first", "First");

        // Act
        MatchmakingTicket secondTicket = JoinPlayer("second", "Second");
        ReadEvent<SearchQueuedNotification>(firstTicket);
        MatchCountdownStartedNotification firstCountdownEvent =
            ReadEvent<MatchCountdownStartedNotification>(firstTicket);
        ReadEvent<SearchQueuedNotification>(secondTicket);
        MatchCountdownStartedNotification secondCountdownEvent =
            ReadEvent<MatchCountdownStartedNotification>(secondTicket);

        // Assert
        Assert.AreEqual("Second", firstCountdownEvent.OpponentName);
        Assert.AreEqual("First", secondCountdownEvent.OpponentName);
    }

    [TestMethod]
    public void Join_SecondPlayerArrives_UsesSameCountdownDeadlineForBothPlayers()
    {
        // Arrange
        MatchmakingTicket firstTicket = JoinPlayer("first", "First");

        // Act
        MatchmakingTicket secondTicket = JoinPlayer("second", "Second");
        ReadEvent<SearchQueuedNotification>(firstTicket);
        MatchCountdownStartedNotification firstCountdownEvent =
            ReadEvent<MatchCountdownStartedNotification>(firstTicket);
        ReadEvent<SearchQueuedNotification>(secondTicket);
        MatchCountdownStartedNotification secondCountdownEvent =
            ReadEvent<MatchCountdownStartedNotification>(secondTicket);

        // Assert
        Assert.AreEqual(firstCountdownEvent.CountdownEndsAt, secondCountdownEvent.CountdownEndsAt);
    }

    [TestMethod]
    public void Disconnect_DuringCountdown_RemainingPlayerPairsWithNextArrival()
    {
        // Arrange
        MatchmakingTicket leavingTicket = JoinPlayer("leaving", "Leaving");
        MatchmakingTicket remainingTicket = JoinPlayer("remaining", "Remaining");
        ReadEvent<SearchQueuedNotification>(remainingTicket);
        ReadEvent<MatchCountdownStartedNotification>(remainingTicket);

        // Act
        _queue.Disconnect(leavingTicket);
        ReadEvent<MatchCountdownCancelledNotification>(remainingTicket);
        ReadEvent<SearchQueuedNotification>(remainingTicket);
        MatchmakingTicket nextTicket = JoinPlayer("next", "Next");
        MatchCountdownStartedNotification nextCountdownEvent =
            ReadEvent<MatchCountdownStartedNotification>(remainingTicket);
        ReadEvent<SearchQueuedNotification>(nextTicket);
        ReadEvent<MatchCountdownStartedNotification>(nextTicket);

        // Assert
        Assert.AreEqual("Next", nextCountdownEvent.OpponentName);
    }

    [TestMethod]
    public void Join_SamePlayerAlreadyQueued_RejectsDuplicateTicket()
    {
        // Arrange
        JoinPlayer("same", "Same");

        // Act
        MatchmakingTicket? duplicateTicket = _queue.Join(
            CreatePlayer("same", "Same"));

        // Assert
        Assert.IsNull(duplicateTicket);
    }

    private static Task<long> SuspendOpponentAsync(PublicMatchStartRequest preparation)
    {
        if (preparation.WhitePlayer.UserId == 2)
        {
            return Task.FromException<long>(new AccountSuspendedException(new[] { 2 }));
        }
        return Task.FromResult(42L);
    }

    private static MatchmakingPlayer CreatePlayer(string key, string displayName)
    {
        return new MatchmakingPlayer
        {
            PlayerKey = key,
            DisplayName = displayName,
            GuestName = displayName
        };
    }

    private MatchmakingTicket JoinPlayer(string key, string displayName)
    {
        MatchmakingTicket? ticket = _queue.Join(CreatePlayer(key, displayName));
        if (ticket is null)
        {
            throw new InvalidOperationException("The test player was not queued.");
        }

        return ticket;
    }

    private static TNotification ReadEvent<TNotification>(MatchmakingTicket ticket)
        where TNotification : MatchmakingNotification
    {
        if (!ticket.Events.TryRead(out MatchmakingNotification? notification))
        {
            throw new InvalidOperationException("The expected event was not queued.");
        }

        if (notification is TNotification expectedNotification)
        {
            return expectedNotification;
        }

        throw new InvalidOperationException(
            $"Expected {typeof(TNotification).Name}; received {notification?.GetType().Name}.");
    }
}
