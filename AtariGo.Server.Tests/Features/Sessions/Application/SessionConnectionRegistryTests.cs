using AtariGo.Server.Features.Sessions.Application;

namespace AtariGo.Server.Tests.Features.Sessions.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class SessionConnectionRegistryTests
{
    private const int PlayerId = 1;
    private const long OriginalSessionId = 10;
    private const long OtherSessionId = 20;

    [TestMethod]
    public void Register_DifferentSessionForConnectedUser_ReturnsNull()
    {
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(CreateInfo(OriginalSessionId))!;

        using SessionConnectionLease? second = registry.Register(CreateInfo(OtherSessionId));

        Assert.IsNull(second);
        registry.Remove(first);
    }

    [TestMethod]
    public void Register_DifferentSessionForConnectedUser_KeepsExistingConnectionActive()
    {
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(CreateInfo(OriginalSessionId))!;

        using SessionConnectionLease? second = registry.Register(CreateInfo(OtherSessionId));

        Assert.IsFalse(first.CancellationToken.IsCancellationRequested);
        registry.Remove(first);
    }

    [TestMethod]
    public void Register_DifferentSessionForConnectedUser_PreservesExistingSession()
    {
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(CreateInfo(OriginalSessionId))!;

        using SessionConnectionLease? second = registry.Register(CreateInfo(OtherSessionId));

        Assert.IsTrue(registry.IsSessionConnected(OriginalSessionId));
        registry.Remove(first);
    }

    [TestMethod]
    public void Register_DifferentSessionForConnectedUser_DoesNotRegisterNewSession()
    {
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(CreateInfo(OriginalSessionId))!;

        using SessionConnectionLease? second = registry.Register(CreateInfo(OtherSessionId));

        Assert.IsFalse(registry.IsSessionConnected(OtherSessionId));
        registry.Remove(first);
    }

    [TestMethod]
    public void Register_PreviousConnectionRemoved_RegistersNewSession()
    {
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(CreateInfo(OriginalSessionId))!;
        registry.Remove(first);

        using SessionConnectionLease second = registry.Register(CreateInfo(OtherSessionId))!;

        Assert.IsTrue(registry.IsSessionConnected(OtherSessionId));
        registry.Remove(second);
    }

    [TestMethod]
    public void Remove_OldConnection_ReturnsFalse()
    {
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(CreateInfo(OriginalSessionId))!;
        registry.Remove(first);
        using SessionConnectionLease second = registry.Register(CreateInfo(OtherSessionId))!;

        bool removed = registry.Remove(first);

        Assert.IsFalse(removed);
        registry.Remove(second);
    }

    [TestMethod]
    public void Remove_OldConnection_PreservesNewSession()
    {
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(CreateInfo(OriginalSessionId))!;
        registry.Remove(first);
        using SessionConnectionLease second = registry.Register(CreateInfo(OtherSessionId))!;

        registry.Remove(first);

        Assert.IsTrue(registry.IsSessionConnected(OtherSessionId));
        registry.Remove(second);
    }

    [TestMethod]
    public void Register_SameSessionReconnects_CancelsPreviousConnection()
    {
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(CreateInfo(OriginalSessionId))!;

        using SessionConnectionLease current = registry.Register(CreateInfo(OriginalSessionId))!;

        Assert.IsTrue(first.CancellationToken.IsCancellationRequested);
        registry.Remove(current);
    }

    [TestMethod]
    public void Remove_ReplacedConnection_ReturnsFalse()
    {
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(CreateInfo(OriginalSessionId))!;
        using SessionConnectionLease current = registry.Register(CreateInfo(OriginalSessionId))!;

        bool removed = registry.Remove(first);

        Assert.IsFalse(removed);
        registry.Remove(current);
    }

    [TestMethod]
    public void Remove_ReplacedConnection_PreservesCurrentSession()
    {
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(CreateInfo(OriginalSessionId))!;
        using SessionConnectionLease current = registry.Register(CreateInfo(OriginalSessionId))!;

        registry.Remove(first);

        Assert.IsTrue(registry.IsSessionConnected(OriginalSessionId));
        registry.Remove(current);
    }

    [TestMethod]
    public void Remove_ReplacedConnection_KeepsCurrentConnectionActive()
    {
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(CreateInfo(OriginalSessionId))!;
        using SessionConnectionLease current = registry.Register(CreateInfo(OriginalSessionId))!;

        registry.Remove(first);

        Assert.IsFalse(current.CancellationToken.IsCancellationRequested);
        registry.Remove(current);
    }

    private static SessionConnectionInfo CreateInfo(long sessionId)
    {
        return new SessionConnectionInfo(sessionId, PlayerId, "Player");
    }
}
