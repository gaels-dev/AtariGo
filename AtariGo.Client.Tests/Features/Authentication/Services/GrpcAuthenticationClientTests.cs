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
    private const int SingleCallCount = 1;
    private const string TestServerAddress = "https://localhost:7061";
    private const string TestPlayer = "Player";
    private const string TestPassword = "Secret8";
    private const string TestChallengeToken = "pending-token";
    private const string TestCode = "012345";
    private const string TestMaskedEmail = "p***@example.test";

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task LoginAsync_DatabaseFailure_PreservesDiagnosticTrailerAsync(string code)
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateDatabaseFailureInterceptor(code);
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);

        RpcException? actual = await CaptureRpcExceptionAsync(
            () => client.LoginAsync(TestPlayer, TestPassword));

        Assert.AreEqual(code, actual?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task LoginAsync_DatabaseFailure_DoesNotRetryAsync(string code)
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateDatabaseFailureInterceptor(code);
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);

        await CaptureRpcExceptionAsync(() => client.LoginAsync(TestPlayer, TestPassword));

        Assert.AreEqual(SingleCallCount, interceptor.Calls);
    }

    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task LoginAsync_DatabaseFailure_ClearsPasswordAsync(string code)
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateDatabaseFailureInterceptor(code);
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);

        await CaptureRpcExceptionAsync(() => client.LoginAsync(TestPlayer, TestPassword));

        Assert.AreEqual(string.Empty, ((LoginRequest)interceptor.Request!).Password);
    }

    [TestMethod]
    public async Task LoginAsync_AlreadySignedIn_ReportsAlreadySignedInStatusAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateAlreadySignedInInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);

        LoginAttemptResult result = await client.LoginAsync(TestPlayer, TestPassword);

        Assert.AreEqual(LoginAttemptStatus.AlreadySignedIn, result.Status);
    }

    [TestMethod]
    public async Task LoginAsync_AlreadySignedIn_LeavesSessionTokenEmptyAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateAlreadySignedInInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);

        LoginAttemptResult result = await client.LoginAsync(TestPlayer, TestPassword);

        Assert.AreEqual(string.Empty, result.SessionToken);
    }

    [TestMethod]
    public async Task LoginAsync_AlreadySignedIn_CallsServerOnceAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateAlreadySignedInInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);

        await client.LoginAsync(TestPlayer, TestPassword);

        Assert.AreEqual(SingleCallCount, interceptor.Calls);
    }

    [TestMethod]
    [DataRow(LoginResult.Unspecified)]
    [DataRow((LoginResult)999)]
    public async Task LoginAsync_UnknownResult_DoesNotReportSuccessAsync(LoginResult status)
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromResult(new LoginResponse { Result = status })
        };
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);

        LoginAttemptResult result = await client.LoginAsync(TestPlayer, TestPassword);

        Assert.AreNotEqual(LoginAttemptStatus.Success, result.Status);
    }

    [TestMethod]
    [DataRow(LoginResult.Unspecified)]
    [DataRow((LoginResult)999)]
    public async Task LoginAsync_UnknownResult_LeavesSessionTokenEmptyAsync(LoginResult status)
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromResult(new LoginResponse { Result = status })
        };
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);

        LoginAttemptResult result = await client.LoginAsync(TestPlayer, TestPassword);

        Assert.AreEqual(string.Empty, result.SessionToken);
    }

    [TestMethod]
    public async Task VerifyLoginCodeAsync_LostResponse_ReportsUnconfirmedAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateLostResponseInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);
        using CancellationTokenSource cancellation = new CancellationTokenSource();

        LoginAttemptResult result = await client.VerifyLoginCodeAsync(
            TestChallengeToken,
            TestCode,
            cancellation.Token);

        Assert.AreEqual(LoginAttemptStatus.Unconfirmed, result.Status);
    }

    [TestMethod]
    public async Task VerifyLoginCodeAsync_LostResponse_DoesNotRetryAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateLostResponseInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);
        using CancellationTokenSource cancellation = new CancellationTokenSource();

        await client.VerifyLoginCodeAsync(TestChallengeToken, TestCode, cancellation.Token);

        Assert.AreEqual(SingleCallCount, interceptor.Calls);
    }

    [TestMethod]
    public async Task VerifyLoginCodeAsync_LostResponse_PropagatesCancellationTokenAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateLostResponseInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);
        using CancellationTokenSource cancellation = new CancellationTokenSource();

        await client.VerifyLoginCodeAsync(TestChallengeToken, TestCode, cancellation.Token);

        Assert.AreEqual(cancellation.Token, interceptor.Options.CancellationToken);
    }

    [TestMethod]
    public async Task VerifyLoginCodeAsync_LostResponse_SetsDeadlineAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateLostResponseInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);
        using CancellationTokenSource cancellation = new CancellationTokenSource();

        await client.VerifyLoginCodeAsync(TestChallengeToken, TestCode, cancellation.Token);

        Assert.IsNotNull(interceptor.Options.Deadline);
    }

    [TestMethod]
    public async Task VerifyLoginCodeAsync_LostResponse_SendsVerifyLoginCodeRequestAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateLostResponseInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);
        using CancellationTokenSource cancellation = new CancellationTokenSource();

        await client.VerifyLoginCodeAsync(TestChallengeToken, TestCode, cancellation.Token);

        Assert.IsInstanceOfType<VerifyLoginCodeRequest>(interceptor.Request);
    }

    [TestMethod]
    public async Task VerifyLoginCodeAsync_LostResponse_ClearsCodeAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateLostResponseInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);
        using CancellationTokenSource cancellation = new CancellationTokenSource();

        await client.VerifyLoginCodeAsync(TestChallengeToken, TestCode, cancellation.Token);

        Assert.AreEqual(string.Empty, ((VerifyLoginCodeRequest)interceptor.Request!).Code);
    }

    [TestMethod]
    public async Task VerifyLoginCodeAsync_LostResponse_ClearsChallengeTokenAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateLostResponseInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);
        using CancellationTokenSource cancellation = new CancellationTokenSource();

        await client.VerifyLoginCodeAsync(TestChallengeToken, TestCode, cancellation.Token);

        Assert.AreEqual(
            string.Empty,
            ((VerifyLoginCodeRequest)interceptor.Request!).ChallengeToken);
    }

    [TestMethod]
    public async Task LoginAsync_ChallengeResponse_ReportsChallengeRequiredStatusAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateChallengeInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);

        LoginAttemptResult result = await client.LoginAsync(TestPlayer, TestPassword);

        Assert.AreEqual(LoginAttemptStatus.ChallengeRequired, result.Status);
    }

    [TestMethod]
    public async Task LoginAsync_ChallengeResponse_PreservesChallengeTokenAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateChallengeInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);

        LoginAttemptResult result = await client.LoginAsync(TestPlayer, TestPassword);

        Assert.AreEqual(TestChallengeToken, result.ChallengeToken);
    }

    [TestMethod]
    public async Task LoginAsync_ChallengeResponse_PreservesMaskedEmailAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateChallengeInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);

        LoginAttemptResult result = await client.LoginAsync(TestPlayer, TestPassword);

        Assert.AreEqual(TestMaskedEmail, result.MaskedEmail);
    }

    [TestMethod]
    public async Task LoginAsync_ChallengeResponse_SendsLoginRequestAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateChallengeInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);

        await client.LoginAsync(TestPlayer, TestPassword);

        Assert.IsInstanceOfType<LoginRequest>(interceptor.Request);
    }

    [TestMethod]
    public async Task LoginAsync_ChallengeResponse_ClearsPasswordAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateChallengeInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);

        await client.LoginAsync(TestPlayer, TestPassword);

        Assert.AreEqual(string.Empty, ((LoginRequest)interceptor.Request!).Password);
    }

    [TestMethod]
    public async Task LoginAsync_ChallengeResponse_LeavesSessionTokenEmptyAsync()
    {
        using GrpcClientConnection connection = CreateConnection();
        LoginResponseInterceptor interceptor = CreateChallengeInterceptor();
        GrpcAuthenticationClient client = CreateClient(connection, interceptor);

        LoginAttemptResult result = await client.LoginAsync(TestPlayer, TestPassword);

        Assert.AreEqual(string.Empty, result.SessionToken);
    }

    private static GrpcClientConnection CreateConnection()
    {
        return new GrpcClientConnection(new Uri(TestServerAddress));
    }

    private static GrpcAuthenticationClient CreateClient(
        GrpcClientConnection connection,
        LoginResponseInterceptor interceptor)
    {
        return new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));
    }

    private static LoginResponseInterceptor CreateDatabaseFailureInterceptor(string code)
    {
        RpcException failure = new RpcException(
            new Status(StatusCode.FailedPrecondition, "Private detail"),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
        return new LoginResponseInterceptor
        {
            Response = Task.FromException<LoginResponse>(failure)
        };
    }

    private static LoginResponseInterceptor CreateAlreadySignedInInterceptor()
    {
        return new LoginResponseInterceptor
        {
            Response = Task.FromResult(new LoginResponse
            {
                Result = LoginResult.AlreadySignedIn
            })
        };
    }

    private static LoginResponseInterceptor CreateLostResponseInterceptor()
    {
        return new LoginResponseInterceptor
        {
            Response = Task.FromException<LoginResponse>(new RpcException(
                new Status(StatusCode.DeadlineExceeded, "Simulated lost response")))
        };
    }

    private static LoginResponseInterceptor CreateChallengeInterceptor()
    {
        return new LoginResponseInterceptor
        {
            Response = Task.FromResult(new LoginResponse
            {
                Result = LoginResult.ChallengeRequired,
                ChallengeToken = TestChallengeToken,
                MaskedEmail = TestMaskedEmail
            })
        };
    }

    private static async Task<RpcException?> CaptureRpcExceptionAsync(Func<Task> action)
    {
        try
        {
            await action();
            return null;
        }
        catch (RpcException exception)
        {
            return exception;
        }
    }
}