using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Grpc.Core;
using AtariGo.Contracts;
using AtariGo.Server.Application.Authentication;
using AtariGo.Server.Application.PasswordRecovery;
using AtariGo.Server.Application.Credentials;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Tests.PasswordRecovery;

namespace AtariGo.Server.Tests.Authentication;
[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed partial class AuthenticationGrpcServiceTests
{
    [TestMethod]
    [DataRow("MatchesFirstLoginResult")]
    [DataRow("MatchesSecondLoginResult")]
    [DataRow("MatchesFirstRecoveryStatus")]
    [DataRow("MatchesSecondRecoveryStatus")]
    public async Task Requests_ForgedIpHeaders_MatchesExpectedValuesAsync(string observationName)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Services.GetRequiredService<IOptions<LoginVerificationOptions>>(
            ).Value.IpRequestsPerHour = 1;
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>(
            ).Value.IpRequestsPerHour = 1;
        var client = new AtariGo.Contracts.Authentication.AuthenticationClient(host.Channel);
        Metadata firstHeaders = CreateForgedAddressHeaders("203.0.113.1");
        Metadata secondHeaders = CreateForgedAddressHeaders("203.0.113.2");
        var login = new LoginRequest
        {
            Identifier = "Missing",
            Password = "Password9"
        };
        LoginResponse firstLogin = await client.LoginAsync(login, firstHeaders);
        LoginResponse secondLogin = await client.LoginAsync(login, secondHeaders);
        var recovery = new PasswordRecoveryRequest
        {
            Identifier = "Missing"
        };
        PasswordRecoveryResponse firstRecovery = await host.Client.RequestPasswordRecoveryAsync(
            recovery,
            firstHeaders);
        PasswordRecoveryResponse secondRecovery = await host.Client.RequestPasswordRecoveryAsync(
            recovery,
            secondHeaders);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesFirstLoginResult" => (
                (object? )(LoginResult.InvalidCredentials),
                (object? )(firstLogin.Result)),
            "MatchesSecondLoginResult" => (
                (object? )(LoginResult.RateLimited),
                (object? )(secondLogin.Result)),
            "MatchesFirstRecoveryStatus" => (
                (object? )(RecoveryStatus.Accepted),
                (object? )(firstRecovery.Status)),
            "MatchesSecondRecoveryStatus" => (
                (object? )(RecoveryStatus.RateLimited),
                (object? )(secondRecovery.Status)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesConfirmedResult")]
    [DataRow("MatchesFROMSysTablesSingleAsync")]
    [DataRow("MatchesIDDboCredentialsSingleAsync")]
    [DataRow("MatchesIDDboAuthenticationCodesSingleAsync")]
    public async Task Login_ExistingSchema_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        LoginResponse pending = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        observations["MatchesConfirmedResult"] = (
            (object? )(LoginResult.Success),
            (object? )(confirmed.Result));
        observations["MatchesFROMSysTablesSingleAsync"] = (
            (object? )(17),
            (object? )(await context.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS Value FROM sys.tables").SingleAsync()));
        observations["MatchesIDDboCredentialsSingleAsync"] = ((object? )(5), (object? )(await context.Database.SqlQueryRaw<int>("""
            SELECT COUNT(*) AS Value FROM sys.columns
            WHERE object_id = OBJECT_ID('dbo.Credentials')
            """).SingleAsync()));
        observations["MatchesIDDboAuthenticationCodesSingleAsync"] = ((object? )(8), (object? )(await context.Database.SqlQueryRaw<int>("""
            SELECT COUNT(*) AS Value FROM sys.columns
            WHERE object_id = OBJECT_ID('dbo.AuthenticationCodes')
            """).SingleAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesStaleResult")]
    [DataRow("MatchesResendResult")]
    [DataRow("MatchesConfirmedResult")]
    public async Task VerifyLoginCode_ServerRestart_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse previous = await LoginAsync(host);
        string previousCode = host.Email.Codes.Last();
        await host.RestartAsync();
        LoginResponse stale = await VerifyAsync(host, previous.ChallengeToken, previousCode);
        LoginResponse resend = await ResendAsync(host, previous.ChallengeToken);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse current = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(
            host,
            current.ChallengeToken,
            host.Email.Codes.Last());
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesStaleResult" => (
                (object? )(LoginResult.InvalidChallenge),
                (object? )(stale.Result)),
            "MatchesResendResult" => (
                (object? )(LoginResult.InvalidChallenge),
                (object? )(resend.Result)),
            "MatchesConfirmedResult" => (
                (object? )(LoginResult.Success),
                (object? )(confirmed.Result)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesCrossedResult")]
    [DataRow("MatchesConfirmedResult")]
    [DataRow("MatchesCrossedSessionToken")]
    public async Task VerifyLoginCode_CodeFromAnotherAttempt_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse first = await LoginAsync(host);
        string firstCode = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse second = await LoginAsync(host);
        string secondCode = host.Email.Codes.Last();
        LoginResponse crossed = await VerifyAsync(host, second.ChallengeToken, firstCode);
        LoginResponse confirmed = await VerifyAsync(host, second.ChallengeToken, secondCode);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesCrossedResult" => (
                (object? )(LoginResult.InvalidCode),
                (object? )(crossed.Result)),
            "MatchesConfirmedResult" => (
                (object? )(LoginResult.Success),
                (object? )(confirmed.Result)),
            "MatchesCrossedSessionToken" => (
                (object? )(string.Empty),
                (object? )(crossed.SessionToken)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task VerifyLoginCode_CodeFromAnotherAttempt_AreNotEqualSecondChallengeTokenAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse first = await LoginAsync(host);
        string firstCode = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse second = await LoginAsync(host);
        string secondCode = host.Email.Codes.Last();
        LoginResponse crossed = await VerifyAsync(host, second.ChallengeToken, firstCode);
        LoginResponse confirmed = await VerifyAsync(host, second.ChallengeToken, secondCode);
        Assert.AreNotEqual(first.ChallengeToken, second.ChallengeToken);
    }


    [TestMethod]
    [DataRow("MatchesCurrentResult")]
    [DataRow("MatchesLateResult")]
    [DataRow("MatchesConfirmedResult")]
    public async Task ResendLoginCode_PreviousDeliveryFailsLate_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        host.Email.FailDelivery = true;
        host.Email.SendStarted = started;
        host.Email.SendCompletion = release.Task;
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        Task<LoginResponse> previous = ResendAsync(host, pending.ChallengeToken);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        LoginResponse current;
        try
        {
            host.Email.SendCompletion = null;
            host.Email.FailDelivery = false;
            host.Clock.Advance(TimeSpan.FromSeconds(60));
            current = await ResendAsync(host, pending.ChallengeToken);
        }
        finally
        {
            release.TrySetResult();
        }

        LoginResponse late = await previous;
        LoginResponse confirmed = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesCurrentResult" => (
                (object? )(LoginResult.ChallengeRequired),
                (object? )(current.Result)),
            "MatchesLateResult" => (
                (object? )(LoginResult.InvalidChallenge),
                (object? )(late.Result)),
            "MatchesConfirmedResult" => (
                (object? )(LoginResult.Success),
                (object? )(confirmed.Result)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesLateResult")]
    [DataRow("MatchesConfirmedResult")]
    public async Task ResendLoginCode_CancelledDuringDelivery_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        host.Email.SendStarted = started;
        host.Email.SendCompletion = release.Task;
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        Task<LoginResponse> resend = ResendAsync(host, pending.ChallengeToken);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        try
        {
            var client = new Contracts.Authentication.AuthenticationClient(host.Channel);
            await client.CancelLoginAsync(
                new CancelLoginRequest { ChallengeToken = pending.ChallengeToken });
        }
        finally
        {
            release.TrySetResult();
        }

        LoginResponse late = await resend;
        LoginResponse confirmed = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesLateResult" => (
                (object? )(LoginResult.InvalidChallenge),
                (object? )(late.Result)),
            "MatchesConfirmedResult" => (
                (object? )(LoginResult.InvalidChallenge),
                (object? )(confirmed.Result)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        ResendLoginCode_CodeWriteFails_ThrowsAsyncResendAsyncHostPendingChallengeTokenAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailLoginCode ON dbo.AuthenticationCodes AFTER INSERT AS
            THROW 51000, 'Simulated code write failure.', 1;
            """);
        await Assert.ThrowsAsync<Grpc.Core.RpcException>(
            () => ResendAsync(host, pending.ChallengeToken));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailLoginCode;");
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);
        _ = await context.AuthenticationCodes.CountAsync();
    }


    [TestMethod]
    [DataRow("MatchesConfirmedResult")]
    [DataRow("MatchesContextAuthenticationCodesCountAsync")]
    [DataRow("MatchesHostEmailCodesCount")]
    public async Task ResendLoginCode_CodeWriteFails_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailLoginCode ON dbo.AuthenticationCodes AFTER INSERT AS
            THROW 51000, 'Simulated code write failure.', 1;
            """);
        await ExceptionRecorder.RecordAsync<Grpc.Core.RpcException>(
            () => ResendAsync(host, pending.ChallengeToken));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailLoginCode;");
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);
        observations["MatchesConfirmedResult"] = (
            (object? )(LoginResult.Success),
            (object? )(confirmed.Result));
        observations["MatchesContextAuthenticationCodesCountAsync"] = (
            (object? )(1),
            (object? )(await context.AuthenticationCodes.CountAsync()));
        observations["MatchesHostEmailCodesCount"] = (
            (object? )(1),
            (object? )(host.Email.Codes.Count));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesPendingResult")]
    [DataRow("MatchesDeniedResult")]
    [DataRow("MatchesRecoveredStatus")]
    [DataRow("MatchesResentResult")]
    public async Task ResendLoginCode_PasswordRecoveredAfterMailFailure_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.FailDelivery = true;
        LoginResponse pending = await LoginAsync(host);
        string undelivered = host.Email.LastAttemptedCode;
        LoginResponse denied = await VerifyAsync(host, pending.ChallengeToken, undelivered);
        host.Email.FailDelivery = false;
        await host.RequestAsync();
        PasswordRecoveryResponse recovered = await host.ResetAsync(host.CreateReset());
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse resent = await ResendAsync(host, pending.ChallengeToken);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesPendingResult" => (
                (object? )(LoginResult.DeliveryFailed),
                (object? )(pending.Result)),
            "MatchesDeniedResult" => (
                (object? )(LoginResult.InvalidChallenge),
                (object? )(denied.Result)),
            "MatchesRecoveredStatus" => (
                (object? )(RecoveryStatus.Reset),
                (object? )(recovered.Status)),
            "MatchesResentResult" => (
                (object? )(LoginResult.InvalidChallenge),
                (object? )(resent.Result)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesResentResult")]
    [DataRow("MatchesConfirmedResult")]
    public async Task VerifyLoginCode_LastEmissionNearIssuanceDeadline_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromMinutes(29));
        LoginResponse resent = await ResendAsync(host, pending.ChallengeToken);
        host.Clock.Advance(TimeSpan.FromMinutes(9));
        LoginResponse confirmed = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResentResult" => (
                (object? )(LoginResult.ChallengeRequired),
                (object? )(resent.Result)),
            "MatchesConfirmedResult" => (
                (object? )(LoginResult.Success),
                (object? )(confirmed.Result)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesFullResult")]
    [DataRow("MatchesConfirmedResult")]
    [DataRow("MatchesNextResult")]
    [DataRow("MatchesHostEmailCodesCount")]
    public async Task Login_PendingStoreAtCapacity_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<LoginVerificationOptions>>(
            ).Value.MaximumPendingLogins = 1;
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse full = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse next = await LoginAsync(host);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesFullResult" => ((object? )(LoginResult.Unavailable), (object? )(full.Result)),
            "MatchesConfirmedResult" => (
                (object? )(LoginResult.Success),
                (object? )(confirmed.Result)),
            "MatchesNextResult" => (
                (object? )(LoginResult.ChallengeRequired),
                (object? )(next.Result)),
            "MatchesHostEmailCodesCount" => ((object? )(2), (object? )(host.Email.Codes.Count)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesPendingRetryAtUnixSeconds")]
    [DataRow("MatchesEarlyResult")]
    [DataRow("MatchesEarlyRetryAtUnixSeconds")]
    [DataRow("MatchesHostEmailCodesCount")]
    public async Task Login_CustomResendDelay_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<LoginVerificationOptions>>(
            ).Value.ResendSeconds = 120;
        LoginResponse pending = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse early = await ResendAsync(host, pending.ChallengeToken);
        observations["MatchesPendingRetryAtUnixSeconds"] = (
            (object? )(host.Clock.GetUtcNow().AddSeconds(60).ToUnixTimeSeconds()),
            (object? )(pending.RetryAtUnixSeconds));
        observations["MatchesEarlyResult"] = (
            (object? )(LoginResult.RateLimited),
            (object? )(early.Result));
        observations["MatchesEarlyRetryAtUnixSeconds"] = (
            (object? )(pending.RetryAtUnixSeconds),
            (object? )(early.RetryAtUnixSeconds));
        observations["MatchesHostEmailCodesCount"] = (
            (object? )(1),
            (object? )(host.Email.Codes.Count));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(true, "MatchesResultResult")]
    [DataRow(false, "MatchesResultResult")]
    [DataRow(true, "MatchesResultSessionToken")]
    [DataRow(false, "MatchesResultSessionToken")]
    [DataRow(true, "MatchesContextAuthenticationCodesCountAsync")]
    [DataRow(false, "MatchesContextAuthenticationCodesCountAsync")]
    [DataRow(true, "MatchesItemItemFailedAttemptsSingleAsync")]
    [DataRow(false, "MatchesItemItemFailedAttemptsSingleAsync")]
    public async Task Login_MissingEmailConfiguration_MatchesExpectedValuesAsync(
        bool missingSmtp,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        if (missingSmtp)
        {
            host.Email.IsConfigured = false;
        }
        else
        {
            host.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<AtariGo.Server.Application.PasswordRecovery.PasswordRecoveryOptions>>(
                ).Value.HmacKey = string.Empty;
        }

        LoginResponse result = await LoginAsync(host);
        observations["MatchesResultResult"] = (
            (object? )(LoginResult.Unavailable),
            (object? )(result.Result));
        observations["MatchesResultSessionToken"] = (
            (object? )(string.Empty),
            (object? )(result.SessionToken));
        await using AtariGoDbContext context = host.Database.CreateContext();
        observations["MatchesContextAuthenticationCodesCountAsync"] = (
            (object? )(0),
            (object? )(await context.AuthenticationCodes.CountAsync()));
        observations["MatchesItemItemFailedAttemptsSingleAsync"] = (
            (object? )(0),
            (object? )(await context.Credentials.Where(item => item.UserId == 1).Select(
                item => item.FailedAttempts).SingleAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ResendLoginCode_ConcurrentConfirmation_MatchesFinalResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string previous = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        await using AtariGoDbContext context = host.Database.CreateContext();
        int before = await context.Sessions.CountAsync();
        Task<LoginResponse> resend = ResendAsync(host, pending.ChallengeToken);
        Task<LoginResponse> verify = VerifyAsync(host, pending.ChallengeToken, previous);
        await Task.WhenAll(resend, verify);
        if ((await verify).Result != LoginResult.Success)
        {
            LoginResponse final = await VerifyAsync(
                host,
                pending.ChallengeToken,
                host.Email.Codes.Last());
            Assert.AreEqual(LoginResult.Success, final.Result);
        }

        _ = await context.Sessions.CountAsync();
        _ = (await resend).Result is LoginResult.ChallengeRequired or LoginResult.InvalidChallenge;
    }


    [TestMethod]
    public async Task
        ResendLoginCode_ConcurrentConfirmation_MatchesContextSessionsCountAsync2Async()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string previous = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        await using AtariGoDbContext context = host.Database.CreateContext();
        int before = await context.Sessions.CountAsync();
        Task<LoginResponse> resend = ResendAsync(host, pending.ChallengeToken);
        Task<LoginResponse> verify = VerifyAsync(host, pending.ChallengeToken, previous);
        await Task.WhenAll(resend, verify);
        if ((await verify).Result != LoginResult.Success)
        {
            LoginResponse final = await VerifyAsync(
                host,
                pending.ChallengeToken,
                host.Email.Codes.Last());
        }

        Assert.AreEqual(before + 1, await context.Sessions.CountAsync());
        _ = (await resend).Result is LoginResult.ChallengeRequired or LoginResult.InvalidChallenge;
    }


    [TestMethod]
    public async Task
        ResendLoginCode_ConcurrentConfirmation_AcceptsChallengeRequiredOrLoginResultInvalidChallengeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string previous = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        await using AtariGoDbContext context = host.Database.CreateContext();
        int before = await context.Sessions.CountAsync();
        Task<LoginResponse> resend = ResendAsync(host, pending.ChallengeToken);
        Task<LoginResponse> verify = VerifyAsync(host, pending.ChallengeToken, previous);
        await Task.WhenAll(resend, verify);
        if ((await verify).Result != LoginResult.Success)
        {
            LoginResponse final = await VerifyAsync(
                host,
                pending.ChallengeToken,
                host.Email.Codes.Last());
        }

        _ = await context.Sessions.CountAsync();
        Assert.IsTrue(
            (await resend).Result is LoginResult.ChallengeRequired or LoginResult.InvalidChallenge);
    }


    [TestMethod]
    [DataRow("MatchesPendingResult")]
    [DataRow("MatchesPendingSessionToken")]
    [DataRow("MatchesPendingMaskedEmail")]
    [DataRow("MatchesReplyResultLoginResultSuccess")]
    [DataRow("MatchesReplyResultLoginResultInvalidChallenge")]
    [DataRow("MatchesContextSessionsCountAsync")]
    [DataRow("MatchesHostEmailLastMessageBody")]
    public async Task Login_CorrectPassword_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        int sessionsBefore = await context.Sessions.CountAsync();
        LoginResponse[] replies = await Task.WhenAll(
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()),
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));
        observations["MatchesPendingResult"] = (
            (object? )(LoginResult.ChallengeRequired),
            (object? )(pending.Result));
        observations["MatchesPendingSessionToken"] = (
            (object? )(string.Empty),
            (object? )(pending.SessionToken));
        observations["MatchesPendingMaskedEmail"] = (
            (object? )("O***@example.test"),
            (object? )(pending.MaskedEmail));
        observations["MatchesReplyResultLoginResultSuccess"] = (
            (object? )(1),
            (object? )(replies.Count(reply => reply.Result == LoginResult.Success)));
        observations["MatchesReplyResultLoginResultInvalidChallenge"] = (
            (object? )(1),
            (object? )(replies.Count(reply => reply.Result == LoginResult.InvalidChallenge)));
        observations["MatchesContextSessionsCountAsync"] = (
            (object? )(sessionsBefore + 1),
            (object? )(await context.Sessions.CountAsync()));
        AuthenticationCode saved = await context.AuthenticationCodes.AsNoTracking().SingleAsync();
        observations["MatchesHostEmailLastMessageBody"] = (
            (object? )(string.Empty),
            (object? )(host.Email.LastMessage?.Body));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task Login_CorrectPassword_HasSavedUsedAtAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        int sessionsBefore = await context.Sessions.CountAsync();
        LoginResponse[] replies = await Task.WhenAll(
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()),
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));
        _ = await context.Sessions.CountAsync();
        AuthenticationCode saved = await context.AuthenticationCodes.AsNoTracking().SingleAsync();
        Assert.IsNotNull(saved.UsedAt);
    }


    [TestMethod]
    public async Task Login_CorrectPassword_AreNotEqualSavedCodeHashAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        int sessionsBefore = await context.Sessions.CountAsync();
        LoginResponse[] replies = await Task.WhenAll(
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()),
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));
        _ = await context.Sessions.CountAsync();
        AuthenticationCode saved = await context.AuthenticationCodes.AsNoTracking().SingleAsync();
        Assert.AreNotEqual(host.Email.Codes.Last(), saved.CodeHash);
    }


    [TestMethod]
    [DataRow("MatchesUnknownResult")]
    [DataRow("MatchesWrongToString")]
    [DataRow("MatchesHostEmailCodesCount")]
    [DataRow("MatchesItemItemFailedAttemptsSingleAsync")]
    public async Task Login_UnknownAccountAndWrongPassword_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse unknown = await LoginAsync(host, "Missing", "Wrong8");
        LoginResponse wrong = await LoginAsync(host, "Owner", "Wrong8");
        observations["MatchesUnknownResult"] = (
            (object? )(LoginResult.InvalidCredentials),
            (object? )(unknown.Result));
        observations["MatchesWrongToString"] = (
            (object? )(unknown.ToString()),
            (object? )(wrong.ToString()));
        observations["MatchesHostEmailCodesCount"] = (
            (object? )(0),
            (object? )(host.Email.Codes.Count));
        await using AtariGoDbContext context = host.Database.CreateContext();
        observations["MatchesItemItemFailedAttemptsSingleAsync"] = (
            (object? )(1),
            (object? )(await context.Credentials.Where(item => item.UserId == 1).Select(
                item => item.FailedAttempts).SingleAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesBlockedResult")]
    [DataRow("MatchesDeniedResult")]
    [DataRow("MatchesBlockedRetryAtUnixSeconds")]
    [DataRow("MatchesConfirmedResult")]
    [DataRow("MatchesItemItemFailedAttemptsSingleAsync")]
    public async Task VerifyLoginCode_CombinedFailures_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await LoginAsync(host, "Owner", "Wrong8");
        await LoginAsync(host, "Owner", "Wrong8");
        LoginResponse pending = await LoginAsync(host);
        string wrong = "000000";
        if (host.Email.Codes.Last() == wrong)
        {
            wrong = "111111";
        }

        LoginResponse blocked = await VerifyAsync(host, pending.ChallengeToken, wrong);
        LoginResponse denied = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromMinutes(15));
        LoginResponse next = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(
            host,
            next.ChallengeToken,
            host.Email.Codes.Last());
        observations["MatchesBlockedResult"] = (
            (object? )(LoginResult.TemporarilyLocked),
            (object? )(blocked.Result));
        observations["MatchesDeniedResult"] = (
            (object? )(LoginResult.TemporarilyLocked),
            (object? )(denied.Result));
        observations["MatchesBlockedRetryAtUnixSeconds"] = (
            (object? )(host.Clock.GetUtcNow().ToUnixTimeSeconds()),
            (object? )(blocked.RetryAtUnixSeconds));
        observations["MatchesConfirmedResult"] = (
            (object? )(LoginResult.Success),
            (object? )(confirmed.Result));
        await using AtariGoDbContext context = host.Database.CreateContext();
        observations["MatchesItemItemFailedAttemptsSingleAsync"] = (
            (object? )(0),
            (object? )(await context.Credentials.Where(item => item.UserId == 1).Select(
                item => item.FailedAttempts).SingleAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesExpiredResult")]
    [DataRow("MatchesResentResult")]
    [DataRow("MatchesPreviousReplyResult")]
    [DataRow("MatchesCurrentResult")]
    [DataRow("MatchesSumAsyncCodeCodeAttemptCount")]
    public async Task VerifyLoginCode_ExpiredAndResentCodes_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string previous = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        LoginResponse expired = await VerifyAsync(host, pending.ChallengeToken, previous);
        LoginResponse resent = await ResendAsync(host, pending.ChallengeToken);
        LoginResponse previousReply = await VerifyAsync(host, pending.ChallengeToken, previous);
        LoginResponse current = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        observations["MatchesExpiredResult"] = (
            (object? )(LoginResult.CodeExpired),
            (object? )(expired.Result));
        observations["MatchesResentResult"] = (
            (object? )(LoginResult.ChallengeRequired),
            (object? )(resent.Result));
        observations["MatchesPreviousReplyResult"] = (
            (object? )(LoginResult.InvalidCode),
            (object? )(previousReply.Result));
        observations["MatchesCurrentResult"] = (
            (object? )(LoginResult.Success),
            (object? )(current.Result));
        await using AtariGoDbContext context = host.Database.CreateContext();
        observations["MatchesSumAsyncCodeCodeAttemptCount"] = (
            (object? )(1),
            (object? )(await context.AuthenticationCodes.Where(code => code.UserId == 1).SumAsync(
                code => code.AttemptCount)));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesFirstResult")]
    [DataRow("MatchesSecondResult")]
    [DataRow("MatchesSecondChallengeToken")]
    [DataRow("MatchesItemItemFailedAttemptsSingleAsync")]
    [DataRow("MatchesCodeCodeUsedAtNull")]
    public async Task ResendLoginCode_DeliveryFailsTwice_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.FailDelivery = true;
        LoginResponse first = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse second = await ResendAsync(host, first.ChallengeToken);
        observations["MatchesFirstResult"] = (
            (object? )(LoginResult.DeliveryFailed),
            (object? )(first.Result));
        _ = string.IsNullOrWhiteSpace(first.ChallengeToken);
        observations["MatchesSecondResult"] = (
            (object? )(LoginResult.DeliveryFailed),
            (object? )(second.Result));
        observations["MatchesSecondChallengeToken"] = (
            (object? )(string.Empty),
            (object? )(second.ChallengeToken));
        await using AtariGoDbContext context = host.Database.CreateContext();
        observations["MatchesItemItemFailedAttemptsSingleAsync"] = (
            (object? )(0),
            (object? )(await context.Credentials.Where(item => item.UserId == 1).Select(
                item => item.FailedAttempts).SingleAsync()));
        observations["MatchesCodeCodeUsedAtNull"] = (
            (object? )(0),
            (object? )(await context.AuthenticationCodes.CountAsync(code => code.UsedAt == null)));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        ResendLoginCode_DeliveryFailsTwice_RejectsIsNullOrWhiteSpaceFirstChallengeTokenAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.FailDelivery = true;
        LoginResponse first = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse second = await ResendAsync(host, first.ChallengeToken);
        Assert.IsFalse(string.IsNullOrWhiteSpace(first.ChallengeToken));
        await using AtariGoDbContext context = host.Database.CreateContext();
        _ = await context.Credentials.Where(item => item.UserId == 1).Select(
            item => item.FailedAttempts).SingleAsync();
        _ = await context.AuthenticationCodes.CountAsync(code => code.UsedAt == null);
    }


    [TestMethod]
    public async Task VerifyLoginCode_SessionWriteFails_ThrowsAsyncHostEmailCodesLastAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailLoginSession ON dbo.Sessions AFTER INSERT AS
            THROW 51000, 'Simulated login session failure.', 1;
            """);
        await Assert.ThrowsAsync<Grpc.Core.RpcException>(
            () => VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));
        AuthenticationCode saved = await context.AuthenticationCodes.AsNoTracking().SingleAsync();
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailLoginSession;");
        LoginResponse retry = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        _ = await context.Credentials.Where(item => item.UserId == 1).Select(
            item => item.FailedAttempts).SingleAsync();
    }


    [TestMethod]
    public async Task VerifyLoginCode_SessionWriteFails_OmitsSavedUsedAtAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailLoginSession ON dbo.Sessions AFTER INSERT AS
            THROW 51000, 'Simulated login session failure.', 1;
            """);
        await ExceptionRecorder.RecordAsync<Grpc.Core.RpcException>(
            () => VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));
        AuthenticationCode saved = await context.AuthenticationCodes.AsNoTracking().SingleAsync();
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailLoginSession;");
        LoginResponse retry = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        Assert.IsNull(saved.UsedAt);
        _ = await context.Credentials.Where(item => item.UserId == 1).Select(
            item => item.FailedAttempts).SingleAsync();
    }


    [TestMethod]
    [DataRow("MatchesRetryResult")]
    [DataRow("MatchesItemItemFailedAttemptsSingleAsync")]
    public async Task VerifyLoginCode_SessionWriteFails_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailLoginSession ON dbo.Sessions AFTER INSERT AS
            THROW 51000, 'Simulated login session failure.', 1;
            """);
        await ExceptionRecorder.RecordAsync<Grpc.Core.RpcException>(
            () => VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));
        AuthenticationCode saved = await context.AuthenticationCodes.AsNoTracking().SingleAsync();
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailLoginSession;");
        LoginResponse retry = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        observations["MatchesRetryResult"] = (
            (object? )(LoginResult.Success),
            (object? )(retry.Result));
        observations["MatchesItemItemFailedAttemptsSingleAsync"] = (
            (object? )(0),
            (object? )(await context.Credentials.Where(item => item.UserId == 1).Select(
                item => item.FailedAttempts).SingleAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesResultResult")]
    [DataRow("MatchesResultRestrictionReason")]
    [DataRow("MatchesHostEmailCodesCount")]
    public async Task Login_ActiveSuspension_MatchesExpectedValuesAsync(string observationName)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        var game = new Game
        {
            GameConfiguration = new GameConfiguration
            {
                CaptureGoal = 1,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            },
            GameType = "Public",
            State = "Waiting"
        };
        var report = new Report
        {
            ReporterId = 2,
            ReportedUserId = 1,
            Game = game,
            Category = "Inactivity",
            CreatedAt = now
        };
        context.Sanctions.Add(
            new Sanction {
                UserId = 1,
                TriggeringReport = report,
                SanctionType = "TemporarySuspension",
                Threshold = 3,
                StartedAt = now,
                EndsAt = now.AddDays(1) });
        await context.SaveChangesAsync();
        LoginResponse result = await LoginAsync(host);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultResult" => (
                (object? )(LoginResult.AccountRestricted),
                (object? )(result.Result)),
            "MatchesResultRestrictionReason" => (
                (object? )("Inactivity"),
                (object? )(result.RestrictionReason)),
            "MatchesHostEmailCodesCount" => ((object? )(0), (object? )(host.Email.Codes.Count)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task Login_ActiveSuspension_IsGreaterThanAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        var game = new Game
        {
            GameConfiguration = new GameConfiguration
            {
                CaptureGoal = 1,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            },
            GameType = "Public",
            State = "Waiting"
        };
        var report = new Report
        {
            ReporterId = 2,
            ReportedUserId = 1,
            Game = game,
            Category = "Inactivity",
            CreatedAt = now
        };
        context.Sanctions.Add(
            new Sanction {
                UserId = 1,
                TriggeringReport = report,
                SanctionType = "TemporarySuspension",
                Threshold = 3,
                StartedAt = now,
                EndsAt = now.AddDays(1) });
        await context.SaveChangesAsync();
        LoginResponse result = await LoginAsync(host);
        Assert.IsGreaterThan(0, result.RetryAtUnixSeconds);
    }


    [TestMethod]
    [DataRow("MatchesResultResult")]
    [DataRow("MatchesResultSessionToken")]
    public async Task VerifyLoginCode_AccountInactiveAfterIssuance_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Users.Where(user => user.UserId == 1).ExecuteUpdateAsync(
            setters => setters.SetProperty(user => user.State, "Inactive"));
        LoginResponse result = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultResult" => (
                (object? )(LoginResult.AccountRestricted),
                (object? )(result.Result)),
            "MatchesResultSessionToken" => (
                (object? )(string.Empty),
                (object? )(result.SessionToken)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesChanged")]
    [DataRow("MatchesResultResult")]
    public async Task VerifyLoginCode_PasswordChanged_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        using IServiceScope scope = host.Services.CreateScope();
        AtariGoDbContext context = scope.ServiceProvider.GetRequiredService<AtariGoDbContext>();
        var credentials = new CredentialsService(
            context,
            new Microsoft.AspNetCore.Identity.PasswordHasher<User>(),
            host.Clock,
            host.Services.GetRequiredService<RecoverySessionRevoker>());
        ChangePasswordResult changed = await credentials.ChangePasswordAsync(
            new AtariGo.Server.Application.Sessions.SessionIdentity(1, "Owner"),
            new ChangePasswordCommand {
                CurrentPassword = RecoveryTestHost.OriginalPassword,
                NewPassword = RecoveryTestHost.NewPassword,
                Confirmation = RecoveryTestHost.NewPassword },
            CancellationToken.None);
        LoginResponse result = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesChanged" => ((object? )(ChangePasswordResult.Changed), (object? )(changed)),
            "MatchesResultResult" => (
                (object? )(LoginResult.InvalidChallenge),
                (object? )(result.Result)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesRecoveredStatus")]
    [DataRow("MatchesResultResult")]
    public async Task VerifyLoginCode_PasswordRecovered_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string loginCode = host.Email.Codes.Last();
        await host.RequestAsync();
        PasswordRecoveryResponse recovered = await host.ResetAsync(host.CreateReset());
        LoginResponse result = await VerifyAsync(host, pending.ChallengeToken, loginCode);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesRecoveredStatus" => (
                (object? )(RecoveryStatus.Reset),
                (object? )(recovered.Status)),
            "MatchesResultResult" => (
                (object? )(LoginResult.InvalidChallenge),
                (object? )(result.Result)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesResultResult")]
    [DataRow("MatchesItemItemFailedAttemptsSingleAsync")]
    public async Task CancelLogin_ValidAttempt_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        var client = new Contracts.Authentication.AuthenticationClient(host.Channel);
        await client.CancelLoginAsync(
            new CancelLoginRequest { ChallengeToken = pending.ChallengeToken });
        LoginResponse result = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        observations["MatchesResultResult"] = (
            (object? )(LoginResult.InvalidChallenge),
            (object? )(result.Result));
        await using AtariGoDbContext context = host.Database.CreateContext();
        observations["MatchesItemItemFailedAttemptsSingleAsync"] = (
            (object? )(0),
            (object? )(await context.Credentials.Where(item => item.UserId == 1).Select(
                item => item.FailedAttempts).SingleAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesEarlyResult")]
    [DataRow("MatchesFreshLoginResult")]
    [DataRow("MatchesLateResult")]
    [DataRow("MatchesHostEmailCodesCount")]
    public async Task ResendLoginCode_TooSoonOrAfterIssuanceWindow_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        LoginResponse early = await ResendAsync(host, pending.ChallengeToken);
        LoginResponse freshLogin = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromMinutes(30));
        LoginResponse late = await ResendAsync(host, pending.ChallengeToken);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesEarlyResult" => ((object? )(LoginResult.RateLimited), (object? )(early.Result)),
            "MatchesFreshLoginResult" => (
                (object? )(LoginResult.RateLimited),
                (object? )(freshLogin.Result)),
            "MatchesLateResult" => (
                (object? )(LoginResult.InvalidChallenge),
                (object? )(late.Result)),
            "MatchesHostEmailCodesCount" => ((object? )(1), (object? )(host.Email.Codes.Count)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static Metadata CreateForgedAddressHeaders(string address)
    {
        return new Metadata
        {
            {
                "x-forwarded-for",
                address
            },
            {
                "x-real-ip",
                address
            },
            {
                "forwarded",
                "for=" + address
            }
        };
    }


    private static Task<LoginResponse> LoginAsync(
        RecoveryTestHost host,
        string identifier = "Owner",
        string password = RecoveryTestHost.OriginalPassword)
    {
        var client = new Contracts.Authentication.AuthenticationClient(host.Channel);
        return client.LoginAsync(
            new LoginRequest {
                Identifier = identifier,
                Password = password,
                CultureName = "es-MX" },
            deadline: DateTime.UtcNow.AddSeconds(30)).ResponseAsync;
    }


    private static Task<LoginResponse> VerifyAsync(RecoveryTestHost host, string token, string code)
    {
        var client = new Contracts.Authentication.AuthenticationClient(host.Channel);
        return client.VerifyLoginCodeAsync(
            new VerifyLoginCodeRequest { ChallengeToken = token, Code = code },
            deadline: DateTime.UtcNow.AddSeconds(30)).ResponseAsync;
    }


    private static Task<LoginResponse> ResendAsync(RecoveryTestHost host, string token)
    {
        var client = new Contracts.Authentication.AuthenticationClient(host.Channel);
        return client.ResendLoginCodeAsync(
            new ResendLoginCodeRequest { ChallengeToken = token, CultureName = "es-MX" },
            deadline: DateTime.UtcNow.AddSeconds(30)).ResponseAsync;
    }
}