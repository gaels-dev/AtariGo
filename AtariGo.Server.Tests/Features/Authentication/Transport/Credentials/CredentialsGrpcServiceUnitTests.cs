using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Features.Authentication.Application.Credentials;
using AtariGo.Server.Features.Authentication.Transport;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Authentication.Transport.Credentials;

[TestClass]
[TestCategory("Unit")]
public sealed class CredentialsGrpcServiceUnitTests
{
    private const string CurrentPassword = "OriginalSecret8";
    private const string NewPassword = " NewSecret9 ";

    [TestMethod]
    [DataRow(ChangePasswordResult.Changed, PasswordChangeStatus.Changed)]
    [DataRow(ChangePasswordResult.IncorrectCurrentPassword,
        PasswordChangeStatus.IncorrectCurrentPassword)]
    [DataRow(ChangePasswordResult.InvalidNewPassword, PasswordChangeStatus.InvalidNewPassword)]
    [DataRow(ChangePasswordResult.ConfirmationMismatch, PasswordChangeStatus.ConfirmationMismatch)]
    [DataRow(ChangePasswordResult.CredentialChanged, PasswordChangeStatus.CredentialChanged)]
    [DataRow(ChangePasswordResult.AccountUnavailable, PasswordChangeStatus.AccountUnavailable)]
    public async Task ChangePassword_ServiceResult_MapsStatusAsync(
        ChangePasswordResult result, PasswordChangeStatus expected)
    {
        CredentialsServiceStub credentials = new CredentialsServiceStub { Result = result };
        CredentialsGrpcService service = CreateService(credentials);

        ChangePasswordResponse response = await service.ChangePassword(
            CreateRequest(), CreateCall());

        Assert.AreEqual(expected, response.Status);
    }

    [TestMethod]
    public async Task ChangePassword_ValidSession_ForwardsNewPasswordAsync()
    {
        CredentialsServiceStub credentials = new CredentialsServiceStub();
        CredentialsGrpcService service = CreateService(credentials);

        await service.ChangePassword(CreateRequest(), CreateCall());

        Assert.AreEqual(NewPassword, credentials.Command?.NewPassword);
    }

    [TestMethod]
    public async Task ChangePassword_ValidSession_ForwardsIdentityAsync()
    {
        CredentialsServiceStub credentials = new CredentialsServiceStub();
        CredentialsGrpcService service = CreateService(credentials);

        await service.ChangePassword(CreateRequest(), CreateCall());

        Assert.AreEqual(CredentialSessionStub.OwnerId, credentials.Identity?.UserId);
    }

    [TestMethod]
    public async Task ChangePassword_BearerCredential_ValidatesTokenAsync()
    {
        CredentialSessionStub sessions = new CredentialSessionStub();
        CredentialsGrpcService service = CreateService(new CredentialsServiceStub(), sessions);

        await service.ChangePassword(CreateRequest(), CreateCall());

        Assert.AreEqual(CredentialSessionStub.ValidToken, sessions.ReceivedToken);
    }

    [TestMethod]
    [DataRow("expired", false)]
    [DataRow("guest", true)]
    [DataRow("", false)]
    public async Task ChangePassword_RejectedCredential_ReturnsUnauthenticatedAsync(
        string credential, bool guest)
    {
        CredentialsGrpcService service = CreateService(new CredentialsServiceStub());

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.ChangePassword(CreateRequest(), CreateCall(credential, guest)));

        Assert.AreEqual(StatusCode.Unauthenticated, failure?.StatusCode);
    }

    [TestMethod]
    public async Task ChangePassword_DatabaseFailure_ReturnsUnavailableAsync()
    {
        CredentialsGrpcService service = CreateFailingService();

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.ChangePassword(CreateRequest(), CreateCall()));

        Assert.AreEqual(StatusCode.Unavailable, failure?.StatusCode);
    }

    [TestMethod]
    public async Task ChangePassword_DatabaseFailure_ReturnsFailureCodeAsync()
    {
        CredentialsGrpcService service = CreateFailingService();

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.ChangePassword(CreateRequest(), CreateCall()));

        Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
            failure?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    public async Task ChangePassword_CancelledRequest_ReturnsCancelledAsync()
    {
        CredentialsServiceStub credentials = new CredentialsServiceStub
        {
            Failure = new OperationCanceledException()
        };
        CredentialsGrpcService service = CreateService(credentials);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        AuthenticationTestCallContext call = new AuthenticationTestCallContext(cancellation.Token);
        call.RequestHeaders.Add("authorization", "Bearer " + CredentialSessionStub.ValidToken);

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.ChangePassword(CreateRequest(), call));

        Assert.AreEqual(StatusCode.Cancelled, failure?.StatusCode);
    }

    private static CredentialsGrpcService CreateService(CredentialsServiceStub credentials,
        CredentialSessionStub? sessions = null)
    {
        return new CredentialsGrpcService(credentials, sessions ?? new CredentialSessionStub(),
            NullLogger<CredentialsGrpcService>.Instance);
    }

    private static CredentialsGrpcService CreateFailingService()
    {
        return CreateService(new CredentialsServiceStub
        {
            Failure = new DbUpdateException("PRIVATE_STORAGE_VALUE")
        });
    }

    private static ChangePasswordRequest CreateRequest()
    {
        return new ChangePasswordRequest
        {
            CurrentPassword = CurrentPassword,
            NewPassword = NewPassword,
            Confirmation = NewPassword
        };
    }

    private static AuthenticationTestCallContext CreateCall(
        string credential = CredentialSessionStub.ValidToken, bool guest = false)
    {
        AuthenticationTestCallContext call = new AuthenticationTestCallContext();
        if (credential.Length > 0)
        {
            call.RequestHeaders.Add(guest ? "x-guest-credential" : "authorization",
                guest ? credential : "Bearer " + credential);
        }
        return call;
    }
}
