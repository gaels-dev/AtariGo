using AtariGo.Server.Application.RoomInvitations;
using AtariGo.Server.Application.Rooms;

namespace AtariGo.Server.Tests.RoomInvitations;
[TestClass]
[TestCategory("Unit")]
public sealed class RoomInvitationEmailLimiterTests
{
    [TestMethod]
    [DataRow("MatchesFirst")]
    [DataRow("MatchesEarly")]
    [DataRow("MatchesNext")]
    public void TryReserve_SameFriendAndRoom_MatchesExpectedValues(string observationName)
    {
        var time = new ManualTimeProvider();
        var limiter = new RoomInvitationEmailLimiter(time);
        RoomInvitationEntry invitation = Create(1, 1);
        int first = limiter.TryReserve(invitation);
        limiter.Complete(invitation);
        time.Advance(TimeSpan.FromSeconds(59));
        int early = limiter.TryReserve(invitation with { InvitationId = 2 });
        time.Advance(TimeSpan.FromSeconds(1));
        int next = limiter.TryReserve(invitation);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesFirst" => ((object? )(0), (object? )(first)),
            "MatchesEarly" => ((object? )(1), (object? )(early)),
            "MatchesNext" => ((object? )(0), (object? )(next)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void TryReserve_RollingHour_MatchesLimiterTryReserveInvitation()
    {
        var time = new ManualTimeProvider();
        var limiter = new RoomInvitationEmailLimiter(time);
        for (int room = 1; room <= 10; room++)
        {
            RoomInvitationEntry invitation = Create(room, 1);
            Assert.AreEqual(0, limiter.TryReserve(invitation));
            limiter.Complete(invitation);
            time.Advance(TimeSpan.FromMinutes(1));
        }

        int limited = limiter.TryReserve(Create(11, 1));
        int otherSender = limiter.TryReserve(Create(12, 3));
        time.Advance(TimeSpan.FromMinutes(50));
        int released = limiter.TryReserve(Create(11, 1));
        int stillLimited = limiter.TryReserve(Create(13, 1));
    }


    [TestMethod]
    [DataRow("MatchesLimited")]
    [DataRow("MatchesOtherSender")]
    [DataRow("MatchesReleased")]
    [DataRow("MatchesStillLimited")]
    public void TryReserve_RollingHour_MatchesExpectedValues2(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var time = new ManualTimeProvider();
        var limiter = new RoomInvitationEmailLimiter(time);
        for (int room = 1; room <= 10; room++)
        {
            RoomInvitationEntry invitation = Create(room, 1);
            _ = limiter.TryReserve(invitation);
            limiter.Complete(invitation);
            time.Advance(TimeSpan.FromMinutes(1));
        }

        int limited = limiter.TryReserve(Create(11, 1));
        int otherSender = limiter.TryReserve(Create(12, 3));
        time.Advance(TimeSpan.FromMinutes(50));
        int released = limiter.TryReserve(Create(11, 1));
        int stillLimited = limiter.TryReserve(Create(13, 1));
        observations["MatchesLimited"] = ((object? )(3000), (object? )(limited));
        observations["MatchesOtherSender"] = ((object? )(0), (object? )(otherSender));
        observations["MatchesReleased"] = ((object? )(0), (object? )(released));
        observations["MatchesStillLimited"] = ((object? )(60), (object? )(stillLimited));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesResultsCountResultResult")]
    [DataRow("MatchesWhileSending")]
    [DataRow("MatchesAfterCompletion")]
    public async Task TryReserve_ConcurrentCalls_MatchesExpectedValuesAsync(string observationName)
    {
        var time = new ManualTimeProvider();
        var limiter = new RoomInvitationEmailLimiter(time);
        RoomInvitationEntry invitation = Create(1, 1);
        int[] results = await Task.WhenAll(
            Enumerable.Range(0, 20).Select(_ => Task.Run(() => limiter.TryReserve(invitation))));
        time.Advance(TimeSpan.FromMinutes(2));
        int whileSending = limiter.TryReserve(invitation);
        limiter.Complete(invitation);
        int afterCompletion = limiter.TryReserve(invitation);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultsCountResultResult" => (
                (object? )(1),
                (object? )(results.Count(result => result == 0))),
            "MatchesWhileSending" => ((object? )(60), (object? )(whileSending)),
            "MatchesAfterCompletion" => ((object? )(0), (object? )(afterCompletion)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static RoomInvitationEntry Create(int roomId, int senderId)
    {
        return new RoomInvitationEntry(roomId, roomId, DateTimeOffset.MaxValue)
        {
            RoomCode = "AZ9Q2M",
            Sender = new LobbyParticipant(senderId, "Host"),
            Recipient = new LobbyParticipant(2, "Friend")
        };
    }
}