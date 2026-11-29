using AtariGo.Server.Application.Matchmaking;
using AtariGo.Server.Application.Games;

namespace AtariGo.Server.Tests.Matchmaking;

[TestClass]
[TestCategory("Unit")]
public sealed class GuestIdentityRegistryTests
{
    [TestMethod]
    public void Create_MaximumGuestName_PreservesPrefixAndRejectsLongerName()
    {
        using var operations = new GameOperationGate();
        var games = new GameSessionRegistry(TimeProvider.System, operations);
        GuestIdentityRegistry registry = new GuestIdentityRegistry(TimeProvider.System, games);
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
        IGuestIdentityRegistry registry = new GuestIdentityRegistry(TimeProvider.System, games);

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
