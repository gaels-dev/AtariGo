using Microsoft.EntityFrameworkCore;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Authentication.Transport.PasswordRecovery;

[TestClass]
[TestCategory("Unit")]
public sealed class PasswordRecoveryGrpcServiceUnitTests
{
    private const int SingleRequestLimit = 1;

    [TestMethod]
    [DataRow(RecoveryResult.Reset, RecoveryStatus.Reset)]
    [DataRow(RecoveryResult.InvalidCode, RecoveryStatus.InvalidCode)]
    [DataRow(RecoveryResult.InvalidPassword, RecoveryStatus.InvalidPassword)]
    [DataRow(RecoveryResult.ConfirmationMismatch, RecoveryStatus.ConfirmationMismatch)]
    [DataRow(RecoveryResult.NotSaved, RecoveryStatus.NotSaved)]
    [DataRow(RecoveryResult.Unavailable, RecoveryStatus.Unavailable)]
    public async Task ResetPassword_ServiceResult_MapsStatusAsync(
        RecoveryResult result, RecoveryStatus expected)
    {
        using var context = new PasswordRecoveryUnitTestContext();
        context.Recovery.ResetResult = result;

        PasswordRecoveryResponse response = await context.Service.ResetPassword(
            new ResetPasswordRequest(), new AuthenticationTestCallContext());

        Assert.AreEqual(expected, response.Status);
    }

    [TestMethod]
    [DataRow(RecoveryResult.Accepted, RecoveryStatus.Accepted)]
    [DataRow(RecoveryResult.DeliveryFailed, RecoveryStatus.DeliveryFailed)]
    [DataRow(RecoveryResult.RateLimited, RecoveryStatus.RateLimited)]
    public async Task RequestPasswordRecovery_ServiceResult_MapsStatusAsync(
        RecoveryResult result, RecoveryStatus expected)
    {
        using var context = new PasswordRecoveryUnitTestContext();
        context.Recovery.RequestResult = result;

        PasswordRecoveryResponse response = await RequestAsync(context);

        Assert.AreEqual(expected, response.Status);
    }

    [TestMethod]
    [DataRow(RecoveryResult.Accepted)]
    [DataRow(RecoveryResult.DeliveryFailed)]
    public async Task RequestPasswordRecovery_CodeDelivery_ReturnsResendDelayAsync(
        RecoveryResult result)
    {
        using var context = new PasswordRecoveryUnitTestContext();
        context.Recovery.RequestResult = result;

        PasswordRecoveryResponse response = await RequestAsync(context);

        Assert.AreEqual(PasswordRecoveryOptions.MinimumResendSeconds, response.ResendAfterSeconds);
    }

    [TestMethod]
    public async Task RequestPasswordRecovery_ValidRequest_ForwardsIdentifierAsync()
    {
        using var context = new PasswordRecoveryUnitTestContext();

        await RequestAsync(context);

        Assert.AreEqual("Owner", context.Recovery.Request?.Identifier);
    }

    [TestMethod]
    public async Task ResetPassword_ValidRequest_ForwardsNewPasswordAsync()
    {
        using var context = new PasswordRecoveryUnitTestContext();
        var request = new ResetPasswordRequest { NewPassword = "NewSecret9" };

        await context.Service.ResetPassword(request, new AuthenticationTestCallContext());

        Assert.AreEqual(request.NewPassword, context.Recovery.Reset?.NewPassword);
    }

    [TestMethod]
    public async Task RequestPasswordRecovery_ExhaustedIpQuota_ReportsRateLimitAsync()
    {
        using var context = new PasswordRecoveryUnitTestContext(SingleRequestLimit);
        await RequestAsync(context);

        PasswordRecoveryResponse response = await RequestAsync(context);

        Assert.AreEqual(RecoveryStatus.RateLimited, response.Status);
    }

    [TestMethod]
    public async Task RequestPasswordRecovery_DatabaseFailure_ReturnsUnavailableAsync()
    {
        using var context = new PasswordRecoveryUnitTestContext();
        context.Recovery.Failure = new DbUpdateException("Private test detail.");

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            RequestAsync(context));

        Assert.AreEqual(StatusCode.Unavailable, failure?.StatusCode);
    }

    [TestMethod]
    public async Task RequestPasswordRecovery_CancelledOperation_ReturnsCancelledAsync()
    {
        using var context = new PasswordRecoveryUnitTestContext();
        context.Recovery.Failure = new OperationCanceledException();

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            RequestAsync(context));

        Assert.AreEqual(StatusCode.Cancelled, failure?.StatusCode);
    }

    private static Task<PasswordRecoveryResponse> RequestAsync(
        PasswordRecoveryUnitTestContext context)
    {
        return context.Service.RequestPasswordRecovery(new PasswordRecoveryRequest
        {
            Identifier = "Owner"
        }, new AuthenticationTestCallContext());
    }
}
