using AtariGo.Server.Features.Matchmaking.Application;

namespace AtariGo.Server.Tests.Matchmaking;

[TestClass]
[TestCategory("Unit")]
public sealed class InMemoryPublicMatchmakingQueueTests
{
    [TestMethod]
    public void Join_TwoPlayersWaiting_PairsFifoPlayers()
    {
        // Arrange
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(
            TimeProvider.System);
        MatchmakingTicket firstTicket = JoinPlayer(queue, "first", "First");

        // Act
        MatchmakingTicket secondTicket = JoinPlayer(queue, "second", "Second");

        // Assert
        ReadEvent<SearchQueuedNotification>(firstTicket);
        MatchCountdownStartedNotification firstCountdownEvent =
            ReadEvent<MatchCountdownStartedNotification>(firstTicket);
        Assert.AreEqual("Second", firstCountdownEvent.OpponentName);
        ReadEvent<SearchQueuedNotification>(secondTicket);
        MatchCountdownStartedNotification secondCountdownEvent =
            ReadEvent<MatchCountdownStartedNotification>(secondTicket);
        Assert.AreEqual("First", secondCountdownEvent.OpponentName);
        Assert.AreEqual(firstCountdownEvent.CountdownEndsAt, secondCountdownEvent.CountdownEndsAt);
    }

    [TestMethod]
    public void Disconnect_DuringCountdown_RequeuesRemainingPlayer()
    {
        // Arrange
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(
            TimeProvider.System);
        MatchmakingTicket leavingTicket = JoinPlayer(queue, "leaving", "Leaving");
        MatchmakingTicket remainingTicket = JoinPlayer(
            queue, "remaining", "Remaining");

        // Act
        queue.Disconnect(leavingTicket);

        // Assert
        ReadEvent<SearchQueuedNotification>(remainingTicket);
        ReadEvent<MatchCountdownStartedNotification>(remainingTicket);
        ReadEvent<MatchCountdownCancelledNotification>(remainingTicket);
        ReadEvent<SearchQueuedNotification>(remainingTicket);

        MatchmakingTicket nextTicket = JoinPlayer(queue, "next", "Next");
        MatchCountdownStartedNotification nextCountdownEvent =
            ReadEvent<MatchCountdownStartedNotification>(remainingTicket);
        Assert.AreEqual("Next", nextCountdownEvent.OpponentName);
        ReadEvent<SearchQueuedNotification>(nextTicket);
        ReadEvent<MatchCountdownStartedNotification>(nextTicket);
    }

    [TestMethod]
    public void Join_SamePlayerAlreadyQueued_RejectsDuplicateTicket()
    {
        // Arrange
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(
            TimeProvider.System);
        JoinPlayer(queue, "same", "Same");

        // Act
        MatchmakingTicket? duplicateTicket = queue.Join(
            CreatePlayer("same", "Same"));

        // Assert
        Assert.IsNull(duplicateTicket);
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

    private static MatchmakingTicket JoinPlayer(
        InMemoryPublicMatchmakingQueue queue,
        string key,
        string displayName)
    {
        MatchmakingTicket? ticket = queue.Join(CreatePlayer(key, displayName));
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

        Assert.IsInstanceOfType<TNotification>(notification);
        return (TNotification)notification;
    }
}
