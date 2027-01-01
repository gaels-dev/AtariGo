using Microsoft.EntityFrameworkCore;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

[TestClass]
[TestCategory("Unit")]
public sealed class AuthenticationGrpcServiceUnitTests
{
    private const int OwnerId = 7;
    private const int SingleRequestLimit = 1;
    private const long ExpirationUnixSeconds = 1_700_000_000;
    private const long RetryUnixSeconds = 1_700_000_030;
    private const string OwnerName = "Owner";
    private const string Password = "OriginalSecret8";
    private const string SessionToken = "issued-session";
    private const string ChallengeToken = "pending-challenge";
    private const string VerificationCode = "123456";
    private const string CultureName = "de-DE";
    private const string MaskedEmail = "O***@example.test";

    [TestMethod]
    [DataRow(LoginStatus.Success, LoginResult.Success)]
    [DataRow(LoginStatus.InvalidCredentials, LoginResult.InvalidCredentials)]
    [DataRow(LoginStatus.ChallengeRequired, LoginResult.ChallengeRequired)]
    [DataRow(LoginStatus.AccountRestricted, LoginResult.AccountRestricted)]
    [DataRow(LoginStatus.InvalidCode, LoginResult.InvalidCode)]
    [DataRow(LoginStatus.CodeExpired, LoginResult.CodeExpired)]
    [DataRow(LoginStatus.InvalidChallenge, LoginResult.InvalidChallenge)]
    [DataRow(LoginStatus.TemporarilyLocked, LoginResult.TemporarilyLocked)]
    [DataRow(LoginStatus.DeliveryFailed, LoginResult.DeliveryFailed)]
    [DataRow(LoginStatus.RateLimited, LoginResult.RateLimited)]
    [DataRow(LoginStatus.AlreadySignedIn, LoginResult.AlreadySignedIn)]
    [DataRow(LoginStatus.Unavailable, LoginResult.Unavailable)]
    public async Task Login_ServiceResult_MapsStatusAsync(LoginStatus status, LoginResult expected)
    {
        using AuthenticationUnitTestContext context = new AuthenticationUnitTestContext();
        context.Authentication.Result = CreateResult(status);

        LoginResponse response = await context.Service.Login(CreateLogin(), context.Call);

        Assert.AreEqual(expected, response.Result);
    }

    [TestMethod]
    public async Task Login_Success_MapsSessionTokenAsync()
    {
        using AuthenticationUnitTestContext context = CreateSuccessfulContext();

        LoginResponse response = await context.Service.Login(CreateLogin(), context.Call);

        Assert.AreEqual(SessionToken, response.SessionToken);
    }

    [TestMethod]
    [DataRow(LoginStatus.ChallengeRequired)]
    [DataRow(LoginStatus.Unavailable)]
    public async Task Login_UnsuccessfulResult_OmitsSessionTokenAsync(LoginStatus status)
    {
        using AuthenticationUnitTestContext context = new AuthenticationUnitTestContext();
        context.Authentication.Result = CreateResult(status);

        LoginResponse response = await context.Service.Login(CreateLogin(), context.Call);

        Assert.IsEmpty(response.SessionToken);
    }

