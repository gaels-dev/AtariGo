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
        using SessionConnectionLease host = registry.Register(new SessionConnectionInfo(
            1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(2, "GuestPlayer",
            false) } })!;
        using SessionConnectionLease guest = registry.Register(new SessionConnectionInfo(
            2, 2, "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync("guest", 1,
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
        using SessionConnectionLease host = registry.Register(new SessionConnectionInfo(
            1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(2, "GuestPlayer",
            false) } })!;
        using SessionConnectionLease guest = registry.Register(new SessionConnectionInfo(
            2, 2, "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync("guest", 1,
            CancellationToken.None);
        RemoveFriendshipResult? repeated = await service.RemoveFriendshipAsync("guest",
            1, CancellationToken.None);
        Assert.AreEqual(RemoveFriendshipResult.NotFriends, repeated);
    }

    [TestMethod]
    public async Task RemoveFriendship_ExistingPair_PreservesOtherFriendshipsAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        FriendshipsService service = CreateService(context, registry, mutations);

        await service.RemoveFriendshipAsync("guest", 1, CancellationToken.None);
        int[] remaining = await context.Friendships.OrderBy(pair => pair.FriendUserId)
            .Select(pair => pair.FriendUserId).ToArrayAsync();

        Assert.AreSequenceEqual(new[] { 3 }, remaining);
    }

    [TestMethod]
    public async Task RemoveFriendship_ExistingPair_LeavesHostConnectionInfoFriendsEmptyAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(new SessionConnectionInfo(
            1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(2, "GuestPlayer",
            false) } })!;
        using SessionConnectionLease guest = registry.Register(new SessionConnectionInfo(
            2, 2, "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync("guest", 1,
            CancellationToken.None);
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
        using SessionConnectionLease host = registry.Register(new SessionConnectionInfo(
            1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(2, "GuestPlayer",
            false) } })!;
        using SessionConnectionLease guest = registry.Register(new SessionConnectionInfo(
            2, 2, "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync("guest", 1,
            CancellationToken.None);
        Assert.IsEmpty(guest.ConnectionInfo.Friends);
    }

    [TestMethod]
    public async Task RemoveFriendship_ExistingPair_IdentifiesFriendInHostNotificationAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(new SessionConnectionInfo(
            1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(2, "GuestPlayer",
            false) } })!;
        using SessionConnectionLease guest = registry.Register(new SessionConnectionInfo(
            2, 2, "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync("guest", 1,
            CancellationToken.None);
        host.OutboundEvents.Reader.TryRead(out SessionServerEvent? hostEvent);
        guest.OutboundEvents.Reader.TryRead(out SessionServerEvent? guestEvent);
        Assert.AreEqual(2, hostEvent?.FriendshipRemoved?.FriendUserId);
    }

    [TestMethod]
    public async Task RemoveFriendship_ExistingPair_IdentifiesHostInFriendNotificationAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(new SessionConnectionInfo(
            1, 1, "Host") { Friends = new[] { new FriendPresenceEntry(2, "GuestPlayer",
            false) } })!;
        using SessionConnectionLease guest = registry.Register(new SessionConnectionInfo(
            2, 2, "GuestPlayer") { Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
        while (host.OutboundEvents.Reader.TryRead(out _))
        {
        }

        FriendshipsService service = CreateService(context, registry, mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync("guest", 1,
            CancellationToken.None);
        host.OutboundEvents.Reader.TryRead(out SessionServerEvent? hostEvent);
        guest.OutboundEvents.Reader.TryRead(out SessionServerEvent? guestEvent);
        Assert.AreEqual(1, guestEvent?.FriendshipRemoved?.FriendUserId);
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
