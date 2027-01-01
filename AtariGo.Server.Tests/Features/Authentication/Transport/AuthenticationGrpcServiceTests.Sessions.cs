using AtariGo.Contracts;
using AtariGo.Server.Features.Sessions.Application;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

public sealed partial class AuthenticationGrpcServiceTests
{
    [TestMethod]
    public async Task VerifyLoginCode_CompletedLogin_RevokesPreviousSessionAsync()
    {
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync();
        LoginResponse pending = await context.LoginAsync();

        await context.VerifyAsync(pending.ChallengeToken, context.Email.Codes.Single());
        SessionIdentity? previous = await context.CallAsync<ISessionService, SessionIdentity?>(
            (service, call) => service.ValidateSessionAsync("Owner", call.CancellationToken));

        Assert.IsNull(previous);
    }

    [TestMethod]
    public async Task VerifyLoginCode_ConcurrentConfirmation_OnlyOneSucceedsAsync()
    {
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync();
        LoginResponse pending = await context.LoginAsync();
        string code = context.Email.Codes.Single();

        LoginResponse[] responses = await Task.WhenAll(
            context.VerifyAsync(pending.ChallengeToken, code),
            context.VerifyAsync(pending.ChallengeToken, code));

        Assert.HasCount(1, responses.Where(response => response.Result == LoginResult.Success));
    }
}
