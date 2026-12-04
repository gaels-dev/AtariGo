using Grpc.Core;
using Grpc.Core.Interceptors;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Transport;
using AtariGo.Client.Services.Authentication;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class GrpcAuthenticationClientTests
{
    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task LoginAsync_DatabaseFailure_ThrowsAsyncClientLoginAsyncPlayerSecret8Async(
        string code)
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var failure = new RpcException(
            new Status(StatusCode.FailedPrecondition, "Private detail"),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromException<LoginResponse>(failure)
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));
        RpcException actual = await Assert.ThrowsAsync<RpcException>(
            () => client.LoginAsync("Player", "Secret8"));
    }


    [TestMethod]
    [DataRow(
        GrpcFailureCodes.DatabaseSchemaMissing,
        "MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow(
        GrpcFailureCodes.DatabaseUnavailable,
        "MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow(
        GrpcFailureCodes.ServerUnavailable,
        "MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesInterceptorCalls")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesInterceptorCalls")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesInterceptorCalls")]
    [DataRow(
        GrpcFailureCodes.DatabaseSchemaMissing,
        "MatchesLoginRequestInterceptorRequestPassword")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesLoginRequestInterceptorRequestPassword")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesLoginRequestInterceptorRequestPassword")]
    public async Task LoginAsync_DatabaseFailure_MatchesExpectedValuesAsync(
        string code,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var failure = new RpcException(
            new Status(StatusCode.FailedPrecondition, "Private detail"),
            new Metadata { { GrpcFailureCodes.TrailerKey, code } });
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromException<LoginResponse>(failure)
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));
        RpcException actual = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.LoginAsync("Player", "Secret8"));
        observations["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"] = (
            (object? )(code),
            (object? )(actual.Trailers.GetValue(GrpcFailureCodes.TrailerKey)));
        observations["MatchesInterceptorCalls"] = ((object? )(1), (object? )(interceptor.Calls));
        observations["MatchesLoginRequestInterceptorRequestPassword"] = (
            (object? )(string.Empty),
            (object? )(((LoginRequest)interceptor.Request!).Password));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesResultStatus")]
    [DataRow("MatchesResultSessionToken")]
    [DataRow("MatchesInterceptorCalls")]
    public async Task LoginAsync_AlreadySignedIn_MatchesExpectedValuesAsync(string observationName)
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromResult(new LoginResponse { Result = LoginResult.AlreadySignedIn })
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));
        LoginAttemptResult result = await client.LoginAsync("Player", "Secret8");
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultStatus" => (
                (object? )(LoginAttemptStatus.AlreadySignedIn),
                (object? )(result.Status)),
            "MatchesResultSessionToken" => (
                (object? )(string.Empty),
                (object? )(result.SessionToken)),
            "MatchesInterceptorCalls" => ((object? )(1), (object? )(interceptor.Calls)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(LoginResult.Unspecified)]
    [DataRow((LoginResult)999)]
    public async Task LoginAsync_UnknownResult_AreNotEqualResultStatusAsync(LoginResult status)
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromResult(new LoginResponse { Result = status })
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));
        LoginAttemptResult result = await client.LoginAsync("Player", "Secret8");
        Assert.AreNotEqual(LoginAttemptStatus.Success, result.Status);
    }


    [TestMethod]
    [DataRow(LoginResult.Unspecified)]
    [DataRow((LoginResult)999)]
    public async Task LoginAsync_UnknownResult_MatchesResultSessionTokenAsync(LoginResult status)
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromResult(new LoginResponse { Result = status })
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));
        LoginAttemptResult result = await client.LoginAsync("Player", "Secret8");
        Assert.AreEqual(string.Empty, result.SessionToken);
    }


    [TestMethod]
    [DataRow("MatchesResultStatus")]
    [DataRow("MatchesInterceptorCalls")]
    [DataRow("MatchesInterceptorOptionsCancellationToken")]
    [DataRow("MatchesRequestCode")]
    [DataRow("MatchesRequestChallengeToken")]
    public async Task VerifyLoginCodeAsync_LostResponse_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromException<LoginResponse>(
                new RpcException(
                    new Status(StatusCode.DeadlineExceeded, "Simulated lost response")))
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));
        using var cancellation = new CancellationTokenSource();
        LoginAttemptResult result = await client.VerifyLoginCodeAsync(
            "pending-token",
            "012345",
            cancellation.Token);
        observations["MatchesResultStatus"] = (
            (object? )(LoginAttemptStatus.Unconfirmed),
            (object? )(result.Status));
        observations["MatchesInterceptorCalls"] = ((object? )(1), (object? )(interceptor.Calls));
        observations["MatchesInterceptorOptionsCancellationToken"] = (
            (object? )(cancellation.Token),
            (object? )(interceptor.Options.CancellationToken));
        VerifyLoginCodeRequest request = (VerifyLoginCodeRequest)interceptor.Request!;
        observations["MatchesRequestCode"] = ((object? )(string.Empty), (object? )(request!.Code));
        observations["MatchesRequestChallengeToken"] = (
            (object? )(string.Empty),
            (object? )(request!.ChallengeToken));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task VerifyLoginCodeAsync_LostResponse_HasInterceptorOptionsDeadlineAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromException<LoginResponse>(
                new RpcException(
                    new Status(StatusCode.DeadlineExceeded, "Simulated lost response")))
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));
        using var cancellation = new CancellationTokenSource();
        LoginAttemptResult result = await client.VerifyLoginCodeAsync(
            "pending-token",
            "012345",
            cancellation.Token);
        Assert.IsNotNull(interceptor.Options.Deadline);
        VerifyLoginCodeRequest request = (VerifyLoginCodeRequest)interceptor.Request!;
    }


    [TestMethod]
    public async Task VerifyLoginCodeAsync_LostResponse_HasTypeInterceptorRequestAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromException<LoginResponse>(
                new RpcException(
                    new Status(StatusCode.DeadlineExceeded, "Simulated lost response")))
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));
        using var cancellation = new CancellationTokenSource();
        LoginAttemptResult result = await client.VerifyLoginCodeAsync(
            "pending-token",
            "012345",
            cancellation.Token);
        Assert.IsInstanceOfType<VerifyLoginCodeRequest>(interceptor.Request);
        VerifyLoginCodeRequest request = (VerifyLoginCodeRequest)interceptor.Request;
    }


    [TestMethod]
    [DataRow("MatchesResultStatus")]
    [DataRow("MatchesResultChallengeToken")]
    [DataRow("MatchesResultMaskedEmail")]
    [DataRow("MatchesLoginRequestInterceptorRequestPassword")]
    [DataRow("MatchesResultSessionToken")]
    public async Task LoginAsync_ChallengeResponse_MatchesExpectedValuesAsync(
        string observationName)
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromResult(
                new LoginResponse {
                    Result = LoginResult.ChallengeRequired,
                    ChallengeToken = "pending-token",
                    MaskedEmail = "p***@example.test" })
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));
        LoginAttemptResult result = await client.LoginAsync("Player", "Secret8");
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultStatus" => (
                (object? )(LoginAttemptStatus.ChallengeRequired),
                (object? )(result.Status)),
            "MatchesResultChallengeToken" => (
                (object? )("pending-token"),
                (object? )(result.ChallengeToken)),
            "MatchesResultMaskedEmail" => (
                (object? )("p***@example.test"),
                (object? )(result.MaskedEmail)),
            "MatchesLoginRequestInterceptorRequestPassword" => (
                (object? )(string.Empty),
                (object? )(((LoginRequest)interceptor.Request!).Password)),
            "MatchesResultSessionToken" => (
                (object? )(string.Empty),
                (object? )(result.SessionToken)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task LoginAsync_ChallengeResponse_HasTypeInterceptorRequestAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new LoginResponseInterceptor
        {
            Response = Task.FromResult(
                new LoginResponse {
                    Result = LoginResult.ChallengeRequired,
                    ChallengeToken = "pending-token",
                    MaskedEmail = "p***@example.test" })
        };
        var client = new GrpcAuthenticationClient(connection.CallInvoker.Intercept(interceptor));
        LoginAttemptResult result = await client.LoginAsync("Player", "Secret8");
        Assert.IsInstanceOfType<LoginRequest>(interceptor.Request);
    }
}