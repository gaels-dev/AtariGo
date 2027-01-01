using Microsoft.EntityFrameworkCore;

using AtariGo.Contracts;
using AtariGo.Server.Data;
using AtariGo.Server.Features.Authentication.Transport;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed class RegistrationGrpcServiceIntegrationTests
{
    [TestMethod]
    public async Task ConfirmRegistration_ValidCode_PersistsAccountAsync()
    {
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync();
        context.Email.ExpectedRecipient = "player@example.test";
        RegisterAccountResponse pending = await context
            .CallAsync<RegistrationGrpcService, RegisterAccountResponse>((service, call) =>
                service.RegisterAccount(new RegisterAccountRequest
                {
                    UserName = "Player", Email = "player@example.test",
                    Password = "ValidPassword9", PasswordConfirmation = "ValidPassword9"
                }, call));

        await context.CallAsync<RegistrationGrpcService, RegisterAccountResponse>(
            (service, call) => service.ConfirmRegistration(new ConfirmRegistrationRequest
            {
                RegistrationToken = pending.RegistrationToken, Code = context.Email.Codes.Single()
            }, call));
        await using AtariGoDbContext database = context.Database.CreateContext();
        bool saved = await database.Users.AnyAsync(user => user.UserName == "Player");

        Assert.IsTrue(saved);
    }
}
