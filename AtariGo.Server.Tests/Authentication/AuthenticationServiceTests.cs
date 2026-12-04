using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using AtariGo.Server.Application.Authentication;
using AtariGo.Server.Application.Email;
using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Games.Sessions;
using AtariGo.Server.Application.PasswordRecovery;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Security;
using AtariGo.Server.Tests.Games;
using AtariGo.Server.Tests.PasswordRecovery;

namespace AtariGo.Server.Tests.Authentication;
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
    [DataRow(false, "MatchesResultStatus")]
    [DataRow(true, "MatchesResultStatus")]
    [DataRow(false, "MatchesResultSessionToken")]
    [DataRow(true, "MatchesResultSessionToken")]
    [DataRow(false, "MatchesContextSessionsCountAsync")]
    [DataRow(true, "MatchesContextSessionsCountAsync")]
    [DataRow(false, "MatchesCredentialCredentialPasswordHashSingleAsync")]
    [DataRow(true, "MatchesCredentialCredentialPasswordHashSingleAsync")]
    public async Task LoginAsync_StoredCredentialAsPassword_MatchesExpectedValuesAsync(
        bool storesPlaintext,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        User user = CreateUser();
        string stored = storesPlaintext ? Password : new PasswordHasher<User>().HashPassword(
            user,
            Password);
        user.Credential = new Credential
        {
            PasswordHash = stored
        };
        await SeedAsync(context, user);
        using var pending = new PendingLoginStore(
            TimeProvider.System,
            Options.Create(new LoginVerificationOptions()));
        using var connections = new SessionConnectionRegistry();
        AuthenticationService service = CreateService(context, pending, connections);
        LoginOperationResult result = await service.LoginAsync(
            new LoginCommand { Identifier = user.UserName, Password = stored },
            CancellationToken.None);
        observations["MatchesResultStatus"] = (
            (object? )(LoginStatus.InvalidCredentials),
            (object? )(result.Status));
        observations["MatchesResultSessionToken"] = (
            (object? )(string.Empty),
            (object? )(result.SessionToken));
        observations["MatchesContextSessionsCountAsync"] = (
            (object? )(0),
            (object? )(await context.Sessions.CountAsync()));
        observations["MatchesCredentialCredentialPasswordHashSingleAsync"] = (
            (object? )(stored),
            (object? )(await context.Credentials.AsNoTracking().Select(
                credential => credential.PasswordHash).SingleAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(false, Password, "MatchesResultStatus")]
    [DataRow(true, Password, "MatchesResultStatus")]
    [DataRow(false, " x ", "MatchesResultStatus")]
    [DataRow(true, " café\U0001F512 ", "MatchesResultStatus")]
    [DataRow(false, Password, "MatchesResultSessionToken")]
    [DataRow(true, Password, "MatchesResultSessionToken")]
    [DataRow(false, " x ", "MatchesResultSessionToken")]
    [DataRow(true, " café\U0001F512 ", "MatchesResultSessionToken")]
    [DataRow(false, Password, "MatchesContextSessionsCountAsync")]
    [DataRow(true, Password, "MatchesContextSessionsCountAsync")]
    [DataRow(false, " x ", "MatchesContextSessionsCountAsync")]
    [DataRow(true, " café\U0001F512 ", "MatchesContextSessionsCountAsync")]
    [DataRow(false, Password, "MatchesOriginalHashSavedHash")]
    [DataRow(true, Password, "MatchesOriginalHashSavedHash")]
    [DataRow(false, " x ", "MatchesOriginalHashSavedHash")]
    [DataRow(true, " café\U0001F512 ", "MatchesOriginalHashSavedHash")]
    [DataRow(false, Password, "MatchesVerifyHashedPasswordUserSavedHashPassword")]
    [DataRow(true, Password, "MatchesVerifyHashedPasswordUserSavedHashPassword")]
    [DataRow(false, " x ", "MatchesVerifyHashedPasswordUserSavedHashPassword")]
    [DataRow(true, " café\U0001F512 ", "MatchesVerifyHashedPasswordUserSavedHashPassword")]
    public async Task LoginAsync_VerifiedPassword_MatchesExpectedValuesAsync(
        bool usesOlderHash,
        string password,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        User user = CreateUser();
        var hasher = new PasswordHasher<User>();
        PasswordHasher<User> originalHasher = usesOlderHash ? new PasswordHasher<User>(
            Options.Create(
                new PasswordHasherOptions {
                    CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV2 })) : hasher;
        string originalHash = originalHasher.HashPassword(user, password);
        user.Credential = new Credential
        {
            PasswordHash = originalHash
        };
        await SeedAsync(context, user);
        using var pending = new PendingLoginStore(
            TimeProvider.System,
            Options.Create(new LoginVerificationOptions()));
        using var connections = new SessionConnectionRegistry();
        AuthenticationService service = CreateService(context, pending, connections);
        LoginOperationResult result = await service.LoginAsync(
            new LoginCommand { Identifier = user.Email, Password = password },
            CancellationToken.None);
        string savedHash = await context.Credentials.AsNoTracking().Select(
            credential => credential.PasswordHash).SingleAsync();
        observations["MatchesResultStatus"] = (
            (object? )(LoginStatus.ChallengeRequired),
            (object? )(result.Status));
        observations["MatchesResultSessionToken"] = (
            (object? )(string.Empty),
            (object? )(result.SessionToken));
        observations["MatchesContextSessionsCountAsync"] = (
            (object? )(0),
            (object? )(await context.Sessions.CountAsync()));
        observations["MatchesOriginalHashSavedHash"] = (
            (object? )(usesOlderHash),
            (object? )(originalHash != savedHash));
        observations["MatchesVerifyHashedPasswordUserSavedHashPassword"] = (
            (object? )(PasswordVerificationResult.Success),
            (object? )(hasher.VerifyHashedPassword(user, savedHash, password)));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(0xD800, "MatchesResultStatus")]
    [DataRow(0xDBFF, "MatchesResultStatus")]
    [DataRow(0xDC00, "MatchesResultStatus")]
    [DataRow(0xDFFF, "MatchesResultStatus")]
    [DataRow(0xD800, "MatchesCommandPassword")]
    [DataRow(0xDBFF, "MatchesCommandPassword")]
    [DataRow(0xDC00, "MatchesCommandPassword")]
    [DataRow(0xDFFF, "MatchesCommandPassword")]
    [DataRow(0xD800, "MatchesResultSessionToken")]
    [DataRow(0xDBFF, "MatchesResultSessionToken")]
    [DataRow(0xDC00, "MatchesResultSessionToken")]
    [DataRow(0xDFFF, "MatchesResultSessionToken")]
    [DataRow(0xD800, "MatchesSavedFailedAttempts")]
    [DataRow(0xDBFF, "MatchesSavedFailedAttempts")]
    [DataRow(0xDC00, "MatchesSavedFailedAttempts")]
    [DataRow(0xDFFF, "MatchesSavedFailedAttempts")]
    [DataRow(0xD800, "MatchesSavedPasswordHash")]
    [DataRow(0xDBFF, "MatchesSavedPasswordHash")]
    [DataRow(0xDC00, "MatchesSavedPasswordHash")]
    [DataRow(0xDFFF, "MatchesSavedPasswordHash")]
    [DataRow(0xD800, "MatchesContextAuthenticationCodesCountAsync")]
    [DataRow(0xDBFF, "MatchesContextAuthenticationCodesCountAsync")]
    [DataRow(0xDC00, "MatchesContextAuthenticationCodesCountAsync")]
    [DataRow(0xDFFF, "MatchesContextAuthenticationCodesCountAsync")]
    [DataRow(0xD800, "MatchesContextSessionsCountAsync")]
    [DataRow(0xDBFF, "MatchesContextSessionsCountAsync")]
    [DataRow(0xDC00, "MatchesContextSessionsCountAsync")]
    [DataRow(0xDFFF, "MatchesContextSessionsCountAsync")]
    public async Task LoginAsync_UnpairedSurrogate_MatchesExpectedValuesAsync(
        int code,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        User user = CreateUser();
        string originalHash = new PasswordHasher<User>().HashPassword(user, Password);
        user.Credential = new Credential
        {
            PasswordHash = originalHash
        };
        await SeedAsync(context, user);
        using var pending = new PendingLoginStore(
            TimeProvider.System,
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
        observations["MatchesResultStatus"] = (
            (object? )(LoginStatus.InvalidCredentials),
            (object? )(result.Status));
        observations["MatchesCommandPassword"] = (
            (object? )(string.Empty),
            (object? )(command.Password));
        observations["MatchesResultSessionToken"] = (
            (object? )(string.Empty),
            (object? )(result.SessionToken));
        observations["MatchesSavedFailedAttempts"] = (
            (object? )(1),
            (object? )(saved.FailedAttempts));
        observations["MatchesSavedPasswordHash"] = (
            (object? )(originalHash),
            (object? )(saved.PasswordHash));
        observations["MatchesContextAuthenticationCodesCountAsync"] = (
            (object? )(0),
            (object? )(await context.AuthenticationCodes.CountAsync()));
        observations["MatchesContextSessionsCountAsync"] = (
            (object? )(0),
            (object? )(await context.Sessions.CountAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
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


    private AuthenticationService CreateService(
        AtariGoDbContext context,
        PendingLoginStore pending,
        SessionConnectionRegistry connections)
    {
        TimeProvider time = TimeProvider.System;
        var games = new GameSessionRegistry(time, _operations);
        var revoker = new RecoverySessionRevoker(connections, games, time);
        var attempts = new LoginAttemptService(context, time, connections, revoker);
        IOptions<PasswordRecoveryOptions> recovery = Options.Create(
            new PasswordRecoveryOptions { HmacKey = new string ('K', 64) });
        IOptions<LoginVerificationOptions> login = Options.Create(new LoginVerificationOptions());
        var protector = new AuthenticationCodeProtector(recovery.Value.HmacKey);
        var issuance = new AuthenticationCodeIssuanceService(context, login, recovery, time);
        var email = new RecordingEmailSender
        {
            ExpectedRecipient = "player@example.test"
        };
        var delivery = new LoginCodeDeliveryService(
            context,
            new EmailDeliveryService(email),
            protector,
            issuance,
            time);
        var challenges = new LoginChallengeService(
            context,
            delivery,
            attempts,
            new SessionTokenProvider(),
            pending);
        return new AuthenticationService(context, new PasswordHasher<User>(), attempts, challenges);
    }


    private static async Task SeedAsync(AtariGoDbContext context, User user)
    {
        context.Users.Add(user);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
    }
}