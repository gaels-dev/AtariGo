using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Data;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Features.Social.Application;
using AtariGo.Server.Features.Social.Application.Friendships;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Social.Application.Friendships;

[TestClass]
[TestCategory("Unit")]
public sealed class FriendshipsServiceUnitTests
{
    [TestMethod]
    public async Task RemoveFriendship_InvalidSession_ReturnsNullWithoutDatabaseAsync()
    {
        using AtariGoDbContext context = CreateContext();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        FriendshipsService service = CreateService(context, registry, mutations);

        RemoveFriendshipResult? result = await service.RemoveFriendshipAsync(
            "invalid", 2, CancellationToken.None);

        Assert.IsNull(result);
    }

    [TestMethod]
    [DataRow(0, typeof(ArgumentOutOfRangeException))]
    [DataRow(-1, typeof(ArgumentOutOfRangeException))]
    [DataRow(1, typeof(ArgumentException))]
    public async Task RemoveFriendship_InvalidTarget_RejectsWithoutDatabaseAsync(
        int friendUserId, Type expected)
    {
        using AtariGoDbContext context = CreateContext();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        FriendshipsService service = CreateService(context, registry, mutations);

        ArgumentException? failure =
            await TestExceptionCapture.CaptureAsync<ArgumentException>(() =>
                service.RemoveFriendshipAsync("host", friendUserId, CancellationToken.None));

        Assert.AreEqual(expected, failure?.GetType());
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(1)]
    public async Task RemoveFriendship_InvalidTarget_IdentifiesInvalidParameterAsync(
        int friendUserId)
    {
        using AtariGoDbContext context = CreateContext();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        FriendshipsService service = CreateService(context, registry, mutations);

        ArgumentException? failure =
            await TestExceptionCapture.CaptureAsync<ArgumentException>(() =>
                service.RemoveFriendshipAsync("host", friendUserId, CancellationToken.None));

        Assert.AreEqual("friendUserId", failure?.ParamName);
    }

    private static AtariGoDbContext CreateContext()
    {
        return new AtariGoDbContext(new DbContextOptionsBuilder<AtariGoDbContext>().Options);
    }

    private static FriendshipsService CreateService(AtariGoDbContext context,
        SessionConnectionRegistry registry, FriendMutationCoordinator mutations)
    {
        return new FriendshipsService(context, new TestRoomSessionService(), registry, mutations,
            NullLogger<FriendshipsService>.Instance);
    }
}
