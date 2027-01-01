using Microsoft.EntityFrameworkCore;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Data;
using AtariGo.Server.Features.Authentication.Transport;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Authentication.Transport.Credentials;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed class CredentialsGrpcServiceTests
{
    [TestMethod]
    public async Task ChangePassword_ValidRequest_RevokesPreviousSessionAsync()
    {
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync();

        await ChangeAsync(context, CreateRequest());
        await using AtariGoDbContext database = context.Database.CreateContext();
        string state = await database.Sessions.Where(session => session.User.UserName == "Owner")
            .Select(session => session.State).SingleAsync();

        Assert.AreEqual(DatabaseValues.SessionStates.Revoked, state);
    }

    [TestMethod]
    [DataRow("Wrong", AuthenticationTransportTestContext.NewPassword,
        PasswordChangeStatus.IncorrectCurrentPassword)]
    [DataRow(AuthenticationTransportTestContext.OriginalPassword, "short",
        PasswordChangeStatus.InvalidNewPassword)]
    [DataRow(AuthenticationTransportTestContext.OriginalPassword, "DifferentSecret9",
        PasswordChangeStatus.ConfirmationMismatch)]
    public async Task ChangePassword_InvalidRequest_RejectsChangeAsync(string current,
        string password, PasswordChangeStatus expected)
    {
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync();
        var request = new ChangePasswordRequest
        {
            CurrentPassword = current, NewPassword = password,
            Confirmation = AuthenticationTransportTestContext.NewPassword
        };

        ChangePasswordResponse response = await ChangeAsync(context, request);

        Assert.AreEqual(expected, response.Status);
    }

    [TestMethod]
    public async Task ChangePassword_WriteFails_PreservesCredentialAsync()
    {
        var interceptor = new CredentialUpdateInterceptor { FailUpdate = true };
        await using AuthenticationTransportTestContext context =
            await AuthenticationTransportTestContext.CreateAsync(interceptor);
        await using AtariGoDbContext database = context.Database.CreateContext();
        string original = await database.Credentials.Where(
            credential => credential.User.UserName == "Owner")
            .Select(credential => credential.PasswordHash).SingleAsync();

        await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            ChangeAsync(context, CreateRequest()));
        string saved = await database.Credentials.AsNoTracking().Where(
            credential => credential.User.UserName == "Owner")
            .Select(credential => credential.PasswordHash).SingleAsync();

        Assert.AreEqual(original, saved);
    }

    private static Task<ChangePasswordResponse> ChangeAsync(
        AuthenticationTransportTestContext context, ChangePasswordRequest request)
    {
        return context.CallAsync<CredentialsGrpcService, ChangePasswordResponse>(
            (service, call) => service.ChangePassword(request, call), "Owner");
    }

    private static ChangePasswordRequest CreateRequest()
    {
        return new ChangePasswordRequest
        {
            CurrentPassword = AuthenticationTransportTestContext.OriginalPassword,
            NewPassword = AuthenticationTransportTestContext.NewPassword,
            Confirmation = AuthenticationTransportTestContext.NewPassword
        };
    }
}
