using AtariGo.Contracts;
using AtariGo.Server.Application.Sessions;

namespace AtariGo.Server.Tests.Profile;
[TestClass]
[TestCategory("Unit")]
public sealed class SessionNameUpdateTests
{
    [TestMethod]
    public void UpdateUserName_ConnectedFriend_AcceptsReceived()
    {
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(
            new SessionConnectionInfo(10, 1, "First") {
                Friends = new[] { new FriendPresenceEntry(2, "Second", false) } })!;
        using SessionConnectionLease second = registry.Register(
            new SessionConnectionInfo(20, 2, "Second") {
                Friends = new[] { new FriendPresenceEntry(1, "First", true) } })!;
        while (second.OutboundEvents.Reader.TryRead(out _))
        {
        }

        registry.UpdateUserName(1, "Renamed");
        bool received = second.OutboundEvents.Reader.TryRead(out SessionServerEvent? message);
        Assert.IsTrue(received);
        registry.Remove(first);
        registry.Remove(second);
    }


    [TestMethod]
    public void UpdateUserName_ConnectedFriend_HasMessage()
    {
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(
            new SessionConnectionInfo(10, 1, "First") {
                Friends = new[] { new FriendPresenceEntry(2, "Second", false) } })!;
        using SessionConnectionLease second = registry.Register(
            new SessionConnectionInfo(20, 2, "Second") {
                Friends = new[] { new FriendPresenceEntry(1, "First", true) } })!;
        while (second.OutboundEvents.Reader.TryRead(out _))
        {
        }

        registry.UpdateUserName(1, "Renamed");
        bool received = second.OutboundEvents.Reader.TryRead(out SessionServerEvent? message);
        Assert.IsNotNull(message);
        registry.Remove(first);
        registry.Remove(second);
    }


    [TestMethod]
    [DataRow("MatchesFirstConnectionInfoUserName")]
    [DataRow("MatchesSecondConnectionInfoFriendsUserName")]
    [DataRow("MatchesMessageFriendPresenceChangedFriendUserName")]
    public void UpdateUserName_ConnectedFriend_MatchesExpectedValues(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(
            new SessionConnectionInfo(10, 1, "First") {
                Friends = new[] { new FriendPresenceEntry(2, "Second", false) } })!;
        using SessionConnectionLease second = registry.Register(
            new SessionConnectionInfo(20, 2, "Second") {
                Friends = new[] { new FriendPresenceEntry(1, "First", true) } })!;
        while (second.OutboundEvents.Reader.TryRead(out _))
        {
        }

        registry.UpdateUserName(1, "Renamed");
        bool received = second.OutboundEvents.Reader.TryRead(out SessionServerEvent? message);
        observations["MatchesFirstConnectionInfoUserName"] = (
            (object? )("Renamed"),
            (object? )(first.ConnectionInfo.UserName));
        observations["MatchesSecondConnectionInfoFriendsUserName"] = (
            (object? )("Renamed"),
            (object? )(second.ConnectionInfo.Friends[0].UserName));
        observations["MatchesMessageFriendPresenceChangedFriendUserName"] = (
            (object? )("Renamed"),
            (object? )(message!.FriendPresenceChanged.Friend.UserName));
        registry.Remove(first);
        registry.Remove(second);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }
}