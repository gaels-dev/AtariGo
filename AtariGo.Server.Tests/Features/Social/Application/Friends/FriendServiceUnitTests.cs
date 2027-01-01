using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Data;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Features.Social.Application;
using AtariGo.Server.Features.Social.Application.Friends;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Social.Application.Friends;

[TestClass]
[TestCategory("Unit")]
public sealed class FriendServiceUnitTests
{
    private const int HostId = 1;
    private const long RequestId = 1;

    [TestMethod]
    [DataRow("A")]
    [DataRow("ThisQueryIsTooLong")]
    [DataRow("  ")]
    public async Task SearchUsers_InvalidQuery_RejectsWithoutDatabaseAsync(string query)
    {
        using AtariGoDbContext context = CreateContext();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, registry, mutations);

        await Assert.ThrowsExactlyAsync<ArgumentException>(() =>
            service.SearchUsersAsync("host", query, CancellationToken.None));
    }

    [TestMethod]
    public async Task SearchUsers_InvalidSession_ReturnsNullWithoutDatabaseAsync()
    {
        using AtariGoDbContext context = CreateContext();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, registry, mutations);

        IReadOnlyList<FriendCandidateEntry>? result = await service.SearchUsersAsync(
            "invalid", "Al", CancellationToken.None);

        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task ListRequests_InvalidSession_ReturnsNullWithoutDatabaseAsync()
    {
        using AtariGoDbContext context = CreateContext();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, registry, mutations);

        IReadOnlyList<OutgoingFriendRequestEntry>? result =
            await service.ListFriendRequestsBySenderAsync("invalid", CancellationToken.None);

        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task CancelRequest_InvalidSession_ReturnsNullWithoutDatabaseAsync()
    {
        using AtariGoDbContext context = CreateContext();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, registry, mutations);

        CancelFriendRequestResult? result = await service.CancelFriendRequestAsync(
            "invalid", RequestId, CancellationToken.None);

        Assert.IsNull(result);
    }

    [TestMethod]
    [DataRow(0L)]
    [DataRow(-1L)]
    public async Task RespondToRequest_InvalidIdentifier_RejectsWithoutDatabaseAsync(long requestId)
    {
        using AtariGoDbContext context = CreateContext();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, registry, mutations);
        RespondToFriendRequestCommand command = new RespondToFriendRequestCommand(
            "guest", requestId, true);

        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() =>
            service.RespondToFriendRequestAsync(command, CancellationToken.None));
    }

    [TestMethod]
    public async Task SendRequest_SelfRecipient_RejectsWithoutDatabaseAsync()
    {
        using AtariGoDbContext context = CreateContext();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        FriendService service = CreateService(context, registry, mutations);

        SendFriendRequestResult? result = await service.SendFriendRequestAsync(
            "host", HostId, CancellationToken.None);

        Assert.AreEqual(SendFriendRequestResult.CannotRequestSelf, result);
    }

    private static AtariGoDbContext CreateContext()
    {
        return new AtariGoDbContext(new DbContextOptionsBuilder<AtariGoDbContext>().Options);
    }

    private static FriendService CreateService(AtariGoDbContext context,
        SessionConnectionRegistry registry, FriendMutationCoordinator mutations)
    {
        return new FriendService(context, new TestRoomSessionService(), registry,
            TimeProvider.System, mutations);
    }
}
