using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Tests.Support;
using AtariGo.Server.Tests.Features.Social.Support;
using AtariGo.Contracts;
using AtariGo.Server.Features.Social.Application.Friendships;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Features.Social.Application;
using AtariGo.Server.Data;

namespace AtariGo.Server.Tests.Features.Social.Application.Friendships;

[TestClass]
[TestCategory("Integration")]
public sealed class FriendshipsServiceTests
{

    [TestMethod]
    public async Task RemoveFriendship_ExistingPair_ReturnsRemovedResultAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(
            new SessionConnectionInfo(1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(
                2,
                "GuestPlayer",
                false) } })!;
        using SessionConnectionLease guest = registry.Register(
            new SessionConnectionInfo(
                2,
                2,
                "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        RemoveFriendshipResult? repeated = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);

        Assert.AreEqual(RemoveFriendshipResult.Removed, result);
    }

    [TestMethod]
    public async Task RemoveFriendship_ExistingPair_ReturnsNotFriendsRepeatedAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(
            new SessionConnectionInfo(1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(
                2,
                "GuestPlayer",
                false) } })!;
        using SessionConnectionLease guest = registry.Register(
            new SessionConnectionInfo(
                2,
                2,
                "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        RemoveFriendshipResult? repeated = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);

        Assert.AreEqual(RemoveFriendshipResult.NotFriends, repeated);
    }

    [TestMethod]
    public async Task
    RemoveFriendship_ExistingPair_PreservesExpectedContextFriendshipsCountAsyncAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(
            new SessionConnectionInfo(1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(
                2,
                "GuestPlayer",
                false) } })!;
        using SessionConnectionLease guest = registry.Register(
            new SessionConnectionInfo(
                2,
                2,
                "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        RemoveFriendshipResult? repeated = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);

        Assert.AreEqual(1, await context.Friendships.CountAsync());
    }

    [TestMethod]
    public async Task
    RemoveFriendship_ExistingPair_ConfirmsContextFriendshipsAnyAsyncPairPairFriendUsAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(
            new SessionConnectionInfo(1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(
                2,
                "GuestPlayer",
                false) } })!;
        using SessionConnectionLease guest = registry.Register(
            new SessionConnectionInfo(
                2,
                2,
                "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        RemoveFriendshipResult? repeated = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);

        Assert.IsTrue(await context.Friendships.AnyAsync(pair => pair.FriendUserId == 3));
    }

    [TestMethod]
    public async Task RemoveFriendship_ExistingPair_LeavesHostConnectionInfoFriendsEmptyAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(
            new SessionConnectionInfo(1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(
                2,
                "GuestPlayer",
                false) } })!;
        using SessionConnectionLease guest = registry.Register(
            new SessionConnectionInfo(
                2,
                2,
                "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        RemoveFriendshipResult? repeated = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        await context.Friendships.AnyAsync(pair => pair.FriendUserId == 3);

        Assert.IsEmpty(host.ConnectionInfo.Friends);
    }

    [TestMethod]
    public async Task RemoveFriendship_ExistingPair_LeavesGuestConnectionInfoFriendsEmptyAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(
            new SessionConnectionInfo(1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(
                2,
                "GuestPlayer",
                false) } })!;
        using SessionConnectionLease guest = registry.Register(
            new SessionConnectionInfo(
                2,
                2,
                "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        RemoveFriendshipResult? repeated = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        await context.Friendships.AnyAsync(pair => pair.FriendUserId == 3);

        Assert.IsEmpty(guest.ConnectionInfo.Friends);
    }

    [TestMethod]
    public async Task
    RemoveFriendship_ExistingPair_ConfirmsHostOutboundEventsReaderTryReadOutSessionSAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(
            new SessionConnectionInfo(1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(
                2,
                "GuestPlayer",
                false) } })!;
        using SessionConnectionLease guest = registry.Register(
            new SessionConnectionInfo(
                2,
                2,
                "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        RemoveFriendshipResult? repeated = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        await context.Friendships.AnyAsync(pair => pair.FriendUserId == 3);

        Assert.IsTrue(host.OutboundEvents.Reader.TryRead(out SessionServerEvent? hostEvent));
    }

    [TestMethod]
    public async Task
    RemoveFriendship_ExistingPair_ConfirmsGuestOutboundEventsReaderTryReadOutSessionAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(
            new SessionConnectionInfo(1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(
                2,
                "GuestPlayer",
                false) } })!;
        using SessionConnectionLease guest = registry.Register(
            new SessionConnectionInfo(
                2,
                2,
                "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        RemoveFriendshipResult? repeated = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        await context.Friendships.AnyAsync(pair => pair.FriendUserId == 3);
        host.OutboundEvents.Reader.TryRead(out SessionServerEvent? hostEvent);

        Assert.IsTrue(guest.OutboundEvents.Reader.TryRead(out SessionServerEvent? guestEvent));
    }

    [TestMethod]
    public async Task
    RemoveFriendship_ExistingPair_IdentifiesFriendInHostNotificationAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(
            new SessionConnectionInfo(1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(
                2,
                "GuestPlayer",
                false) } })!;
        using SessionConnectionLease guest = registry.Register(
            new SessionConnectionInfo(
                2,
                2,
                "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        RemoveFriendshipResult? repeated = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        await context.Friendships.AnyAsync(pair => pair.FriendUserId == 3);
        host.OutboundEvents.Reader.TryRead(out SessionServerEvent? hostEvent);
        guest.OutboundEvents.Reader.TryRead(out SessionServerEvent? guestEvent);

        Assert.AreEqual(2, hostEvent?.FriendshipRemoved?.FriendUserId);
    }

    [TestMethod]
    public async Task
    RemoveFriendship_ExistingPair_IdentifiesHostInFriendNotificationAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(
            new SessionConnectionInfo(1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(
                2,
                "GuestPlayer",
                false) } })!;
        using SessionConnectionLease guest = registry.Register(
            new SessionConnectionInfo(
                2,
                2,
                "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        RemoveFriendshipResult? repeated = await service.RemoveFriendshipAsync(
            "guest",
            1,
            CancellationToken.None);
        await context.Friendships.AnyAsync(pair => pair.FriendUserId == 3);
        host.OutboundEvents.Reader.TryRead(out SessionServerEvent? hostEvent);
        guest.OutboundEvents.Reader.TryRead(out SessionServerEvent? guestEvent);

        Assert.AreEqual(1, guestEvent?.FriendshipRemoved?.FriendUserId);
    }

    [TestMethod]
    public async Task RemoveFriendship_InvalidSession_PreservesFriendshipsAsync()
    {
        // Arrange
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendshipsService service = CreateService(
            context, new SessionConnectionRegistry(), mutations);

        // Act
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync(
            "invalid", 2, CancellationToken.None);

        // Assert
        Assert.IsNull(result);
        Assert.AreEqual(2, await context.Friendships.CountAsync());
    }

    [TestMethod]
    [DataRow(0, typeof(ArgumentOutOfRangeException))]
    [DataRow(-1, typeof(ArgumentOutOfRangeException))]
    [DataRow(1, typeof(ArgumentException))]
    public async Task RemoveFriendship_InvalidTarget_RejectsWithoutDeletingAsync(
        int friendUserId, Type expectedExceptionType)
    {
        // Arrange
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendshipsService service = CreateService(
            context, new SessionConnectionRegistry(), mutations);

        // Act
        Task<RemoveFriendshipResult?> operation = service.RemoveFriendshipAsync(
            "host", friendUserId, CancellationToken.None);

        // Assert
        ArgumentException failure = await Assert.ThrowsAsync<ArgumentException>(() => operation);
        Assert.AreEqual(expectedExceptionType, failure.GetType());
        Assert.AreEqual("friendUserId", failure.ParamName);
        Assert.AreEqual(2, await context.Friendships.CountAsync());
    }

    private static FriendshipsService CreateService(
        AtariGoDbContext context,
        SessionConnectionRegistry registry,
        FriendMutationCoordinator mutations)
    {
        return new FriendshipsService(context, new TestRoomSessionService(), registry,
            mutations, NullLogger<FriendshipsService>.Instance);
    }

    private static Task<int> SeedFriendshipsAsync(AtariGoDbContext context)
    {
        return context.Database.ExecuteSqlRawAsync("""
            INSERT INTO Friendships VALUES (1, 2, '2026-01-01'), (1, 3, '2026-01-01');
            """);
    }
}
