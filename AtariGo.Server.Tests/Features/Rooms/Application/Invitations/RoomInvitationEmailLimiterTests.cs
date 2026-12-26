using AtariGo.Server.Tests.Support;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Application.Invitations;

namespace AtariGo.Server.Tests.Features.Rooms.Application.Invitations;

[TestClass]
[TestCategory("Unit")]
public sealed class RoomInvitationEmailLimiterTests
{
    [TestMethod]
    [DataRow(59, 1)]
    [DataRow(60, 0)]
    public void TryReserve_SameFriendAndRoom_EnforcesCooldownAcrossInvitationIds(
        int elapsedSeconds, int expectedRetrySeconds)
    {
        // Arrange
        var time = new ManualTimeProvider();
        var limiter = new RoomInvitationEmailLimiter(time);
        RoomInvitationEntry invitation = Create(1, 1);

        limiter.TryReserve(invitation);
        limiter.Complete(invitation);
        time.Advance(TimeSpan.FromSeconds(elapsedSeconds));

        // Act
        int retrySeconds = limiter.TryReserve(invitation with
        {
            InvitationId = 2
        });
        // Assert
        Assert.AreEqual(expectedRetrySeconds, retrySeconds);
    }

    [TestMethod]
    [DataRow(1, 0, 3000)]
    [DataRow(3, 0, 0)]
    [DataRow(1, 50, 0)]
    public void TryReserve_RollingHour_AppliesSenderWindow(
        int senderId, int elapsedMinutes, int expectedRetrySeconds)
    {
        // Arrange
        var time = new ManualTimeProvider();
        var limiter = new RoomInvitationEmailLimiter(time);
        for (int room = 1; room <= 10; room++)
        {
            RoomInvitationEntry invitation = Create(room, 1);
            limiter.TryReserve(invitation);
            limiter.Complete(invitation);
            time.Advance(TimeSpan.FromMinutes(1));
        }

        time.Advance(TimeSpan.FromMinutes(elapsedMinutes));

        // Act
        int retrySeconds = limiter.TryReserve(Create(11, senderId));

        // Assert
        Assert.AreEqual(expectedRetrySeconds, retrySeconds);
    }

    [TestMethod]
    public async Task TryReserve_ConcurrentCalls_AdmitsOnlyOnePendingDeliveryAsync()
    {
        // Arrange
        var time = new ManualTimeProvider();
        var limiter = new RoomInvitationEmailLimiter(time);
        RoomInvitationEntry invitation = Create(1, 1);

        // Act
        int[] results = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => Task.Run(() => limiter.TryReserve(invitation))));
        // Assert
        Assert.AreEqual(1, results.Count(result => result == 0));
    }

    [TestMethod]
    [DataRow(false, 60)]
    [DataRow(true, 0)]
    public void TryReserve_CooldownElapsed_RespectsPendingDelivery(
        bool completed, int expectedRetrySeconds)
    {
        // Arrange
        var time = new ManualTimeProvider();
        var limiter = new RoomInvitationEmailLimiter(time);
        RoomInvitationEntry invitation = Create(1, 1);
        limiter.TryReserve(invitation);
        time.Advance(TimeSpan.FromMinutes(2));
        if (completed)
        {
            limiter.Complete(invitation);
        }

        // Act
        int retrySeconds = limiter.TryReserve(invitation);

        // Assert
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
