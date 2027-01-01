using AtariGo.Contracts;
using AtariGo.Server.Features.Sessions.Application;

namespace AtariGo.Server.Tests.Features.Profiles.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class SessionNameUpdateTests
{
    private const int PlayerId = 1;
    private const int FriendId = 2;
    private const long PlayerSessionId = 10;
    private const long FriendSessionId = 20;
    private const string UpdatedName = "Renamed";

    [TestMethod]
    public void UpdateUserName_ConnectedPlayer_UpdatesOwnConnection()
    {
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using SessionConnectionLease player = registry.Register(CreatePlayer())!;

        registry.UpdateUserName(PlayerId, UpdatedName);

        Assert.AreEqual(UpdatedName, player.ConnectionInfo.UserName);
        registry.Remove(player);
    }

    [TestMethod]
    public void UpdateUserName_ConnectedFriend_UpdatesCachedFriendName()
    {
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using SessionConnectionLease player = registry.Register(CreatePlayer())!;
        using SessionConnectionLease friend = registry.Register(CreateFriend())!;

        registry.UpdateUserName(PlayerId, UpdatedName);

        Assert.AreEqual(UpdatedName, friend.ConnectionInfo.Friends[0].UserName);
        registry.Remove(player);
        registry.Remove(friend);
    }

    [TestMethod]
    public void UpdateUserName_ConnectedFriend_SendsUpdatedName()
    {
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using SessionConnectionLease player = registry.Register(CreatePlayer())!;
        using SessionConnectionLease friend = registry.Register(CreateFriend())!;
        while (friend.OutboundEvents.Reader.TryRead(out _))
        {
        }

        registry.UpdateUserName(PlayerId, UpdatedName);
        friend.OutboundEvents.Reader.TryRead(out SessionServerEvent? message);

        Assert.AreEqual(UpdatedName, message?.FriendPresenceChanged?.Friend?.UserName);
        registry.Remove(player);
        registry.Remove(friend);
    }

    private static SessionConnectionInfo CreatePlayer()
    {
        return new SessionConnectionInfo(PlayerSessionId, PlayerId, "First")
        {
            Friends = new[] { new FriendPresenceEntry(FriendId, "Second", false) }
        };
    }

    private static SessionConnectionInfo CreateFriend()
    {
        return new SessionConnectionInfo(FriendSessionId, FriendId, "Second")
        {
            Friends = new[] { new FriendPresenceEntry(PlayerId, "First", true) }
        };
    }
}
