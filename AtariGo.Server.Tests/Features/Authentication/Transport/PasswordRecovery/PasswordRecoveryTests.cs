using Microsoft.EntityFrameworkCore;

using AtariGo.Contracts;
using AtariGo.Server.Data;

namespace AtariGo.Server.Tests.Features.Authentication.Transport.PasswordRecovery;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed class PasswordRecoveryTests
{
    [TestMethod]
    public async Task ResetPassword_ValidCode_ChangesPasswordAsync()
    {
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync();
        await context.RequestRecoveryAsync();

        await context.ResetAsync(context.Email.Codes.Single());
        LoginResponse response = await context.LoginAsync(
            AuthenticationTransportTestContext.NewPassword);

        Assert.AreEqual(LoginResult.ChallengeRequired, response.Result);
    }

    [TestMethod]
    public async Task ResetPassword_ConsumedCode_RejectsReuseAsync()
    {
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync();
        await context.RequestRecoveryAsync();
        string code = context.Email.Codes.Single();
        await context.ResetAsync(code);

        PasswordRecoveryResponse response = await context.ResetAsync(code);

        Assert.AreEqual(RecoveryStatus.InvalidCode, response.Status);
    }

    [TestMethod]
    public async Task ResetPassword_ValidCode_RevokesPreviousSessionsAsync()
    {
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync();
        await context.RequestRecoveryAsync();

        await context.ResetAsync(context.Email.Codes.Single());
        await using AtariGoDbContext database = context.Database.CreateContext();
        string state = await database.Sessions.Where(session => session.User.UserName == "Owner")
            .Select(session => session.State).SingleAsync();

        Assert.AreEqual(DatabaseValues.SessionStates.Revoked, state);
    }
}
