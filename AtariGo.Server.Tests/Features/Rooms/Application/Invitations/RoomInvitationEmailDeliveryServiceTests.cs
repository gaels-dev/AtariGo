using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Application.Invitations;
using AtariGo.Server.Infrastructure.Email;
using AtariGo.Server.Tests.Features.Rooms.Support;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Rooms.Application.Invitations;

[TestClass]
[TestCategory("Unit")]
public sealed class RoomInvitationEmailDeliveryServiceTests
{
    private const int SenderCooldownSeconds = 60;
    private static readonly TimeSpan senderCooldown = TimeSpan.FromSeconds(SenderCooldownSeconds);

    [TestMethod]
    public async Task SendAsync_RepeatedDelivery_ReturnsRateLimitedAsync()
    {
        RecordingRoomInvitationEmailSender sender = new RecordingRoomInvitationEmailSender();
        RoomInvitationEmailDeliveryService service = CreateService(sender);
        RoomInvitationEntry invitation = CreateInvitation();
        await service.SendAsync(invitation, ("friend@example.test", "es-MX"),
            CancellationToken.None);

        RoomInvitationResult result = await service.SendAsync(invitation,
            ("friend@example.test", "es-MX"), CancellationToken.None);

        Assert.AreEqual(RoomInvitationOperationStatus.RateLimited, result.Status);
    }

    [TestMethod]
    public async Task SendAsync_RepeatedDelivery_ReturnsRemainingCooldownAsync()
    {
        RecordingRoomInvitationEmailSender sender = new RecordingRoomInvitationEmailSender();
        RoomInvitationEmailDeliveryService service = CreateService(sender);
        RoomInvitationEntry invitation = CreateInvitation();
        await service.SendAsync(invitation, ("friend@example.test", "es-MX"),
            CancellationToken.None);

        RoomInvitationResult result = await service.SendAsync(invitation,
            ("friend@example.test", "es-MX"), CancellationToken.None);

        Assert.AreEqual(SenderCooldownSeconds, result.RetryAfterSeconds);
    }

    [TestMethod]
    [DataRow(true, false, RoomInvitationOperationStatus.EmailAccepted)]
    [DataRow(false, false, RoomInvitationOperationStatus.EmailUnavailable)]
    [DataRow(true, true, RoomInvitationOperationStatus.EmailUnconfirmed)]
    public async Task SendAsync_DeliveryOutcome_ReturnsExpectedStatusAsync(bool configured,
        bool failed, RoomInvitationOperationStatus expected)
    {
        RecordingRoomInvitationEmailSender sender = new RecordingRoomInvitationEmailSender
        {
            IsConfigured = configured, FailDelivery = failed
        };
        RoomInvitationEmailDeliveryService service = CreateService(sender);

        RoomInvitationResult result = await service.SendAsync(CreateInvitation(),
            ("friend@example.test", "es-MX"), CancellationToken.None);

        Assert.AreEqual(expected, result.Status);
    }

    [TestMethod]
    public async Task SendAsync_UnconfiguredSender_DoesNotSendAsync()
    {
        RecordingRoomInvitationEmailSender sender = new RecordingRoomInvitationEmailSender
        {
            IsConfigured = false
        };
        RoomInvitationEmailDeliveryService service = CreateService(sender);

        await service.SendAsync(CreateInvitation(), ("friend@example.test", "es-MX"),
            CancellationToken.None);

        Assert.IsEmpty(sender.Messages);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SendAsync_RepeatedDelivery_DoesNotSendTwiceAsync(bool failed)
    {
        RecordingRoomInvitationEmailSender sender = new RecordingRoomInvitationEmailSender
        {
            FailDelivery = failed
        };
        RoomInvitationEmailDeliveryService service = CreateService(sender);
        RoomInvitationEntry invitation = CreateInvitation();
        await service.SendAsync(invitation, ("friend@example.test", "es-MX"),
            CancellationToken.None);

        await service.SendAsync(invitation, ("friend@example.test", "es-MX"),
            CancellationToken.None);

        Assert.HasCount(1, sender.Messages);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SendAsync_CooldownElapsed_ReleasesCompletedReservationAsync(bool failed)
    {
        RecordingRoomInvitationEmailSender sender = new RecordingRoomInvitationEmailSender
        {
            FailDelivery = failed
        };
        ManualTimeProvider time = new ManualTimeProvider();
        RoomInvitationEmailDeliveryService service = CreateService(sender, time);
        RoomInvitationEntry invitation = CreateInvitation();
        await service.SendAsync(invitation, ("friend@example.test", "es-MX"),
            CancellationToken.None);
        sender.FailDelivery = false;
        time.Advance(senderCooldown);

        RoomInvitationResult result = await service.SendAsync(invitation,
            ("friend@example.test", "es-MX"), CancellationToken.None);

        Assert.AreEqual(RoomInvitationOperationStatus.EmailAccepted, result.Status);
    }

    private static RoomInvitationEmailDeliveryService CreateService(
        RecordingRoomInvitationEmailSender sender, ManualTimeProvider? time = null)
    {
        return new RoomInvitationEmailDeliveryService(new EmailDeliveryService(sender),
            new RoomInvitationEmailLimiter(time ?? new ManualTimeProvider()));
    }

    private static RoomInvitationEntry CreateInvitation()
    {
        return new RoomInvitationEntry(1, 1, DateTimeOffset.MaxValue)
        {
            RoomCode = "AZ9Q2M", Sender = new LobbyParticipant(1, "Host"),
            Recipient = new LobbyParticipant(2, "Friend")
        };
    }
}
