using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using AtariGo.Contracts;
using AtariGo.Server.Application.Friendships;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Application.Social;
using AtariGo.Server.Data;
using AtariGo.Server.Tests.Rooms;

namespace AtariGo.Server.Tests.Friends;
[TestClass]
[TestCategory("Integration")]
public sealed class FriendshipsServiceTests
{
    [TestMethod]
    [DataRow("MatchesResult")]
    [DataRow("MatchesRepeated")]
    [DataRow("MatchesContextFriendshipsCountAsync")]
    [DataRow("MatchesHostEventFriendshipRemovedFriendUserId")]
    [DataRow("MatchesGuestEventFriendshipRemovedFriendUserId")]
    public async Task RemoveFriendship_ExistingPair_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(
            new SessionConnectionInfo(1, 1, "Host") {
                Friends = new[] { new FriendPresenceEntry(2, "GuestPlayer", false) } })!;
        using SessionConnectionLease guest = registry.Register(
            new SessionConnectionInfo(2, 2, "GuestPlayer") {
                Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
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
        observations["MatchesResult"] = (
            (object? )(global::AtariGo.Server.Application.Friendships.RemoveFriendshipResult? )(RemoveFriendshipResult.Removed),
            (object? )(result));
        observations["MatchesRepeated"] = (
            (object? )(global::AtariGo.Server.Application.Friendships.RemoveFriendshipResult? )(RemoveFriendshipResult.NotFriends),
            (object? )(repeated));
        observations["MatchesContextFriendshipsCountAsync"] = (
            (object? )(1),
            (object? )(await context.Friendships.CountAsync()));
        _ = await context.Friendships.AnyAsync(pair => pair.FriendUserId == 3);
        _ = host.OutboundEvents.Reader.TryRead(out SessionServerEvent? hostEvent);
        _ = guest.OutboundEvents.Reader.TryRead(out SessionServerEvent? guestEvent);
        observations["MatchesHostEventFriendshipRemovedFriendUserId"] = (
            (object? )(2),
            (object? )(hostEvent!.FriendshipRemoved.FriendUserId));
        observations["MatchesGuestEventFriendshipRemovedFriendUserId"] = (
            (object? )(1),
            (object? )(guestEvent!.FriendshipRemoved.FriendUserId));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsAnyAsyncPairPairFriendUserId")]
    [DataRow("AcceptsTryReadOutSessionServerEventHostEvent")]
    [DataRow("AcceptsTryReadOutSessionServerEventGuestEvent")]
    public async Task RemoveFriendship_ExistingPair_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(
            new SessionConnectionInfo(1, 1, "Host") {
                Friends = new[] { new FriendPresenceEntry(2, "GuestPlayer", false) } })!;
        using SessionConnectionLease guest = registry.Register(
            new SessionConnectionInfo(2, 2, "GuestPlayer") {
                Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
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
        _ = await context.Friendships.CountAsync();
        observations["AcceptsAnyAsyncPairPairFriendUserId"] = await context.Friendships.AnyAsync(
            pair => pair.FriendUserId == 3);
        global::AtariGo.Contracts.SessionServerEvent hostEvent = default !;
        observations["AcceptsTryReadOutSessionServerEventHostEvent"] = host.OutboundEvents.Reader.TryRead(
            out hostEvent!);
        global::AtariGo.Contracts.SessionServerEvent guestEvent = default !;
        observations["AcceptsTryReadOutSessionServerEventGuestEvent"] = guest.OutboundEvents.Reader.TryRead(
            out guestEvent!);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("HasCount")]
    [DataRow("HasCount2")]
    public async Task RemoveFriendship_ExistingPair_HasCountExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (int Value0, int Value1)>();
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease host = registry.Register(
            new SessionConnectionInfo(1, 1, "Host") {
                Friends = new[] { new FriendPresenceEntry(2, "GuestPlayer", false) } })!;
        using SessionConnectionLease guest = registry.Register(
            new SessionConnectionInfo(2, 2, "GuestPlayer") {
                Friends = new[] { new FriendPresenceEntry(1, "Host", true) } })!;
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
        _ = await context.Friendships.CountAsync();
        _ = await context.Friendships.AnyAsync(pair => pair.FriendUserId == 3);
        observations["HasCount"] = (0, System.Linq.Enumerable.Count(host.ConnectionInfo.Friends));
        observations["HasCount2"] = (0, System.Linq.Enumerable.Count(guest.ConnectionInfo.Friends));
        _ = host.OutboundEvents.Reader.TryRead(out SessionServerEvent? hostEvent);
        _ = guest.OutboundEvents.Reader.TryRead(out SessionServerEvent? guestEvent);
        (int expectedObservation, int actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task RemoveFriendship_InvalidSession_OmitsResultAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendshipsService service = CreateService(
            context,
            new SessionConnectionRegistry(),
            mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync(
            "invalid",
            2,
            CancellationToken.None);
        Assert.IsNull(result);
        _ = await context.Friendships.CountAsync();
    }


    [TestMethod]
    public async Task RemoveFriendship_InvalidSession_MatchesContextFriendshipsCountAsyncAsync()
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendshipsService service = CreateService(
            context,
            new SessionConnectionRegistry(),
            mutations);
        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync(
            "invalid",
            2,
            CancellationToken.None);
        Assert.AreEqual(2, await context.Friendships.CountAsync());
    }


    [TestMethod]
    [DataRow(0, typeof(ArgumentOutOfRangeException))]
    [DataRow(-1, typeof(ArgumentOutOfRangeException))]
    [DataRow(1, typeof(ArgumentException))]
    public async Task RemoveFriendship_InvalidTarget_ThrowsAsyncOperationAsync(
        int friendUserId,
        Type expectedExceptionType)
    {
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendshipsService service = CreateService(
            context,
            new SessionConnectionRegistry(),
            mutations);
        Task<RemoveFriendshipResult?> operation = service.RemoveFriendshipAsync(
            "host",
            friendUserId,
            CancellationToken.None);
        ArgumentException failure = await Assert.ThrowsAsync<ArgumentException>(() => operation);
        _ = failure.GetType();
        _ = await context.Friendships.CountAsync();
    }


    [TestMethod]
    [DataRow(0, typeof(ArgumentOutOfRangeException), "MatchesFailureGetType")]
    [DataRow(-1, typeof(ArgumentOutOfRangeException), "MatchesFailureGetType")]
    [DataRow(1, typeof(ArgumentException), "MatchesFailureGetType")]
    [DataRow(0, typeof(ArgumentOutOfRangeException), "MatchesFailureParamName")]
    [DataRow(-1, typeof(ArgumentOutOfRangeException), "MatchesFailureParamName")]
    [DataRow(1, typeof(ArgumentException), "MatchesFailureParamName")]
    [DataRow(0, typeof(ArgumentOutOfRangeException), "MatchesContextFriendshipsCountAsync")]
    [DataRow(-1, typeof(ArgumentOutOfRangeException), "MatchesContextFriendshipsCountAsync")]
    [DataRow(1, typeof(ArgumentException), "MatchesContextFriendshipsCountAsync")]
    public async Task RemoveFriendship_InvalidTarget_MatchesExpectedValuesAsync(
        int friendUserId,
        Type expectedExceptionType,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedFriendshipsAsync(context);
        using var mutations = new FriendMutationCoordinator();
        FriendshipsService service = CreateService(
            context,
            new SessionConnectionRegistry(),
            mutations);
        Task<RemoveFriendshipResult?> operation = service.RemoveFriendshipAsync(
            "host",
            friendUserId,
            CancellationToken.None);
        ArgumentException failure = await ExceptionRecorder.RecordAsync<ArgumentException>(
            () => operation);
        observations["MatchesFailureGetType"] = (
            (object? )(expectedExceptionType),
            (object? )(failure.GetType()));
        observations["MatchesFailureParamName"] = (
            (object? )("friendUserId"),
            (object? )(failure.ParamName));
        observations["MatchesContextFriendshipsCountAsync"] = (
            (object? )(2),
            (object? )(await context.Friendships.CountAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static FriendshipsService CreateService(
        AtariGoDbContext context,
        SessionConnectionRegistry registry,
        FriendMutationCoordinator mutations)
    {
        return new FriendshipsService(
            context,
            new TestRoomSessionService(),
            registry,
            mutations,
            NullLogger<FriendshipsService>.Instance);
    }


    private static Task<int> SeedFriendshipsAsync(AtariGoDbContext context)
    {
        return context.Database.ExecuteSqlRawAsync("""
            INSERT INTO Friendships VALUES (1, 2, '2026-01-01'), (1, 3, '2026-01-01');
            """);
    }
}