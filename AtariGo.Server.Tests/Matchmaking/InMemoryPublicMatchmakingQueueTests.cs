using AtariGo.Server.Application.Matchmaking;

namespace AtariGo.Server.Tests.Matchmaking;
[TestClass]
[TestCategory("Unit")]
public sealed class InMemoryPublicMatchmakingQueueTests
{
    [TestMethod]
    [DataRow("MatchesFirstCountdownEventOpponentName")]
    [DataRow("MatchesSecondCountdownEventOpponentName")]
    [DataRow("MatchesSecondCountdownEventCountdownEndsAt")]
    public void Join_TwoPlayersWaiting_MatchesExpectedValues(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(
            TimeProvider.System);
        MatchmakingTicket firstTicket = JoinPlayer(queue, "first", "First");
        MatchmakingTicket secondTicket = JoinPlayer(queue, "second", "Second");
        ReadEvent<SearchQueuedNotification>(firstTicket);
        MatchCountdownStartedNotification firstCountdownEvent = ReadEvent<MatchCountdownStartedNotification>(
            firstTicket);
        observations["MatchesFirstCountdownEventOpponentName"] = (
            (object? )("Second"),
            (object? )(firstCountdownEvent.OpponentName));
        ReadEvent<SearchQueuedNotification>(secondTicket);
        MatchCountdownStartedNotification secondCountdownEvent = ReadEvent<MatchCountdownStartedNotification>(
            secondTicket);
        observations["MatchesSecondCountdownEventOpponentName"] = (
            (object? )("First"),
            (object? )(secondCountdownEvent.OpponentName));
        observations["MatchesSecondCountdownEventCountdownEndsAt"] = (
            (object? )(firstCountdownEvent.CountdownEndsAt),
            (object? )(secondCountdownEvent.CountdownEndsAt));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void Disconnect_DuringCountdown_RequeuesRemainingPlayer()
    {
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(
            TimeProvider.System);
        MatchmakingTicket leavingTicket = JoinPlayer(queue, "leaving", "Leaving");
        MatchmakingTicket remainingTicket = JoinPlayer(queue, "remaining", "Remaining");
        queue.Disconnect(leavingTicket);
        ReadEvent<SearchQueuedNotification>(remainingTicket);
        ReadEvent<MatchCountdownStartedNotification>(remainingTicket);
        ReadEvent<MatchCountdownCancelledNotification>(remainingTicket);
        ReadEvent<SearchQueuedNotification>(remainingTicket);
        MatchmakingTicket nextTicket = JoinPlayer(queue, "next", "Next");
        MatchCountdownStartedNotification nextCountdownEvent = ReadEvent<MatchCountdownStartedNotification>(
            remainingTicket);
        Assert.AreEqual("Next", nextCountdownEvent.OpponentName);
        ReadEvent<SearchQueuedNotification>(nextTicket);
        ReadEvent<MatchCountdownStartedNotification>(nextTicket);
    }


    [TestMethod]
    public void Join_SamePlayerAlreadyQueued_RejectsDuplicateTicket()
    {
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(
            TimeProvider.System);
        JoinPlayer(queue, "same", "Same");
        MatchmakingTicket? duplicateTicket = queue.Join(CreatePlayer("same", "Same"));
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

        return (TNotification)notification;
    }
}