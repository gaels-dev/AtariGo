using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using AtariGo.Server.Tests.Support;
using AtariGo.Server.Infrastructure.Email;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;
using AtariGo.Server.Infrastructure.Security;
using AtariGo.Server.Tests.Features.Authentication.Transport.PasswordRecovery;

namespace AtariGo.Server.Tests.Features.Authentication.Application;

[TestClass]
[TestCategory("Integration")]
public sealed class AuthenticationServiceTests
{
    private const string Password = "OriginalSecret8";
    private readonly GameOperationGate _operations = new GameOperationGate();

    [TestCleanup]
    public void Cleanup()
    {
        _operations.Dispose();
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task LoginAsync_StoredCredentialAsPassword_RejectsWithoutCreatingSessionAsync(
        bool storesPlaintext)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        User user = CreateUser();
        string stored = storesPlaintext ? Password : new PasswordHasher<User>()
            .HashPassword(user, Password);
        user.Credential = new Credential { PasswordHash = stored };
        await SeedAsync(context, user);
        using var pending = new PendingLoginStore(TimeProvider.System,
            Options.Create(new LoginVerificationOptions()));
        using var connections = new SessionConnectionRegistry();
        AuthenticationService service = CreateService(context, pending, connections);
        LoginOperationResult result = await service.LoginAsync(new LoginCommand
        {
            Identifier = user.UserName,
            Password = stored
        },
            CancellationToken.None);
        Assert.AreEqual(LoginStatus.InvalidCredentials, result.Status);
        Assert.AreEqual(string.Empty, result.SessionToken);
        Assert.AreEqual(0, await context.Sessions.CountAsync());
        Assert.AreEqual(stored, await context.Credentials.AsNoTracking()
            .Select(credential => credential.PasswordHash).SingleAsync());
    }

    [TestMethod]
    [DataRow(false, Password)]
    [DataRow(true, Password)]
    [DataRow(false, " x ")]
    [DataRow(true, " café\U0001F512 ")]
    public async Task LoginAsync_VerifiedPassword_RequiresCodeAndRefreshesHashWhenNeededAsync(
        bool usesOlderHash, string password)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        User user = CreateUser();
        var hasher = new PasswordHasher<User>();
        PasswordHasher<User> originalHasher = usesOlderHash
            ? new PasswordHasher<User>(Options.Create(new PasswordHasherOptions
            {
                CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV2
            })) : hasher;
        string originalHash = originalHasher.HashPassword(user, password);
        user.Credential = new Credential { PasswordHash = originalHash };
        await SeedAsync(context, user);
        using var pending = new PendingLoginStore(TimeProvider.System,
            Options.Create(new LoginVerificationOptions()));
        using var connections = new SessionConnectionRegistry();
        AuthenticationService service = CreateService(context, pending, connections);
        LoginOperationResult result = await service.LoginAsync(new LoginCommand
        {
            Identifier = user.Email,
            Password = password
        },
            CancellationToken.None);
        string savedHash = await context.Credentials.AsNoTracking()
            .Select(credential => credential.PasswordHash).SingleAsync();
        Assert.AreEqual(LoginStatus.ChallengeRequired, result.Status);
        Assert.AreEqual(string.Empty, result.SessionToken);
        Assert.AreEqual(0, await context.Sessions.CountAsync());
        Assert.AreEqual(usesOlderHash, originalHash != savedHash);
        Assert.AreEqual(PasswordVerificationResult.Success,
            hasher.VerifyHashedPassword(user, savedHash, password));
    }

    [TestMethod]
    [DataRow(0xD800)]
    [DataRow(0xDBFF)]
    [DataRow(0xDC00)]
    [DataRow(0xDFFF)]
    public async Task LoginAsync_UnpairedSurrogate_RecordsFailureWithoutCreatingSessionAsync(
        int code)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        User user = CreateUser();
        string originalHash = new PasswordHasher<User>().HashPassword(user, Password);
        user.Credential = new Credential { PasswordHash = originalHash };
        await SeedAsync(context, user);
        using var pending = new PendingLoginStore(TimeProvider.System,
            Options.Create(new LoginVerificationOptions()));
        using var connections = new SessionConnectionRegistry();
        AuthenticationService service = CreateService(context, pending, connections);
        var command = new LoginCommand
        {
            Identifier = user.UserName,
            Password = "secret" + (char)code
        };

        LoginOperationResult result = await service.LoginAsync(command, CancellationToken.None);

        Credential saved = await context.Credentials.AsNoTracking().SingleAsync();
        Assert.AreEqual(LoginStatus.InvalidCredentials, result.Status);
        Assert.AreEqual(string.Empty, command.Password);
        Assert.AreEqual(string.Empty, result.SessionToken);
        Assert.AreEqual(1, saved.FailedAttempts);
        Assert.AreEqual(originalHash, saved.PasswordHash);
        Assert.AreEqual(0, await context.AuthenticationCodes.CountAsync());
        Assert.AreEqual(0, await context.Sessions.CountAsync());
    }

    private static User CreateUser()
    {
        return new User
        {
            UserName = "Player",
            Email = "player@example.test",
            State = "Active",
            RegistrationDate = DateTime.UtcNow
        };
    }

    private AuthenticationService CreateService(AtariGoDbContext context,
        PendingLoginStore pending, SessionConnectionRegistry connections)
    {
        TimeProvider time = TimeProvider.System;
        var games = new GameSessionRegistry(time, _operations);
        var revoker = new RecoverySessionRevoker(connections, games, time);
        var attempts = new LoginAttemptService(context, time, connections, revoker);
        IOptions<PasswordRecoveryOptions> recovery = Options.Create(new PasswordRecoveryOptions
        {
            HmacKey = new string('K', 64)
        });
        IOptions<LoginVerificationOptions> login = Options.Create(new LoginVerificationOptions());
        var protector = new AuthenticationCodeProtector(recovery.Value.HmacKey);
        var issuance = new AuthenticationCodeIssuanceService(context, login, recovery, time);
        var email = new RecordingEmailSender { ExpectedRecipient = "player@example.test" };
        var delivery = new LoginCodeDeliveryService(context, new EmailDeliveryService(email),
            protector, issuance, time);
        var challenges = new LoginChallengeService(context, delivery, attempts,
            new SessionTokenProvider(), pending);
        return new AuthenticationService(context, new PasswordHasher<User>(), attempts, challenges);
    }

    private static async Task SeedAsync(AtariGoDbContext context, User user)
    {
        context.Users.Add(user);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
    }
}
