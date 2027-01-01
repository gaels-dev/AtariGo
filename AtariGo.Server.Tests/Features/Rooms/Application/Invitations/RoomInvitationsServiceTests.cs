using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Data;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Application.Invitations;
using AtariGo.Server.Features.Social.Application;
using AtariGo.Server.Infrastructure.Email;
using AtariGo.Server.Tests.Features.Rooms.Support;
using AtariGo.Server.Tests.Features.Social.Support;

namespace AtariGo.Server.Tests.Features.Rooms.Application.Invitations;

[TestClass]
[TestCategory("Integration")]
public sealed class RoomInvitationsServiceTests
{
    private const int HostUserId = 1;
    private const int FriendUserId = 2;
    private const int CaptureGoal = 1;
    private const int GameTimeSeconds = 600;
    private const int TurnTimeSeconds = 30;
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    public async Task SendAsync_PendingEmail_AllowsRoomClosureAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await AddFriendshipAsync(context);
        TaskCompletionSource release = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        RecordingRoomInvitationEmailSender sender = new RecordingRoomInvitationEmailSender
        {
            Started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously),
            Completion = release.Task
        };
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomInvitationsService service = CreateService(context, scenario, sender);
        PrivateRoom room = CreateRoom(scenario);

        Task<RoomInvitationResult> sending = service.SendAsync(CreateCommand(room.RoomId),
            room.Host, CancellationToken.None);
        try
        {
            await sender.Started.Task.WaitAsync(completionTimeout);
            scenario.Rooms.LeaveRoom(room.Host.UserId, room.RoomId);
        }
        finally
        {
            release.TrySetResult();
            await sending.WaitAsync(completionTimeout);
        }

        Assert.AreEqual(RoomInvitationStatus.Unavailable,
            scenario.Rooms.ListRoomInvitations(FriendUserId, null).Single().State);
    }

    [TestMethod]
    public async Task SendAsync_NotFriends_ReturnsNotFriendsAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomInvitationsService service = CreateService(context, scenario);
        PrivateRoom room = CreateRoom(scenario);

        RoomInvitationResult result = await service.SendAsync(CreateCommand(room.RoomId),
            room.Host, CancellationToken.None);

        Assert.AreEqual(RoomInvitationOperationStatus.NotFriends, result.Status);
    }

    [TestMethod]
    public async Task SendAsync_InactiveFriend_ReturnsRecipientOfflineAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await AddFriendshipAsync(context);
        await context.Database.ExecuteSqlRawAsync("UPDATE Users SET State = 'Inactive' "
            + "WHERE UserId = 2;");
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomInvitationsService service = CreateService(context, scenario);
        PrivateRoom room = CreateRoom(scenario);

        RoomInvitationResult result = await service.SendAsync(CreateCommand(room.RoomId),
            room.Host, CancellationToken.None);

        Assert.AreEqual(RoomInvitationOperationStatus.RecipientOffline, result.Status);
    }

    [TestMethod]
    public async Task SendAsync_OfflineFriend_AcceptsEmailAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await AddFriendshipAsync(context);
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomInvitationsService service = CreateService(context, scenario);
        PrivateRoom room = CreateRoom(scenario);

        RoomInvitationResult result = await service.SendAsync(CreateCommand(room.RoomId),
            room.Host, CancellationToken.None);

        Assert.AreEqual(RoomInvitationOperationStatus.EmailAccepted, result.Status);
    }

    [TestMethod]
    public async Task RespondAsync_FriendshipRemoved_RejectsAcceptanceAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await AddFriendshipAsync(context);
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomInvitationsService service = CreateService(context, scenario);
        PrivateRoom room = CreateRoom(scenario);
        RoomInvitationResult sent = await service.SendAsync(CreateCommand(room.RoomId),
            room.Host, CancellationToken.None);
        await context.Database.ExecuteSqlRawAsync("DELETE FROM Friendships;");

        RoomInvitationResult result = await service.RespondAsync(new RespondRoomInvitationCommand(
            sent.Invitation!.InvitationId, true), new LobbyParticipant(FriendUserId, "Friend"),
            CancellationToken.None);

        Assert.AreEqual(RoomInvitationOperationStatus.NotFriends, result.Status);
    }

    private static RoomInvitationsService CreateService(AtariGoDbContext database,
        RoomTransportTestContext scenario, RecordingRoomInvitationEmailSender? sender = null)
    {
        RoomInvitationEmailDeliveryService delivery = new RoomInvitationEmailDeliveryService(
            new EmailDeliveryService(sender ?? new RecordingRoomInvitationEmailSender()),
            new RoomInvitationEmailLimiter(scenario.Time));
        return new RoomInvitationsService(database, scenario.Rooms,
            new FriendMutationCoordinator(), delivery);
    }

    private static PrivateRoom CreateRoom(RoomTransportTestContext scenario)
    {
        return scenario.Rooms.CreatePrivateRoom(new LobbyParticipant(HostUserId, "Host"),
            new LobbyConfiguration(CaptureGoal, GameTimeSeconds, TurnTimeSeconds)).Room!;
    }

    private static SendRoomInvitationCommand CreateCommand(int roomId)
    {
        return new SendRoomInvitationCommand(roomId, FriendUserId)
        {
            SendByEmail = true, CultureName = "es-MX"
        };
    }

    private static Task AddFriendshipAsync(AtariGoDbContext database)
    {
        return database.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
    }
}
