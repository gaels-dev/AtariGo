using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Features.Authentication.Application.Credentials;
using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;
using AtariGo.Server.Tests.Features.Authentication.Transport.PasswordRecovery;

using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed partial class AuthenticationGrpcServiceTests
{
    [TestMethod]
    public async Task Requests_ForgedIpHeaders_DoNotBypassConnectionAddressLimitsAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Services.GetRequiredService<IOptions<LoginVerificationOptions>>().Value
            .IpRequestsPerHour = 1;
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>().Value
            .IpRequestsPerHour = 1;
        var client = new AtariGo.Contracts.Authentication.AuthenticationClient(host.Channel);
        Metadata firstHeaders = CreateForgedAddressHeaders("203.0.113.1");
        Metadata secondHeaders = CreateForgedAddressHeaders("203.0.113.2");
        var login = new LoginRequest { Identifier = "Missing", Password = "Password9" };
        LoginResponse firstLogin = await client.LoginAsync(login, firstHeaders);
        LoginResponse secondLogin = await client.LoginAsync(login, secondHeaders);
        var recovery = new PasswordRecoveryRequest { Identifier = "Missing" };
        PasswordRecoveryResponse firstRecovery = await host.Client.RequestPasswordRecoveryAsync(
            recovery, firstHeaders);
        PasswordRecoveryResponse secondRecovery = await host.Client.RequestPasswordRecoveryAsync(
            recovery, secondHeaders);
        Assert.AreEqual(LoginResult.InvalidCredentials, firstLogin.Result);
        Assert.AreEqual(LoginResult.RateLimited, secondLogin.Result);
        Assert.AreEqual(RecoveryStatus.Accepted, firstRecovery.Status);
        Assert.AreEqual(RecoveryStatus.RateLimited, secondRecovery.Status);
    }

    [TestMethod]
    public async Task Login_ExistingSchema_CompletesWithoutAddingTablesOrColumnsAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        LoginResponse pending = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken,
            host.Email.Codes.Last());
        Assert.AreEqual(LoginResult.Success, confirmed.Result);
        Assert.AreEqual(17, await context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sys.tables").SingleAsync());
        Assert.AreEqual(5, await context.Database.SqlQueryRaw<int>("""
            SELECT COUNT(*) AS Value FROM sys.columns
            WHERE object_id = OBJECT_ID('dbo.Credentials')
            """).SingleAsync());
        Assert.AreEqual(8, await context.Database.SqlQueryRaw<int>("""
            SELECT COUNT(*) AS Value FROM sys.columns
            WHERE object_id = OBJECT_ID('dbo.AuthenticationCodes')
            """).SingleAsync());
    }

    [TestMethod]
    public async Task VerifyLoginCode_ServerRestart_RequiresNewCredentialsAndNewCodeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse previous = await LoginAsync(host);
        string previousCode = host.Email.Codes.Last();
        await host.RestartAsync();
        LoginResponse stale = await VerifyAsync(host, previous.ChallengeToken, previousCode);
        LoginResponse resend = await ResendAsync(host, previous.ChallengeToken);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse current = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(host, current.ChallengeToken,
            host.Email.Codes.Last());
        Assert.AreEqual(LoginResult.InvalidChallenge, stale.Result);
        Assert.AreEqual(LoginResult.InvalidChallenge, resend.Result);
        Assert.AreEqual(LoginResult.Success, confirmed.Result);
    }

    [TestMethod]
    public async Task VerifyLoginCode_CodeFromAnotherAttempt_DoesNotAuthorizeAccessAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse first = await LoginAsync(host);
        string firstCode = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse second = await LoginAsync(host);
        string secondCode = host.Email.Codes.Last();
        LoginResponse crossed = await VerifyAsync(host, second.ChallengeToken, firstCode);
        LoginResponse confirmed = await VerifyAsync(host, second.ChallengeToken, secondCode);
        Assert.AreEqual(LoginResult.InvalidCode, crossed.Result);
        Assert.AreEqual(LoginResult.Success, confirmed.Result);
        Assert.AreEqual(string.Empty, crossed.SessionToken);
        Assert.AreNotEqual(first.ChallengeToken, second.ChallengeToken);
    }

    [TestMethod]
    public async Task ResendLoginCode_PreviousDeliveryFailsLate_DoesNotInvalidateNewerCodeAsync()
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
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken,
            host.Email.Codes.Last());
        Assert.AreEqual(LoginResult.ChallengeRequired, current.Result);
        Assert.AreEqual(LoginResult.InvalidChallenge, late.Result);
        Assert.AreEqual(LoginResult.Success, confirmed.Result);
    }

    [TestMethod]
    public async Task ResendLoginCode_CancelledDuringDelivery_CannotRestoreCancelledAttemptAsync()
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
            await client.CancelLoginAsync(new CancelLoginRequest
            {
                ChallengeToken = pending.ChallengeToken
            });
        }
        finally
        {
            release.TrySetResult();
        }
        LoginResponse late = await resend;
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken,
            host.Email.Codes.Last());
        Assert.AreEqual(LoginResult.InvalidChallenge, late.Result);
        Assert.AreEqual(LoginResult.InvalidChallenge, confirmed.Result);
    }

    [TestMethod]
    public async Task ResendLoginCode_CodeWriteFails_ThrowsRpcExceptionAsync()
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
    }

    [TestMethod]
    public async Task ResendLoginCode_CodeWriteFails_ReturnsSuccessConfirmedResultAsync()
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
        await TestExceptionCapture.CaptureAsync<Grpc.Core.RpcException>(
            () => ResendAsync(host, pending.ChallengeToken));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailLoginCode;");
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);

        Assert.AreEqual(LoginResult.Success, confirmed.Result);
    }

    [TestMethod]
    public async Task
    ResendLoginCode_CodeWriteFails_PreservesPreviousCodeCountAsync()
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
        await TestExceptionCapture.CaptureAsync<Grpc.Core.RpcException>(
            () => ResendAsync(host, pending.ChallengeToken));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailLoginCode;");
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);

        Assert.AreEqual(1, await context.AuthenticationCodes.CountAsync());
    }

    [TestMethod]
    public async Task ResendLoginCode_CodeWriteFails_KeepsExpectedHostEmailCodesCountAsync()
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
        await TestExceptionCapture.CaptureAsync<Grpc.Core.RpcException>(
            () => ResendAsync(host, pending.ChallengeToken));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailLoginCode;");
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);

        Assert.HasCount(1, host.Email.Codes);
    }

    [TestMethod]
    public async Task ResendLoginCode_PasswordRecoveredAfterMailFailure_RejectsOldAttemptAsync()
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
        Assert.AreEqual(LoginResult.DeliveryFailed, pending.Result);
        Assert.AreEqual(LoginResult.InvalidChallenge, denied.Result);
        Assert.AreEqual(RecoveryStatus.Reset, recovered.Status);
        Assert.AreEqual(LoginResult.InvalidChallenge, resent.Result);
    }

    [TestMethod]
    public async Task
        VerifyLoginCode_LastEmissionNearIssuanceDeadline_RetainsTenMinuteLifetimeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromMinutes(29));
        LoginResponse resent = await ResendAsync(host, pending.ChallengeToken);
        host.Clock.Advance(TimeSpan.FromMinutes(9));
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken,
            host.Email.Codes.Last());
        Assert.AreEqual(LoginResult.ChallengeRequired, resent.Result);
        Assert.AreEqual(LoginResult.Success, confirmed.Result);
    }

    [TestMethod]
    public async Task Login_PendingStoreAtCapacity_ReturnsUnavailableFullResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Services
            .GetRequiredService<Microsoft.Extensions.Options.IOptions<LoginVerificationOptions>>()
            .Value.MaximumPendingLogins = 1;
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse full = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse next = await LoginAsync(host);

        Assert.AreEqual(LoginResult.Unavailable, full.Result);
    }

    [TestMethod]
    public async Task Login_PendingStoreAtCapacity_ReturnsSuccessConfirmedResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Services
            .GetRequiredService<Microsoft.Extensions.Options.IOptions<LoginVerificationOptions>>()
            .Value.MaximumPendingLogins = 1;
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse full = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse next = await LoginAsync(host);

        Assert.AreEqual(LoginResult.Success, confirmed.Result);
    }

    [TestMethod]
    public async Task Login_PendingStoreAtCapacity_ReturnsChallengeRequiredNextResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Services
            .GetRequiredService<Microsoft.Extensions.Options.IOptions<LoginVerificationOptions>>()
            .Value.MaximumPendingLogins = 1;
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse full = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse next = await LoginAsync(host);

        Assert.AreEqual(LoginResult.ChallengeRequired, next.Result);
    }

    [TestMethod]
    public async Task Login_PendingStoreAtCapacity_KeepsExpectedHostEmailCodesCountAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Services
            .GetRequiredService<Microsoft.Extensions.Options.IOptions<LoginVerificationOptions>>()
            .Value.MaximumPendingLogins = 1;
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse full = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse next = await LoginAsync(host);

        Assert.HasCount(2, host.Email.Codes);
    }

    [TestMethod]
    public async Task Login_CustomResendDelay_PreservesExpectedPendingRetryAtUnixSecondsAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Services
            .GetRequiredService<Microsoft.Extensions.Options.IOptions<LoginVerificationOptions>>()
            .Value.ResendSeconds = 120;
        LoginResponse pending = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse early = await ResendAsync(host, pending.ChallengeToken);

        Assert.AreEqual(
            host.Clock.GetUtcNow().AddSeconds(60).ToUnixTimeSeconds(),
            pending.RetryAtUnixSeconds);
    }

    [TestMethod]
    public async Task Login_CustomResendDelay_ReturnsRateLimitedEarlyResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Services
            .GetRequiredService<Microsoft.Extensions.Options.IOptions<LoginVerificationOptions>>()
            .Value.ResendSeconds = 120;
        LoginResponse pending = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse early = await ResendAsync(host, pending.ChallengeToken);
        host.Clock.GetUtcNow().AddSeconds(60).ToUnixTimeSeconds();

        Assert.AreEqual(LoginResult.RateLimited, early.Result);
    }

    [TestMethod]
    public async Task Login_CustomResendDelay_PreservesExpectedEarlyRetryAtUnixSecondsAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Services
            .GetRequiredService<Microsoft.Extensions.Options.IOptions<LoginVerificationOptions>>()
            .Value.ResendSeconds = 120;
        LoginResponse pending = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse early = await ResendAsync(host, pending.ChallengeToken);
        host.Clock.GetUtcNow().AddSeconds(60).ToUnixTimeSeconds();

        Assert.AreEqual(pending.RetryAtUnixSeconds, early.RetryAtUnixSeconds);
    }

    [TestMethod]
    public async Task Login_CustomResendDelay_KeepsExpectedHostEmailCodesCountAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Services
            .GetRequiredService<Microsoft.Extensions.Options.IOptions<LoginVerificationOptions>>()
            .Value.ResendSeconds = 120;
        LoginResponse pending = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse early = await ResendAsync(host, pending.ChallengeToken);
        host.Clock.GetUtcNow().AddSeconds(60).ToUnixTimeSeconds();

        Assert.HasCount(1, host.Email.Codes);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Login_MissingEmailConfiguration_DeniesAccessWithoutPenalizingPlayerAsync(
        bool missingSmtp)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        if (missingSmtp)
        {
            host.Email.IsConfigured = false;
        }
        else
        {
            host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>()
                .Value.HmacKey = string.Empty;
        }
        LoginResponse result = await LoginAsync(host);
        Assert.AreEqual(LoginResult.Unavailable, result.Result);
        Assert.AreEqual(string.Empty, result.SessionToken);
        await using AtariGoDbContext context = host.Database.CreateContext();
        Assert.AreEqual(0, await context.AuthenticationCodes.CountAsync());
        Assert.AreEqual(0, await context.Credentials.Where(item => item.UserId == 1)
            .Select(item => item.FailedAttempts).SingleAsync());
    }

    [TestMethod]
    public async Task ResendLoginCode_ConcurrentConfirmation_ProducesOnlyOneAuthorizedSessionAsync()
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
            LoginResponse final = await VerifyAsync(host, pending.ChallengeToken,
                host.Email.Codes.Last());
            Assert.AreEqual(LoginResult.Success, final.Result);
        }
        Assert.AreEqual(before + 1, await context.Sessions.CountAsync());
        Assert.IsTrue((await resend).Result is LoginResult.ChallengeRequired
            or LoginResult.InvalidChallenge);
    }

    [TestMethod]
    public async Task Login_CorrectPassword_ReturnsChallengeRequiredPendingResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        int sessionsBefore = await context.Sessions.CountAsync();
        LoginResponse[] replies = await Task.WhenAll(
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()),
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));

        Assert.AreEqual(LoginResult.ChallengeRequired, pending.Result);
    }

    [TestMethod]
    public async Task Login_CorrectPassword_LeavesPendingSessionTokenEmptyAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        int sessionsBefore = await context.Sessions.CountAsync();
        LoginResponse[] replies = await Task.WhenAll(
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()),
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));

        Assert.AreEqual(string.Empty, pending.SessionToken);
    }

    [TestMethod]
    public async Task Login_CorrectPassword_ReturnsOExampleTestPendingMaskedEmailAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        int sessionsBefore = await context.Sessions.CountAsync();
        LoginResponse[] replies = await Task.WhenAll(
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()),
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));

        Assert.AreEqual("O***@example.test", pending.MaskedEmail);
    }

    [TestMethod]
    public async Task Login_CorrectPassword_IncludesSingleRepliesAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        int sessionsBefore = await context.Sessions.CountAsync();
        LoginResponse[] replies = await Task.WhenAll(
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()),
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));

        Assert.ContainsSingle(reply => reply.Result == LoginResult.Success, replies);
    }

    [TestMethod]
    public async Task Login_CorrectPassword_IncludesSingleRepliesAfterRetryAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        int sessionsBefore = await context.Sessions.CountAsync();
        LoginResponse[] replies = await Task.WhenAll(
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()),
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));

        Assert.ContainsSingle(reply => reply.Result == LoginResult.InvalidChallenge, replies);
    }

    [TestMethod]
    public async Task Login_CorrectPassword_PreservesExpectedContextSessionsCountAsyncAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        int sessionsBefore = await context.Sessions.CountAsync();
        LoginResponse[] replies = await Task.WhenAll(
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()),
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));

        Assert.AreEqual(sessionsBefore + 1, await context.Sessions.CountAsync());
    }

    [TestMethod]
    public async Task Login_CorrectPassword_ProvidesSavedUsedAtAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        int sessionsBefore = await context.Sessions.CountAsync();
        LoginResponse[] replies = await Task.WhenAll(
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()),
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));
        AuthenticationCode saved = await context.AuthenticationCodes.AsNoTracking().SingleAsync();

        Assert.IsNotNull(saved.UsedAt);
    }

    [TestMethod]
    public async Task Login_CorrectPassword_ChangesSavedCodeHashAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        int sessionsBefore = await context.Sessions.CountAsync();
        LoginResponse[] replies = await Task.WhenAll(
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()),
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));
        AuthenticationCode saved = await context.AuthenticationCodes.AsNoTracking().SingleAsync();

        Assert.AreNotEqual(host.Email.Codes.Last(), saved.CodeHash);
    }

    [TestMethod]
    public async Task Login_CorrectPassword_LeavesHostEmailLastMessageBodyEmptyAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        int sessionsBefore = await context.Sessions.CountAsync();
        LoginResponse[] replies = await Task.WhenAll(
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()),
            VerifyAsync(host, pending.ChallengeToken, host.Email.Codes.Last()));
        AuthenticationCode saved = await context.AuthenticationCodes.AsNoTracking().SingleAsync();
        host.Email.Codes.Last();

        Assert.AreEqual(string.Empty, host.Email.LastMessage?.Body);
    }

    [TestMethod]
    public async Task
    Login_UnknownAccountAndWrongPassword_ReturnsInvalidCredentialsUnknownResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse unknown = await LoginAsync(host, "Missing", "Wrong8");
        LoginResponse wrong = await LoginAsync(host, "Owner", "Wrong8");

        Assert.AreEqual(LoginResult.InvalidCredentials, unknown.Result);
    }

    [TestMethod]
    public async Task Login_UnknownAccountAndWrongPassword_PreservesExpectedWrongToStringAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse unknown = await LoginAsync(host, "Missing", "Wrong8");
        LoginResponse wrong = await LoginAsync(host, "Owner", "Wrong8");

        Assert.AreEqual(unknown.ToString(), wrong.ToString());
    }

    [TestMethod]
    public async Task Login_UnknownAccountAndWrongPassword_LeavesHostEmailCodesEmptyAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse unknown = await LoginAsync(host, "Missing", "Wrong8");
        LoginResponse wrong = await LoginAsync(host, "Owner", "Wrong8");
        unknown.ToString();
        wrong.ToString();

        Assert.IsEmpty(host.Email.Codes);
    }

    [TestMethod]
    public async Task
    Login_UnknownAccountAndWrongPassword_PreservesExpectedContextCredentialsAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse unknown = await LoginAsync(host, "Missing", "Wrong8");
        LoginResponse wrong = await LoginAsync(host, "Owner", "Wrong8");
        unknown.ToString();
        wrong.ToString();
        await using AtariGoDbContext context = host.Database.CreateContext();

        Assert.AreEqual(
            1,
            await context.Credentials.Where(item => item.UserId == 1).Select(
                item => item.FailedAttempts).SingleAsync());
    }

    [TestMethod]
    public async Task
        VerifyLoginCode_CombinedFailures_LocksForFiveMinutesAndResetsAfterExpiryAsync()
    {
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
        host.Clock.Advance(TimeSpan.FromMinutes(5));
        LoginResponse next = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(host, next.ChallengeToken,
            host.Email.Codes.Last());
        Assert.AreEqual(LoginResult.TemporarilyLocked, blocked.Result);
        Assert.AreEqual(LoginResult.TemporarilyLocked, denied.Result);
        Assert.AreEqual(host.Clock.GetUtcNow().ToUnixTimeSeconds(), blocked.RetryAtUnixSeconds);
        Assert.AreEqual(LoginResult.Success, confirmed.Result);
        await using AtariGoDbContext context = host.Database.CreateContext();
        Assert.AreEqual(0, await context.Credentials.Where(item => item.UserId == 1)
            .Select(item => item.FailedAttempts).SingleAsync());
    }

    [TestMethod]
    public async Task
        VerifyLoginCode_ExpiredAndResentCodes_PreserveAttemptsAndReplacePreviousCodeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string previous = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        LoginResponse expired = await VerifyAsync(host, pending.ChallengeToken, previous);
        LoginResponse resent = await ResendAsync(host, pending.ChallengeToken);
        LoginResponse previousReply = await VerifyAsync(host, pending.ChallengeToken, previous);
        LoginResponse current = await VerifyAsync(host, pending.ChallengeToken,
            host.Email.Codes.Last());
        Assert.AreEqual(LoginResult.CodeExpired, expired.Result);
        Assert.AreEqual(LoginResult.ChallengeRequired, resent.Result);
        Assert.AreEqual(LoginResult.InvalidCode, previousReply.Result);
        Assert.AreEqual(LoginResult.Success, current.Result);
        await using AtariGoDbContext context = host.Database.CreateContext();
        Assert.AreEqual(1, await context.AuthenticationCodes.Where(code => code.UserId == 1)
            .SumAsync(code => code.AttemptCount));
    }

    [TestMethod]
    public async Task ResendLoginCode_DeliveryFailsTwice_ClosesAttemptWithoutPenalizingPlayerAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.FailDelivery = true;
        LoginResponse first = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse second = await ResendAsync(host, first.ChallengeToken);
        Assert.AreEqual(LoginResult.DeliveryFailed, first.Result);
        Assert.IsFalse(string.IsNullOrWhiteSpace(first.ChallengeToken));
        Assert.AreEqual(LoginResult.DeliveryFailed, second.Result);
        Assert.AreEqual(string.Empty, second.ChallengeToken);
        await using AtariGoDbContext context = host.Database.CreateContext();
        Assert.AreEqual(0, await context.Credentials.Where(item => item.UserId == 1)
            .Select(item => item.FailedAttempts).SingleAsync());
        Assert.AreEqual(0, await context.AuthenticationCodes
            .CountAsync(code => code.UsedAt == null));
    }

    [TestMethod]
    public async Task
        VerifyLoginCode_SessionWriteFails_RollsBackConsumptionAndAllowsManualRetryAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailLoginSession ON dbo.Sessions AFTER INSERT AS
            THROW 51000, 'Simulated login session failure.', 1;
            """);
        await Assert.ThrowsAsync<Grpc.Core.RpcException>(() => VerifyAsync(host,
            pending.ChallengeToken, host.Email.Codes.Last()));
        AuthenticationCode saved = await context.AuthenticationCodes.AsNoTracking().SingleAsync();
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailLoginSession;");
        LoginResponse retry = await VerifyAsync(host, pending.ChallengeToken,
            host.Email.Codes.Last());
        Assert.IsNull(saved.UsedAt);
        Assert.AreEqual(LoginResult.Success, retry.Result);
        Assert.AreEqual(0, await context.Credentials.Where(item => item.UserId == 1)
            .Select(item => item.FailedAttempts).SingleAsync());
    }

    [TestMethod]
    public async Task Login_ActiveSuspension_ReturnsAccountRestrictedResultResultAsync()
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
                EndsAt = now.AddDays(
                1) });
        await context.SaveChangesAsync();
        LoginResponse result = await LoginAsync(host);

        Assert.AreEqual(LoginResult.AccountRestricted, result.Result);
    }

    [TestMethod]
    public async Task Login_ActiveSuspension_ReturnsInactivityResultRestrictionReasonAsync()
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
                EndsAt = now.AddDays(
                1) });
        await context.SaveChangesAsync();
        LoginResponse result = await LoginAsync(host);

        Assert.AreEqual("Inactivity", result.RestrictionReason);
    }

    [TestMethod]
    public async Task Login_ActiveSuspension_LeavesHostEmailCodesEmptyAsync()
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
                EndsAt = now.AddDays(
                1) });
        await context.SaveChangesAsync();
        LoginResponse result = await LoginAsync(host);

        Assert.IsEmpty(host.Email.Codes);
    }

    [TestMethod]
    public async Task Login_ActiveSuspension_IsGreaterThanResultRetryAtUnixSecondsAsync()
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
                EndsAt = now.AddDays(
                1) });
        await context.SaveChangesAsync();
        LoginResponse result = await LoginAsync(host);

        Assert.IsGreaterThan(0, result.RetryAtUnixSeconds);
    }

    [TestMethod]
    public async Task VerifyLoginCode_AccountInactiveAfterIssuance_DoesNotCreateSessionAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Users.Where(user => user.UserId == 1)
            .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.State, "Inactive"));
        LoginResponse result = await VerifyAsync(host, pending.ChallengeToken,
            host.Email.Codes.Last());
        Assert.AreEqual(LoginResult.AccountRestricted, result.Result);
        Assert.AreEqual(string.Empty, result.SessionToken);
    }

    [TestMethod]
    public async Task VerifyLoginCode_PasswordChanged_InvalidatesPendingLoginAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        using IServiceScope scope = host.Services.CreateScope();
        AtariGoDbContext context = scope.ServiceProvider.GetRequiredService<AtariGoDbContext>();
        var credentials = new CredentialsService(context,
            new Microsoft.AspNetCore.Identity.PasswordHasher<User>(), host.Clock,
            host.Services.GetRequiredService<RecoverySessionRevoker>());
        ChangePasswordResult changed = await credentials.ChangePasswordAsync(
            new AtariGo.Server.Features.Sessions.Application.SessionIdentity(1, "Owner"),
            new ChangePasswordCommand
            {
                CurrentPassword = RecoveryTestHost.OriginalPassword,
                NewPassword = RecoveryTestHost.NewPassword,
                Confirmation = RecoveryTestHost.NewPassword
            }, CancellationToken.None);
        LoginResponse result = await VerifyAsync(host, pending.ChallengeToken,
            host.Email.Codes.Last());
        Assert.AreEqual(ChangePasswordResult.Changed, changed);
        Assert.AreEqual(LoginResult.InvalidChallenge, result.Result);
    }

    [TestMethod]
    public async Task VerifyLoginCode_PasswordRecovered_InvalidatesPendingLoginAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string loginCode = host.Email.Codes.Last();
        await host.RequestAsync();
        PasswordRecoveryResponse recovered = await host.ResetAsync(host.CreateReset());
        LoginResponse result = await VerifyAsync(host, pending.ChallengeToken, loginCode);
        Assert.AreEqual(RecoveryStatus.Reset, recovered.Status);
        Assert.AreEqual(LoginResult.InvalidChallenge, result.Result);
    }

    [TestMethod]
    public async Task CancelLogin_ValidAttempt_InvalidatesCodeAndDoesNotCountFailureAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        var client = new Contracts.Authentication.AuthenticationClient(host.Channel);
        await client.CancelLoginAsync(new CancelLoginRequest
        {
            ChallengeToken = pending.ChallengeToken
        });
        LoginResponse result = await VerifyAsync(host, pending.ChallengeToken,
            host.Email.Codes.Last());
        Assert.AreEqual(LoginResult.InvalidChallenge, result.Result);
        await using AtariGoDbContext context = host.Database.CreateContext();
        Assert.AreEqual(0, await context.Credentials.Where(item => item.UserId == 1)
            .Select(item => item.FailedAttempts).SingleAsync());
    }

    [TestMethod]
    public async Task
    ResendLoginCode_TooSoonOrAfterIssuanceWindow_ReturnsRateLimitedEarlyResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        LoginResponse early = await ResendAsync(host, pending.ChallengeToken);
        LoginResponse freshLogin = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        LoginResponse resent = await ResendAsync(host, pending.ChallengeToken);
        host.Clock.Advance(TimeSpan.FromMinutes(30));
        LoginResponse late = await ResendAsync(host, pending.ChallengeToken);

        Assert.AreEqual(LoginResult.RateLimited, early.Result);
    }

    [TestMethod]
    public async Task
    ResendLoginCode_TooSoonOrAfterIssuanceWindow_ReturnsRateLimitedFreshLoginResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        LoginResponse early = await ResendAsync(host, pending.ChallengeToken);
        LoginResponse freshLogin = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        LoginResponse resent = await ResendAsync(host, pending.ChallengeToken);
        host.Clock.Advance(TimeSpan.FromMinutes(30));
        LoginResponse late = await ResendAsync(host, pending.ChallengeToken);

        Assert.AreEqual(LoginResult.RateLimited, freshLogin.Result);
    }

    [TestMethod]
    public async Task
    ResendLoginCode_TooSoonOrAfterIssuanceWindow_ReturnsChallengeRequiredResentResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        LoginResponse early = await ResendAsync(host, pending.ChallengeToken);
        LoginResponse freshLogin = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        LoginResponse resent = await ResendAsync(host, pending.ChallengeToken);
        host.Clock.Advance(TimeSpan.FromMinutes(30));
        LoginResponse late = await ResendAsync(host, pending.ChallengeToken);

        Assert.AreEqual(LoginResult.ChallengeRequired, resent.Result);
    }

    [TestMethod]
    public async Task
    ResendLoginCode_TooSoonOrAfterIssuanceWindow_ReturnsInvalidChallengeLateResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        LoginResponse early = await ResendAsync(host, pending.ChallengeToken);
        LoginResponse freshLogin = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        LoginResponse resent = await ResendAsync(host, pending.ChallengeToken);
        host.Clock.Advance(TimeSpan.FromMinutes(30));
        LoginResponse late = await ResendAsync(host, pending.ChallengeToken);

        Assert.AreEqual(LoginResult.InvalidChallenge, late.Result);
    }

    [TestMethod]
    public async Task
    ResendLoginCode_TooSoonOrAfterIssuanceWindow_KeepsExpectedHostEmailCodesCountAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        LoginResponse early = await ResendAsync(host, pending.ChallengeToken);
        LoginResponse freshLogin = await LoginAsync(host);
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        LoginResponse resent = await ResendAsync(host, pending.ChallengeToken);
        host.Clock.Advance(TimeSpan.FromMinutes(30));
        LoginResponse late = await ResendAsync(host, pending.ChallengeToken);

        Assert.HasCount(2, host.Email.Codes);
    }

    [TestMethod]
    public async Task ResendLoginCode_SixCodesWithinOneHour_AllowsFurtherDeliveryAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        for (int resendCount = 0; resendCount < 5; resendCount++)
        {
            host.Clock.Advance(TimeSpan.FromSeconds(60));
            await ResendAsync(host, pending.ChallengeToken);
        }

        Assert.HasCount(6, host.Email.Codes);
    }

    private static Metadata CreateForgedAddressHeaders(string address)
    {
        return new Metadata
        {
            { "x-forwarded-for", address }, { "x-real-ip", address },
            { "forwarded", "for=" + address }
        };
    }

    private static Task<LoginResponse> LoginAsync(RecoveryTestHost host,
        string identifier = "Owner", string password = RecoveryTestHost.OriginalPassword)
    {
        var client = new Contracts.Authentication.AuthenticationClient(host.Channel);
        return client.LoginAsync(new LoginRequest
        {
            Identifier = identifier,
            Password = password,
            CultureName = "es-MX"
        }, deadline: DateTime.UtcNow.AddSeconds(30)).ResponseAsync;
    }

    private static Task<LoginResponse> VerifyAsync(RecoveryTestHost host, string token, string code)
    {
        var client = new Contracts.Authentication.AuthenticationClient(host.Channel);
        return client.VerifyLoginCodeAsync(new VerifyLoginCodeRequest
        {
            ChallengeToken = token,
            Code = code
        }, deadline: DateTime.UtcNow.AddSeconds(30)).ResponseAsync;
    }

    private static Task<LoginResponse> ResendAsync(RecoveryTestHost host, string token)
    {
        var client = new Contracts.Authentication.AuthenticationClient(host.Channel);
        return client.ResendLoginCodeAsync(new ResendLoginCodeRequest
        {
            ChallengeToken = token,
            CultureName = "es-MX"
        }, deadline: DateTime.UtcNow.AddSeconds(30)).ResponseAsync;
    }
}
