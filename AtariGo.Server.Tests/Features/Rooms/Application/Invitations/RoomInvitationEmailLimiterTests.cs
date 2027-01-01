using AtariGo.Server.Tests.Support;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Application.Invitations;

namespace AtariGo.Server.Tests.Features.Rooms.Application.Invitations;

[TestClass]
[TestCategory("Unit")]
public sealed class RoomInvitationEmailLimiterTests
{
    private const int SenderCooldownSeconds = 60;
    private const int MaximumHourlyInvitations = 10;
    private const int ConcurrentAttempts = 20;
    private static readonly TimeSpan sendInterval = TimeSpan.FromMinutes(1);

    [TestMethod]
    [DataRow(59, 1)]
    [DataRow(60, 0)]
    public void TryReserve_SameFriendAndRoom_EnforcesCooldownAcrossInvitationIds(
        int elapsedSeconds, int expectedRetrySeconds)
    {
        var time = new ManualTimeProvider();
        var limiter = new RoomInvitationEmailLimiter(time);
        RoomInvitationEntry invitation = Create(1, 1);
        limiter.TryReserve(invitation);
        limiter.Complete(invitation);
        time.Advance(TimeSpan.FromSeconds(elapsedSeconds));
        int retrySeconds = limiter.TryReserve(invitation with { InvitationId = 2 });

        Assert.AreEqual(expectedRetrySeconds, retrySeconds);
    }

    [TestMethod]
    [DataRow(1, 0, 3000)]
    [DataRow(3, 0, 0)]
    [DataRow(1, 50, 0)]
    public void TryReserve_RollingHour_AppliesSenderWindow(int senderId,
        int elapsedMinutes, int expectedRetrySeconds)
    {
        var time = new ManualTimeProvider();
        var limiter = new RoomInvitationEmailLimiter(time);
        for (int room = 1; room <= MaximumHourlyInvitations; room++)
        {
            RoomInvitationEntry invitation = Create(room, 1);
            limiter.TryReserve(invitation);
            limiter.Complete(invitation);
            time.Advance(sendInterval);
        }

        time.Advance(TimeSpan.FromMinutes(elapsedMinutes));
        int retrySeconds = limiter.TryReserve(Create(11, senderId));

        Assert.AreEqual(expectedRetrySeconds, retrySeconds);
    }

    [TestMethod]
    public async Task TryReserve_ConcurrentCalls_AdmitsOnlyOnePendingDeliveryAsync()
    {
        var time = new ManualTimeProvider();
        var limiter = new RoomInvitationEmailLimiter(time);
        RoomInvitationEntry invitation = Create(1, 1);
        int[] results = await Task.WhenAll(Enumerable.Range(0,
            ConcurrentAttempts).Select(_ => Task.Run(
            () => limiter.TryReserve(invitation))));

        Assert.ContainsSingle(result => result == 0, results);
    }

    [TestMethod]
    [DataRow(false, 60)]
    [DataRow(true, 0)]
    public void TryReserve_CooldownElapsed_RespectsPendingDelivery(bool completed,
        int expectedRetrySeconds)
    {
        var time = new ManualTimeProvider();
        var limiter = new RoomInvitationEmailLimiter(time);
        RoomInvitationEntry invitation = Create(1, 1);
        limiter.TryReserve(invitation);
        time.Advance(TimeSpan.FromSeconds(SenderCooldownSeconds));
        if (completed)
        {
            limiter.Complete(invitation);
        }

        int retrySeconds = limiter.TryReserve(invitation);

        Assert.AreEqual(expectedRetrySeconds, retrySeconds);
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
