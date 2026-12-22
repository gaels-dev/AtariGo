using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GrpcAuthenticationClientTests
{
    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task LoginAsync_DatabaseFailure_PreservesDiagnosticAndClearsPasswordAsync(
        string code)
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var failure = new RpcException(new Status(StatusCode.FailedPrecondition, "Private detail"),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromException<LoginResponse>(failure)
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));

        RpcException actual = await Assert.ThrowsAsync<RpcException>(() =>
            client.LoginAsync("Player", "Secret8"));

        Assert.AreEqual(code, actual.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        Assert.AreEqual(1, interceptor.Calls);
        Assert.AreEqual(string.Empty, ((LoginRequest)interceptor.Request!).Password);
    }

    [TestMethod]
    public async Task LoginAsync_AlreadySignedIn_ReportsRejectionWithoutSessionTokenAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromResult(new LoginResponse
            {
                Result = LoginResult.AlreadySignedIn
            })
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));

        LoginAttemptResult result = await client.LoginAsync("Player", "Secret8");

        Assert.AreEqual(LoginAttemptStatus.AlreadySignedIn, result.Status);
        Assert.AreEqual(string.Empty, result.SessionToken);
        Assert.AreEqual(1, interceptor.Calls);
    }

    [TestMethod]
    [DataRow(LoginResult.Unspecified)]
    [DataRow((LoginResult)999)]
    public async Task LoginAsync_UnknownResult_DoesNotAuthorizeAccessAsync(LoginResult status)
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromResult(new LoginResponse { Result = status })
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));

        LoginAttemptResult result = await client.LoginAsync("Player", "Secret8");

        Assert.AreNotEqual(LoginAttemptStatus.Success, result.Status);
        Assert.AreEqual(string.Empty, result.SessionToken);
    }

    [TestMethod]
    public async Task VerifyLoginCodeAsync_LostResponse_ClearsSecretsAndDoesNotRetryAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromException<LoginResponse>(new RpcException(
                new Status(StatusCode.DeadlineExceeded, "Simulated lost response")))
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));
        using var cancellation = new CancellationTokenSource();
        LoginAttemptResult result = await client.VerifyLoginCodeAsync("pending-token", "012345",
            cancellation.Token);
        Assert.AreEqual(LoginAttemptStatus.Unconfirmed, result.Status);
        Assert.AreEqual(1, interceptor.Calls);
        Assert.AreEqual(cancellation.Token, interceptor.Options.CancellationToken);
        Assert.IsNotNull(interceptor.Options.Deadline);
        Assert.IsInstanceOfType<VerifyLoginCodeRequest>(interceptor.Request);
        VerifyLoginCodeRequest request = (VerifyLoginCodeRequest)interceptor.Request;
        Assert.AreEqual(string.Empty, request.Code);
        Assert.AreEqual(string.Empty, request.ChallengeToken);
    }

    [TestMethod]
    public async Task LoginAsync_ChallengeResponse_PreservesPendingDataAndClearsPasswordAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromResult(new LoginResponse
            {
                Result = LoginResult.ChallengeRequired,
                ChallengeToken = "pending-token",
                MaskedEmail = "p***@example.test"
            })
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));
        LoginAttemptResult result = await client.LoginAsync("Player", "Secret8");
        Assert.AreEqual(LoginAttemptStatus.ChallengeRequired, result.Status);
        Assert.AreEqual("pending-token", result.ChallengeToken);
        Assert.AreEqual("p***@example.test", result.MaskedEmail);
        Assert.IsInstanceOfType<LoginRequest>(interceptor.Request);
        Assert.AreEqual(string.Empty, ((LoginRequest)interceptor.Request).Password);
        Assert.AreEqual(string.Empty, result.SessionToken);
    }
}
