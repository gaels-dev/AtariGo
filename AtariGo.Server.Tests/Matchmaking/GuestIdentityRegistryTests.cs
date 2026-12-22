using Microsoft.Extensions.Logging;

using AtariGo.Server.Tests.Support;
using AtariGo.Contracts.Validation;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Infrastructure.Security;
using AtariGo.Server.Tests.RoomInvitations;

namespace AtariGo.Server.Tests.Matchmaking;

[TestClass]
[TestCategory("Unit")]
public sealed class GuestIdentityRegistryTests
{
    private const int IdentityLifetimeSeconds = 3600;
    private const string GuestName = "Guest-Alex";

    [TestMethod]
    public void Find_BeforeExpiry_RenewsValidIdentity()
    {
        // Arrange
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Time.Advance(TimeSpan.FromSeconds(IdentityLifetimeSeconds - 1));

        // Act
        GuestIdentity? identity = context.Registry.Find(issued.Credential);

        // Assert
        Assert.AreEqual(context.Time.GetUtcNow().AddHours(1), identity?.ExpiresAt);
    }

    [TestMethod]
    public void Find_ValidCredential_DoesNotWriteLog()
    {
        // Arrange
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);

        // Act
        context.Registry.Find(issued.Credential);

        // Assert
        Assert.AreEqual(0, context.Logs.Entries.Count);
    }

    [TestMethod]
    [DataRow(IdentityLifetimeSeconds)]
    [DataRow(IdentityLifetimeSeconds + 1)]
    public void Find_AtOrAfterExpiry_ReturnsNoIdentity(int elapsedSeconds)
    {
        // Arrange
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Time.Advance(TimeSpan.FromSeconds(elapsedSeconds));

        // Act
        GuestIdentity? identity = context.Registry.Find(issued.Credential);

        // Assert
        Assert.IsNull(identity);
    }

    [TestMethod]
    public void Find_ExpiredIdentity_LogsCauseWithoutCredential()
    {
        // Arrange
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Time.Advance(TimeSpan.FromSeconds(IdentityLifetimeSeconds));

        // Act
        context.Registry.Find(issued.Credential);

        // Assert
        (LogLevel level, string message, Exception? exception) = context.Logs.Entries.Single();
        Assert.AreEqual(LogLevel.Warning, level);
        Assert.IsTrue(message.Contains("guest identity expired", StringComparison.Ordinal));
        Assert.IsTrue(message.Contains(issued.Identity.GuestId.ToString(),
            StringComparison.Ordinal));
        Assert.IsFalse(message.Contains(issued.Credential, StringComparison.Ordinal));
        Assert.IsFalse(message.Contains(new SessionTokenProvider().Hash(issued.Credential),
            StringComparison.Ordinal));
        Assert.IsNull(exception);
    }

    [TestMethod]
    public void Find_AfterExpiredIdentityWasRemoved_ReturnsNoIdentity()
    {
        // Arrange
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Time.Advance(TimeSpan.FromSeconds(IdentityLifetimeSeconds));
        context.Registry.Find(issued.Credential);

        // Act
        GuestIdentity? identity = context.Registry.Find(issued.Credential);

        // Assert
        Assert.IsNull(identity);
    }

    [TestMethod]
    public void Find_AfterExpiredIdentityWasRemoved_LogsUnknownCredential()
    {
        // Arrange
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Time.Advance(TimeSpan.FromSeconds(IdentityLifetimeSeconds));
        context.Registry.Find(issued.Credential);

        // Act
        context.Registry.Find(issued.Credential);

        // Assert
        Assert.IsTrue(context.Logs.Entries.Last().Message.Contains(
            "does not match a stored guest", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Revoke_KnownGuest_ReturnsSuccessAsync()
    {
        // Arrange
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);

        // Act
        bool revoked = await context.Registry.RevokeAsync(issued.Credential);

        // Assert
        Assert.IsTrue(revoked);
    }

    [TestMethod]
    public async Task Revoke_KnownGuest_RemovesIdentityAsync()
    {
        // Arrange
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);

        // Act
        await context.Registry.RevokeAsync(issued.Credential);
        GuestIdentity? identity = context.Registry.Find(issued.Credential);

        // Assert
        Assert.IsNull(identity);
    }

    [TestMethod]
    public async Task Revoke_KnownGuest_LogsRevocationWithoutCredentialAsync()
    {
        // Arrange
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);

        // Act
        await context.Registry.RevokeAsync(issued.Credential);

        // Assert
        (LogLevel level, string message, _) = context.Logs.Entries.Single();
        Assert.AreEqual(LogLevel.Information, level);
        Assert.IsTrue(message.Contains("Guest identity revoked", StringComparison.Ordinal));
        Assert.IsFalse(message.Contains(issued.Credential, StringComparison.Ordinal));
    }

    [TestMethod]
    public void Create_MaximumGuestName_PreservesDisplayName()
    {
        // Arrange
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        string displayName = CreateMaximumGuestName();

        // Act
        IssuedGuestIdentity issued = context.Registry.Create(displayName);

        // Assert
        Assert.AreEqual(displayName, issued.Identity.DisplayName);
    }

    [TestMethod]
    public void Create_NameBeyondMaximum_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        string displayName = CreateMaximumGuestName() + "A";

        // Act
        void CreateLongerIdentity()
        {
            context.Registry.Create(displayName);
        }

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(CreateLongerIdentity);
    }

    [TestMethod]
    public void Find_CreatedCredential_ReturnsIssuedGuestIdentity()
    {
        // Arrange
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);

        // Act
        GuestIdentity? identity = context.Registry.Find(issued.Credential);

        // Assert
        Assert.AreEqual(issued.Identity.GuestId, identity?.GuestId);
    }

    private static string CreateMaximumGuestName()
    {
        const string prefix = "Guest-";
        int suffixLength = UserNameRules.MaximumGuestDisplayNameLength - prefix.Length;
        return prefix + new string('A', suffixLength);
    }

    private sealed class GuestIdentityTestContext : IDisposable
    {
        private readonly GameOperationGate _operations;
        private readonly LoggerFactory _loggerFactory;

        public GuestIdentityTestContext()
        {
            Time = new ManualTimeProvider();
            _operations = new GameOperationGate();
            GameSessionRegistry games = new GameSessionRegistry(Time, _operations);
            Logs = new GameStreamLogProvider();
            _loggerFactory = new LoggerFactory();
            _loggerFactory.AddProvider(Logs);
            Registry = new GuestIdentityRegistry(Time, games,
                _loggerFactory.CreateLogger<GuestIdentityRegistry>());
        }

        public ManualTimeProvider Time { get; }

        public GameStreamLogProvider Logs { get; }

        public GuestIdentityRegistry Registry { get; }

        public void Dispose()
        {
            _loggerFactory.Dispose();
            _operations.Dispose();
        }
    }
}
