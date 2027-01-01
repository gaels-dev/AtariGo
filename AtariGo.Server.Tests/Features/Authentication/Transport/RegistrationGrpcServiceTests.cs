using Microsoft.EntityFrameworkCore;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Contracts.Validation;
using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

[TestClass]
[TestCategory("Unit")]
public sealed class RegistrationGrpcServiceTests
{
    private const int SingleRequestLimit = 1;

    [TestMethod]
    [DataRow(RegistrationStatus.UsernameTaken, RegistrationResult.UsernameTaken)]
    [DataRow(RegistrationStatus.EmailTaken, RegistrationResult.EmailTaken)]
    [DataRow(RegistrationStatus.ReservedUserName, RegistrationResult.ReservedUserName)]
    [DataRow(RegistrationStatus.Error, RegistrationResult.Error)]
    public async Task RegisterAccount_RejectedPreparation_MapsResultAsync(
        RegistrationStatus status, RegistrationResult expected)
    {
        using var context = new RegistrationUnitTestContext();
        context.Accounts.PreparationStatus = status;

        RegisterAccountResponse response = await BeginAsync(context);

        Assert.AreEqual(expected, response.Result);
    }

    [TestMethod]
    public async Task RegisterAccount_PendingCode_DefersAccountCreationAsync()
    {
        using var context = new RegistrationUnitTestContext();

        await BeginAsync(context);

        Assert.AreEqual(0, context.Accounts.RegistrationCalls);
    }

    [TestMethod]
    public async Task ConfirmRegistration_ValidCode_CompletesRegistrationAsync()
    {
        using var context = new RegistrationUnitTestContext();
        RegisterAccountResponse pending = await BeginAsync(context);

        RegisterAccountResponse response = await ConfirmAsync(context, pending.RegistrationToken,
            context.Email.Codes.Single());

        Assert.AreEqual(RegistrationResult.Success, response.Result);
    }

    [TestMethod]
    public async Task ConfirmRegistration_InvalidCode_RejectsRegistrationAsync()
    {
        using var context = new RegistrationUnitTestContext();
        RegisterAccountResponse pending = await BeginAsync(context);

        RegisterAccountResponse response = await ConfirmAsync(context, pending.RegistrationToken,
            "invalid");

        Assert.AreEqual(RegistrationResult.InvalidCode, response.Result);
    }

    [TestMethod]
    public async Task ConfirmRegistration_ExpiredCode_ReportsExpirationAsync()
    {
        using var context = new RegistrationUnitTestContext();
        RegisterAccountResponse pending = await BeginAsync(context);
        context.Clock.Advance(VerificationCodeRules.Lifetime);

        RegisterAccountResponse response = await ConfirmAsync(context, pending.RegistrationToken,
            context.Email.Codes.Single());

        Assert.AreEqual(RegistrationResult.CodeExpired, response.Result);
    }

    [TestMethod]
    public async Task CancelRegistration_PendingCode_PreventsConfirmationAsync()
    {
        using var context = new RegistrationUnitTestContext();
        RegisterAccountResponse pending = await BeginAsync(context);

        await context.Service.CancelRegistration(new RegistrationChallengeRequest
        {
            RegistrationToken = pending.RegistrationToken
        }, new AuthenticationTestCallContext());
        RegisterAccountResponse response = await ConfirmAsync(context, pending.RegistrationToken,
            context.Email.Codes.Single());

        Assert.AreEqual(RegistrationResult.InvalidChallenge, response.Result);
    }

    [TestMethod]
    public async Task ResendRegistrationCode_BeforeDelay_ReportsRateLimitAsync()
    {
        using var context = new RegistrationUnitTestContext();
        RegisterAccountResponse pending = await BeginAsync(context);

        RegisterAccountResponse response = await context.Service.ResendRegistrationCode(
            new RegistrationChallengeRequest { RegistrationToken = pending.RegistrationToken },
            new AuthenticationTestCallContext());

        Assert.AreEqual(RegistrationResult.RateLimited, response.Result);
    }

    [TestMethod]
    public async Task RegisterAccount_DeliveryFails_ReportsFailureAsync()
    {
        using var context = new RegistrationUnitTestContext();
        context.Email.FailDelivery = true;

        RegisterAccountResponse response = await BeginAsync(context);

        Assert.AreEqual(RegistrationResult.DeliveryFailed, response.Result);
    }

    [TestMethod]
    public async Task RegisterAccount_DatabaseFailure_ReturnsUnavailableAsync()
    {
        using var context = new RegistrationUnitTestContext();
        context.Accounts.Failure = new DbUpdateException("Private test detail.");

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            BeginAsync(context));

        Assert.AreEqual(StatusCode.Unavailable, failure?.StatusCode);
    }

    [TestMethod]
    public async Task RegisterAccount_CancelledOperation_ReturnsCancelledAsync()
    {
        using var context = new RegistrationUnitTestContext();
        context.Accounts.Failure = new OperationCanceledException();

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            BeginAsync(context));

        Assert.AreEqual(StatusCode.Cancelled, failure?.StatusCode);
    }

    [TestMethod]
    public async Task RegisterAccount_ExhaustedIpQuota_ReportsRateLimitAsync()
    {
        using var context = new RegistrationUnitTestContext(SingleRequestLimit);
        context.Accounts.PreparationStatus = RegistrationStatus.Error;
        await BeginAsync(context);

        RegisterAccountResponse response = await BeginAsync(context);

        Assert.AreEqual(RegistrationResult.RateLimited, response.Result);
    }

    private static Task<RegisterAccountResponse> BeginAsync(RegistrationUnitTestContext context)
    {
        return context.Service.RegisterAccount(new RegisterAccountRequest
        {
            UserName = "Player", Email = "Owner@example.test",
            Password = "ValidPassword9", PasswordConfirmation = "ValidPassword9"
        }, new AuthenticationTestCallContext());
    }

    private static Task<RegisterAccountResponse> ConfirmAsync(RegistrationUnitTestContext context,
        string token, string code)
    {
        return context.Service.ConfirmRegistration(new ConfirmRegistrationRequest
        {
            RegistrationToken = token, Code = code
        }, new AuthenticationTestCallContext());
    }
}
