using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Application.Matchmaking;
using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Games.Sessions;
using AtariGo.Server.Tests.Games;
using AtariGo.Server.Tests.RoomInvitations;
using AtariGo.Server.Security;

namespace AtariGo.Server.Tests.Matchmaking;

[TestClass]
[TestCategory("Unit")]
public sealed class GuestIdentityRegistryTests
{
    [TestMethod]
    [DataRow(3599, true)]
    [DataRow(3600, false)]
    [DataRow(3601, false)]
    public void Find_ExpiryBoundary_LogsKnownCauseAndRenewsOnlyValidIdentity(
        int elapsedSeconds, bool valid)
    {
        var time = new ManualTimeProvider();
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(time, operations);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var registry = new GuestIdentityRegistry(time, games,
            factory.CreateLogger<GuestIdentityRegistry>());
        IssuedGuestIdentity issued = registry.Create("Guest-Alex");
        time.Advance(TimeSpan.FromSeconds(elapsedSeconds));
        GuestIdentity? identity = registry.Find(issued.Credential);
        Assert.AreEqual(valid, identity is not null);
        if (valid)
        {
            Assert.AreEqual(time.GetUtcNow().AddHours(1), identity!.ExpiresAt);
            Assert.AreEqual(0, logs.Entries.Count);
        }
        else
        {
            (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
            Assert.AreEqual(LogLevel.Warning, level);
            Assert.IsTrue(message.Contains("guest identity expired", StringComparison.Ordinal));
            Assert.IsTrue(message.Contains(issued.Identity.GuestId.ToString(),
                StringComparison.Ordinal));
            Assert.IsFalse(message.Contains(issued.Credential, StringComparison.Ordinal));
            Assert.IsFalse(message.Contains(new SessionTokenProvider().Hash(issued.Credential),
                StringComparison.Ordinal));
            Assert.IsNull(exception);
            Assert.IsNull(registry.Find(issued.Credential));
            Assert.IsTrue(logs.Entries.Last().Message.Contains("does not match a stored guest",
                StringComparison.Ordinal));
        }
    }

    [TestMethod]
    public async Task Revoke_KnownGuest_LogsRevocationWithoutCredentialAsync()
    {
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(TimeProvider.System, operations);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var registry = new GuestIdentityRegistry(TimeProvider.System, games,
            factory.CreateLogger<GuestIdentityRegistry>());
        IssuedGuestIdentity issued = registry.Create("Guest-Alex");
        Assert.IsTrue(await registry.RevokeAsync(issued.Credential));
        Assert.AreEqual(LogLevel.Information, logs.Entries.Single().Level);
        Assert.IsTrue(logs.Entries.Single().Message.Contains("Guest identity revoked",
            StringComparison.Ordinal));
        Assert.IsFalse(logs.Entries.Single().Message.Contains(issued.Credential,
            StringComparison.Ordinal));
        Assert.IsNull(registry.Find(issued.Credential));
        Assert.IsTrue(logs.Entries.Last().Message.Contains("does not match a stored guest",
            StringComparison.Ordinal));
    }

    [TestMethod]
    public void Create_MaximumGuestName_PreservesPrefixAndRejectsLongerName()
    {
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(TimeProvider.System, operations);
        GuestIdentityRegistry registry = new GuestIdentityRegistry(TimeProvider.System, games,
            NullLogger<GuestIdentityRegistry>.Instance);
        string name = "Guest-" + new string('A', 15);

        IssuedGuestIdentity issued = registry.Create(name);

        Assert.AreEqual(21, issued.Identity.DisplayName.Length);
        void CreateLongerIdentity()
        {
            registry.Create(name + "A");
        }
        Assert.Throws<ArgumentOutOfRangeException>(CreateLongerIdentity);
    }

    [TestMethod]
    public async Task Create_FindAndRevoke_UsesTemporaryCredentialAsync()
    {
        // Arrange
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(TimeProvider.System, operations);
        IGuestIdentityRegistry registry = new GuestIdentityRegistry(TimeProvider.System, games,
            NullLogger<GuestIdentityRegistry>.Instance);

        // Act
        IssuedGuestIdentity issuedIdentity = registry.Create("Guest-Alex");
        GuestIdentity? foundIdentity = registry.Find(issuedIdentity.Credential);
        bool wasRevoked = await registry.RevokeAsync(issuedIdentity.Credential);

        // Assert
        Assert.IsNotNull(foundIdentity);
        Assert.AreEqual(issuedIdentity.Identity.GuestId, foundIdentity.GuestId);
        Assert.AreEqual("Guest-Alex", foundIdentity.DisplayName);
        Assert.IsTrue(wasRevoked);
        Assert.IsNull(registry.Find(issuedIdentity.Credential));
    }
}