    [TestMethod]
    public async Task Login_ChallengeResult_MapsChallengeTokenAsync()
    {
        using AuthenticationUnitTestContext context = CreateSuccessfulContext();
        context.Authentication.Result = CreateResult(LoginStatus.ChallengeRequired);

        LoginResponse response = await context.Service.Login(CreateLogin(), context.Call);

        Assert.AreEqual(ChallengeToken, response.ChallengeToken);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Login_ChallengeResult_MapsExpirationAsync(bool hasExpiration)
    {
        using AuthenticationUnitTestContext context = new AuthenticationUnitTestContext();
        context.Authentication.Result = CreateResult(LoginStatus.ChallengeRequired) with
        {
            CodeExpiresAt = hasExpiration ? CreateDate(ExpirationUnixSeconds) : null
        };
        long expected = hasExpiration ? ExpirationUnixSeconds : 0;

        LoginResponse response = await context.Service.Login(CreateLogin(), context.Call);

        Assert.AreEqual(expected, response.CodeExpiresAtUnixSeconds);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Login_ChallengeResult_MapsRetryTimeAsync(bool hasRetry)
    {
        using AuthenticationUnitTestContext context = new AuthenticationUnitTestContext();
        context.Authentication.Result = CreateResult(LoginStatus.ChallengeRequired) with
        {
            RetryAt = hasRetry ? CreateDate(RetryUnixSeconds) : null
        };
        long expected = hasRetry ? RetryUnixSeconds : 0;

        LoginResponse response = await context.Service.Login(CreateLogin(), context.Call);

        Assert.AreEqual(expected, response.RetryAtUnixSeconds);
    }

    [TestMethod]
    public async Task Login_Request_ForwardsPasswordAsync()
    {
        using AuthenticationUnitTestContext context = new AuthenticationUnitTestContext();

        await context.Service.Login(CreateLogin(), context.Call);

        Assert.AreEqual(Password, context.Authentication.ReceivedPassword);
    }

    [TestMethod]
    public async Task Login_CompletedRequest_ClearsRequestPasswordAsync()
    {
        using AuthenticationUnitTestContext context = new AuthenticationUnitTestContext();
        LoginRequest request = CreateLogin();

        await context.Service.Login(request, context.Call);

        Assert.IsEmpty(request.Password);
    }

    [TestMethod]
    public async Task VerifyLoginCode_CompletedRequest_ClearsCodeAsync()
    {
        using AuthenticationUnitTestContext context = new AuthenticationUnitTestContext();
        VerifyLoginCodeRequest request = new VerifyLoginCodeRequest
        {
            ChallengeToken = ChallengeToken, Code = VerificationCode
        };

        await context.Service.VerifyLoginCode(request, context.Call);

        Assert.IsEmpty(request.Code);
    }

    [TestMethod]
    public async Task ResendLoginCode_Request_ForwardsCultureAsync()
    {
        using AuthenticationUnitTestContext context = new AuthenticationUnitTestContext();

        await context.Service.ResendLoginCode(new ResendLoginCodeRequest
        {
            ChallengeToken = ChallengeToken, CultureName = CultureName
        }, context.Call);

        Assert.AreEqual(CultureName, context.Authentication.ChallengeCommand?.CultureName);
    }

    [TestMethod]
    public async Task CancelLogin_Request_ForwardsChallengeAsync()
    {
        using AuthenticationUnitTestContext context = new AuthenticationUnitTestContext();

        await context.Service.CancelLogin(new CancelLoginRequest
        {
            ChallengeToken = ChallengeToken
        }, context.Call);

        Assert.AreEqual(ChallengeToken, context.Authentication.CancelledChallenge);
    }

    [TestMethod]
    public async Task Login_ChangedForwardedHeaders_DoesNotBypassIpLimitAsync()
    {
        using AuthenticationUnitTestContext context = new AuthenticationUnitTestContext(
            SingleRequestLimit);
        SetForwardedAddress(context.Call, "203.0.113.1");
        await context.Service.Login(CreateLogin(), context.Call);
        SetForwardedAddress(context.Call, "203.0.113.2");

        LoginResponse response = await context.Service.Login(CreateLogin(), context.Call);

        Assert.AreEqual(LoginResult.RateLimited, response.Result);
    }

    [TestMethod]
    public async Task Login_DatabaseFailure_ReturnsUnavailableAsync()
    {
        using AuthenticationUnitTestContext context = new AuthenticationUnitTestContext();
        context.Authentication.Failure = new DbUpdateException("PRIVATE_STORAGE_VALUE");

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            context.Service.Login(CreateLogin(), context.Call));

        Assert.AreEqual(StatusCode.Unavailable, failure?.StatusCode);
    }

    [TestMethod]
    public async Task Login_DatabaseFailure_ReturnsFailureCodeAsync()
    {
        using AuthenticationUnitTestContext context = new AuthenticationUnitTestContext();
        context.Authentication.Failure = new DbUpdateException("PRIVATE_STORAGE_VALUE");

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            context.Service.Login(CreateLogin(), context.Call));

        Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
            failure?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    public async Task Login_CancelledOperation_ReturnsCancelledAsync()
    {
        using AuthenticationUnitTestContext context = new AuthenticationUnitTestContext();
        context.Authentication.Failure = new OperationCanceledException();

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            context.Service.Login(CreateLogin(), context.Call));

        Assert.AreEqual(StatusCode.Cancelled, failure?.StatusCode);
    }

    private static LoginRequest CreateLogin()
    {
        return new LoginRequest
        {
            Identifier = OwnerName, Password = Password, CultureName = CultureName
        };
    }

    private static LoginOperationResult CreateResult(LoginStatus status)
    {
        return new LoginOperationResult(status)
        {
            UserId = OwnerId,
            UserName = OwnerName,
            SessionToken = SessionToken,
            ChallengeToken = ChallengeToken,
            MaskedEmail = MaskedEmail
        };
    }

    private static AuthenticationUnitTestContext CreateSuccessfulContext()
    {
        AuthenticationUnitTestContext context = new AuthenticationUnitTestContext();
        context.Authentication.Result = CreateResult(LoginStatus.Success);
        return context;
    }

    private static DateTime CreateDate(long unixSeconds)
    {
        return DateTime.SpecifyKind(DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime,
            DateTimeKind.Unspecified);
    }

    private static void SetForwardedAddress(AuthenticationTestCallContext call, string address)
    {
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("x-forwarded-for", address);
        call.RequestHeaders.Add("x-real-ip", address);
        call.HttpContext.Request.Headers["X-Forwarded-For"] = address;
        call.HttpContext.Request.Headers["X-Real-IP"] = address;
    }
}
