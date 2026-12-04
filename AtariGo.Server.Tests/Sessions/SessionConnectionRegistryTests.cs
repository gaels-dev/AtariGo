using AtariGo.Server.Application.Sessions;

namespace AtariGo.Server.Tests.Sessions;
[TestClass]
[TestCategory("Unit")]
public sealed class SessionConnectionRegistryTests
{
    [TestMethod]
    public void Register_DifferentSessionForConnectedUser_OmitsSecond()
    {
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(
            new SessionConnectionInfo(10, 1, "Player"))!;
        using SessionConnectionLease? second = registry.Register(
            new SessionConnectionInfo(20, 1, "Player"));
        Assert.IsNull(second);
        _ = registry.IsSessionConnected(10);
        _ = registry.IsSessionConnected(20);
        registry.Remove(first);
    }


    [TestMethod]
    [DataRow("RejectsFirstCancellationTokenIsCancellationRequested")]
    [DataRow("RejectsRegistryIsSessionConnected")]
    public void Register_DifferentSessionForConnectedUser_RejectsExpectedConditions(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(
            new SessionConnectionInfo(10, 1, "Player"))!;
        using SessionConnectionLease? second = registry.Register(
            new SessionConnectionInfo(20, 1, "Player"));
        observations["RejectsFirstCancellationTokenIsCancellationRequested"] = first.CancellationToken.IsCancellationRequested;
        _ = registry.IsSessionConnected(10);
        observations["RejectsRegistryIsSessionConnected"] = registry.IsSessionConnected(20);
        registry.Remove(first);
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public void Register_DifferentSessionForConnectedUser_AcceptsRegistryIsSessionConnected()
    {
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(
            new SessionConnectionInfo(10, 1, "Player"))!;
        using SessionConnectionLease? second = registry.Register(
            new SessionConnectionInfo(20, 1, "Player"));
        Assert.IsTrue(registry.IsSessionConnected(10));
        _ = registry.IsSessionConnected(20);
        registry.Remove(first);
    }


    [TestMethod]
    public void Remove_DisconnectedClient_HasSecond()
    {
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(
            new SessionConnectionInfo(10, 1, "Player"))!;
        registry.Remove(first);
        using SessionConnectionLease? second = registry.Register(
            new SessionConnectionInfo(20, 1, "Player"));
        Assert.IsNotNull(second);
        _ = registry.IsSessionConnected(20);
        _ = registry.Remove(first);
        _ = registry.IsSessionConnected(20);
        registry.Remove(second);
    }


    [TestMethod]
    [DataRow("AcceptsRegistryIsSessionConnected")]
    [DataRow("AcceptsRegistryIsSessionConnected2")]
    public void Remove_DisconnectedClient_AcceptsExpectedConditions(string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(
            new SessionConnectionInfo(10, 1, "Player"))!;
        registry.Remove(first);
        using SessionConnectionLease? second = registry.Register(
            new SessionConnectionInfo(20, 1, "Player"));
        observations["AcceptsRegistryIsSessionConnected"] = registry.IsSessionConnected(20);
        _ = registry.Remove(first);
        observations["AcceptsRegistryIsSessionConnected2"] = registry.IsSessionConnected(20);
        registry.Remove(second!);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public void Remove_DisconnectedClient_RejectsRegistryRemoveFirst()
    {
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(
            new SessionConnectionInfo(10, 1, "Player"))!;
        registry.Remove(first);
        using SessionConnectionLease? second = registry.Register(
            new SessionConnectionInfo(20, 1, "Player"));
        _ = registry.IsSessionConnected(20);
        Assert.IsFalse(registry.Remove(first));
        _ = registry.IsSessionConnected(20);
        registry.Remove(second!);
    }


    [TestMethod]
    public void Register_SameSessionReconnects_HasCurrent()
    {
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(
            new SessionConnectionInfo(10, 1, "Player"))!;
        using SessionConnectionLease? current = registry.Register(
            new SessionConnectionInfo(10, 1, "Player"));
        bool removed = registry.Remove(first);
        Assert.IsNotNull(current);
        _ = registry.IsSessionConnected(10);
        registry.Remove(current);
    }


    [TestMethod]
    [DataRow("AcceptsFirstCancellationTokenIsCancellationRequested")]
    [DataRow("AcceptsRegistryIsSessionConnected")]
    public void Register_SameSessionReconnects_AcceptsExpectedConditions(string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(
            new SessionConnectionInfo(10, 1, "Player"))!;
        using SessionConnectionLease? current = registry.Register(
            new SessionConnectionInfo(10, 1, "Player"));
        bool removed = registry.Remove(first);
        observations["AcceptsFirstCancellationTokenIsCancellationRequested"] = first.CancellationToken.IsCancellationRequested;
        observations["AcceptsRegistryIsSessionConnected"] = registry.IsSessionConnected(10);
        registry.Remove(current!);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("RejectsRemoved")]
    [DataRow("RejectsCurrentCancellationTokenIsCancellationRequested")]
    public void Register_SameSessionReconnects_RejectsExpectedConditions(string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        using var registry = new SessionConnectionRegistry();
        using SessionConnectionLease first = registry.Register(
            new SessionConnectionInfo(10, 1, "Player"))!;
        using SessionConnectionLease? current = registry.Register(
            new SessionConnectionInfo(10, 1, "Player"));
        bool removed = registry.Remove(first);
        observations["RejectsRemoved"] = removed;
        _ = registry.IsSessionConnected(10);
        observations["RejectsCurrentCancellationTokenIsCancellationRequested"] = current!.CancellationToken.IsCancellationRequested;
        registry.Remove(current!);
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }
}