using AtariGo.Contracts;
using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Features.Authentication.Transport;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed partial class AuthenticationGrpcServiceTests
{
    [TestMethod]
    public async Task VerifyLoginCode_ValidCode_CompletesLoginAsync()
    {
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync();
        LoginResponse pending = await context.LoginAsync();

        LoginResponse response = await context.VerifyAsync(pending.ChallengeToken,
            context.Email.Codes.Single());

        Assert.AreEqual(LoginResult.Success, response.Result);
    }

    [TestMethod]
    public async Task VerifyLoginCode_InvalidCode_RejectsLoginAsync()
    {
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync();
        LoginResponse pending = await context.LoginAsync();

        LoginResponse response = await context.VerifyAsync(pending.ChallengeToken, "invalid");

        Assert.AreEqual(LoginResult.InvalidCode, response.Result);
    }

    [TestMethod]
    public async Task VerifyLoginCode_ExpiredCode_ReportsExpirationAsync()
    {
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync();
        LoginResponse pending = await context.LoginAsync();
        context.Clock.Advance(LoginVerificationOptions.CodeLifetime);

        LoginResponse response = await context.VerifyAsync(pending.ChallengeToken,
            context.Email.Codes.Single());

        Assert.AreEqual(LoginResult.CodeExpired, response.Result);
    }

    [TestMethod]
    public async Task CancelLogin_PendingChallenge_PreventsConfirmationAsync()
    {
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync();
        LoginResponse pending = await context.LoginAsync();

        await context.CallAsync<AuthenticationGrpcService, CancelLoginResponse>((service, call) =>
            service.CancelLogin(new CancelLoginRequest
            {
                ChallengeToken = pending.ChallengeToken
            }, call));
        LoginResponse response = await context.VerifyAsync(pending.ChallengeToken,
            context.Email.Codes.Single());

        Assert.AreEqual(LoginResult.InvalidChallenge, response.Result);
    }

    [TestMethod]
    public async Task ResendLoginCode_AfterDelay_AllowsReplacementCodeAsync()
    {
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync();
        LoginResponse pending = await context.LoginAsync();
        context.Clock.Advance(TimeSpan.FromSeconds(LoginVerificationOptions.MinimumResendSeconds));

        await context.CallAsync<AuthenticationGrpcService, LoginResponse>((service, call) =>
            service.ResendLoginCode(new ResendLoginCodeRequest
            {
                ChallengeToken = pending.ChallengeToken
            }, call));
        LoginResponse response = await context.VerifyAsync(pending.ChallengeToken,
            context.Email.Codes.Last());

        Assert.AreEqual(LoginResult.Success, response.Result);
    }

    [TestMethod]
    public async Task VerifyLoginCode_AttemptsExhausted_LocksAccountAsync()
    {
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync();
        LoginResponse pending = await context.LoginAsync();
        for (int attempt = 0; attempt < LoginVerificationOptions.MaximumFailedAttempts; attempt++)
        {
            await context.VerifyAsync(pending.ChallengeToken, "invalid");
        }

        LoginResponse response = await context.LoginAsync();

        Assert.AreEqual(LoginResult.TemporarilyLocked, response.Result);
    }
}
