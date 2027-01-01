using Microsoft.Extensions.Logging;

using AtariGo.Server.Tests.Support;
using AtariGo.Contracts.Validation;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Infrastructure.Security;

namespace AtariGo.Server.Tests.Features.Matchmaking.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class GuestIdentityRegistryTests
{
    private const int IdentityLifetimeSeconds = 3600;
    private const string GuestName = "Guest-Alex";

    [TestMethod]
    public void Find_BeforeExpiry_RenewsValidIdentity()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Time.Advance(TimeSpan.FromSeconds(IdentityLifetimeSeconds - 1));
        GuestIdentity? identity = context.Registry.Find(issued.Credential);

        Assert.AreEqual(context.Time.GetUtcNow().AddSeconds(IdentityLifetimeSeconds),
            identity?.ExpiresAt);
    }

    [TestMethod]
    public void Find_ValidCredential_DoesNotWriteLog()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Registry.Find(issued.Credential);

        Assert.IsEmpty(context.Logs.Entries);
    }

    [TestMethod]
    [DataRow(IdentityLifetimeSeconds)]
    [DataRow(IdentityLifetimeSeconds + 1)]
    public void Find_AtOrAfterExpiry_ReturnsNoIdentity(int elapsedSeconds)
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Time.Advance(TimeSpan.FromSeconds(elapsedSeconds));
        GuestIdentity? identity = context.Registry.Find(issued.Credential);

        Assert.IsNull(identity);
    }

    [TestMethod]
    public void Find_ExpiredIdentity_ReturnsWarningLevel()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Time.Advance(TimeSpan.FromSeconds(IdentityLifetimeSeconds));
        context.Registry.Find(issued.Credential);
        (LogLevel level, string message, Exception? exception) = context.Logs.Entries.Single();

        Assert.AreEqual(LogLevel.Warning, level);
    }

    [TestMethod]
    public void Find_ExpiredIdentity_ConfirmsMessageContainingGuestIdentityExpired()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Time.Advance(TimeSpan.FromSeconds(IdentityLifetimeSeconds));
        context.Registry.Find(issued.Credential);
        (LogLevel level, string message, Exception? exception) = context.Logs.Entries.Single();

        Assert.IsTrue(message.Contains("guest identity expired", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Find_ExpiredIdentity_ConfirmsMessageContainingGuestId()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Time.Advance(TimeSpan.FromSeconds(IdentityLifetimeSeconds));
        context.Registry.Find(issued.Credential);
        (LogLevel level, string message, Exception? exception) = context.Logs.Entries.Single();

        Assert.IsTrue(message.Contains(issued.Identity.GuestId.ToString(),
            StringComparison.Ordinal));
    }

    [TestMethod]
    public void Find_ExpiredIdentity_RejectsMessageContainingIssuedCredential()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Time.Advance(TimeSpan.FromSeconds(IdentityLifetimeSeconds));
        context.Registry.Find(issued.Credential);
        (LogLevel level, string message, Exception? exception) = context.Logs.Entries.Single();

        Assert.IsFalse(message.Contains(issued.Credential, StringComparison.Ordinal));
    }

    [TestMethod]
    public void Find_ExpiredIdentity_RejectsMessageContainingHash()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Time.Advance(TimeSpan.FromSeconds(IdentityLifetimeSeconds));
        context.Registry.Find(issued.Credential);
        (LogLevel level, string message, Exception? exception) = context.Logs.Entries.Single();

        Assert.IsFalse(message.Contains(new SessionTokenProvider().Hash(
            issued.Credential), StringComparison.Ordinal));
    }

    [TestMethod]
    public void Find_ExpiredIdentity_LeavesExceptionUnset()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Time.Advance(TimeSpan.FromSeconds(IdentityLifetimeSeconds));
        context.Registry.Find(issued.Credential);
        (LogLevel level, string message, Exception? exception) = context.Logs.Entries.Single();

        Assert.IsNull(exception);
    }

    [TestMethod]
    public void Find_AfterExpiredIdentityWasRemoved_LogsUnknownCredential()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        context.Time.Advance(TimeSpan.FromSeconds(IdentityLifetimeSeconds));
        context.Registry.Find(issued.Credential);
        context.Registry.Find(issued.Credential);

        Assert.IsTrue(context.Logs.Entries.Last().Message.Contains(
            "does not match a stored guest", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Revoke_KnownGuest_ReturnsSuccessAsync()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        bool revoked = await context.Registry.RevokeAsync(issued.Credential);

        Assert.IsTrue(revoked);
    }

    [TestMethod]
    public async Task Revoke_KnownGuest_RemovesIdentityAsync()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        await context.Registry.RevokeAsync(issued.Credential);
        GuestIdentity? identity = context.Registry.Find(issued.Credential);

        Assert.IsNull(identity);
    }

    [TestMethod]
    public async Task Revoke_KnownGuest_ReturnsInformationLevelAsync()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        await context.Registry.RevokeAsync(issued.Credential);
        (LogLevel level, string message, _) = context.Logs.Entries.Single();

        Assert.AreEqual(LogLevel.Information, level);
    }

    [TestMethod]
    public async Task Revoke_KnownGuest_ConfirmsMessageContainingGuestIdentityRevokedAsync()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        await context.Registry.RevokeAsync(issued.Credential);
        (LogLevel level, string message, _) = context.Logs.Entries.Single();

        Assert.IsTrue(message.Contains("Guest identity revoked", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Revoke_KnownGuest_RejectsMessageContainingIssuedCredentialAsync()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        await context.Registry.RevokeAsync(issued.Credential);
        (LogLevel level, string message, _) = context.Logs.Entries.Single();

        Assert.IsFalse(message.Contains(issued.Credential, StringComparison.Ordinal));
    }

    [TestMethod]
    public void Create_MaximumGuestName_PreservesDisplayName()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        string displayName = CreateMaximumGuestName();
        IssuedGuestIdentity issued = context.Registry.Create(displayName);

        Assert.AreEqual(displayName, issued.Identity.DisplayName);
    }

    [TestMethod]
    public void Create_NameBeyondMaximum_ThrowsArgumentOutOfRangeException()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        string displayName = CreateMaximumGuestName() + "A";
        void CreateLongerIdentity()
        {
            context.Registry.Create(displayName);
        }

        Assert.Throws<ArgumentOutOfRangeException>(CreateLongerIdentity);
    }

    [TestMethod]
    public void Find_CreatedCredential_ReturnsIssuedGuestIdentity()
    {
        using GuestIdentityTestContext context = new GuestIdentityTestContext();
        IssuedGuestIdentity issued = context.Registry.Create(GuestName);
        GuestIdentity? identity = context.Registry.Find(issued.Credential);

        Assert.AreEqual(issued.Identity.GuestId, identity?.GuestId);
    }

    private static string CreateMaximumGuestName()
    {
        int suffixLength =
            UserNameRules.MaximumGuestDisplayNameLength - UserNameRules.GuestPrefix.Length;
        return UserNameRules.GuestPrefix + new string('A', suffixLength);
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
