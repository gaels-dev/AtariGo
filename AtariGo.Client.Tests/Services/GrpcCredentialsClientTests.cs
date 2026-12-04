using Grpc.Core;
using Grpc.Core.Interceptors;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Transport;
using AtariGo.Client.Services.Authentication;
using AtariGo.Client.Tests.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class GrpcCredentialsClientTests
{
    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task
        ChangePasswordAsync_DatabaseFailure_ThrowsAsyncChangePasswordDialogViewModelTestsCreateInputCancellatAsync(
        string code)
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new CredentialsResponseInterceptor
        {
            Response = Task.FromException<ChangePasswordResponse>(
                new RpcException(
                    new Status(StatusCode.FailedPrecondition, "Private detail"),
                    new Metadata { { GrpcFailureCodes.TrailerKey, code } }))
        };
        var client = new GrpcCredentialsClient(
            "owner",
            connection.CallInvoker.Intercept(interceptor));
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => client.ChangePasswordAsync(
                ChangePasswordDialogViewModelTests.CreateInput(),
                CancellationToken.None));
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
    public async Task ChangePasswordAsync_DatabaseFailure_MatchesExpectedValuesAsync(
        string code,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new CredentialsResponseInterceptor
        {
            Response = Task.FromException<ChangePasswordResponse>(
                new RpcException(
                    new Status(StatusCode.FailedPrecondition, "Private detail"),
                    new Metadata { { GrpcFailureCodes.TrailerKey, code } }))
        };
        var client = new GrpcCredentialsClient(
            "owner",
            connection.CallInvoker.Intercept(interceptor));
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.ChangePasswordAsync(
                ChangePasswordDialogViewModelTests.CreateInput(),
                CancellationToken.None));
        observations["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"] = (
            (object? )(code),
            (object? )(failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey)));
        observations["MatchesInterceptorCalls"] = ((object? )(1), (object? )(interceptor.Calls));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesChanged")]
    [DataRow("MatchesUnknown")]
    [DataRow("MatchesExpired")]
    [DataRow("MatchesInterceptorCalls")]
    [DataRow("MatchesOptionsHeadersGetValueAuthorization")]
    [DataRow("MatchesInterceptorOptionsCancellationToken")]
    public async Task ChangePassword_TransportFailures_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new CredentialsResponseInterceptor();
        var client = new GrpcCredentialsClient(
            "owner",
            connection.CallInvoker.Intercept(interceptor));
        using var lifetime = new CancellationTokenSource();
        PasswordChangeInput input = ChangePasswordDialogViewModelTests.CreateInput();
        DateTime earliest = DateTime.UtcNow;
        PasswordChangeResult changed = await client.ChangePasswordAsync(input, lifetime.Token);
        interceptor.Response = Task.FromException<ChangePasswordResponse>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Private detail")));
        PasswordChangeResult unknown = await client.ChangePasswordAsync(input, lifetime.Token);
        interceptor.Response = Task.FromException<ChangePasswordResponse>(
            new RpcException(new Status(StatusCode.Unauthenticated, "Private detail")));
        PasswordChangeResult expired = await client.ChangePasswordAsync(input, lifetime.Token);
        observations["MatchesChanged"] = (
            (object? )(PasswordChangeResult.Changed),
            (object? )(changed));
        observations["MatchesUnknown"] = (
            (object? )(PasswordChangeResult.Unconfirmed),
            (object? )(unknown));
        observations["MatchesExpired"] = (
            (object? )(PasswordChangeResult.SessionExpired),
            (object? )(expired));
        observations["MatchesInterceptorCalls"] = ((object? )(3), (object? )(interceptor.Calls));
        observations["MatchesOptionsHeadersGetValueAuthorization"] = (
            (object? )("Bearer owner"),
            (object? )(interceptor.Options.Headers?.GetValue("authorization")));
        observations["MatchesInterceptorOptionsCancellationToken"] = (
            (object? )(lifetime.Token),
            (object? )(interceptor.Options.CancellationToken));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        ChangePassword_TransportFailures_AcceptsInterceptorOptionsDeadlineEarliestAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new CredentialsResponseInterceptor();
        var client = new GrpcCredentialsClient(
            "owner",
            connection.CallInvoker.Intercept(interceptor));
        using var lifetime = new CancellationTokenSource();
        PasswordChangeInput input = ChangePasswordDialogViewModelTests.CreateInput();
        DateTime earliest = DateTime.UtcNow;
        PasswordChangeResult changed = await client.ChangePasswordAsync(input, lifetime.Token);
        interceptor.Response = Task.FromException<ChangePasswordResponse>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Private detail")));
        PasswordChangeResult unknown = await client.ChangePasswordAsync(input, lifetime.Token);
        interceptor.Response = Task.FromException<ChangePasswordResponse>(
            new RpcException(new Status(StatusCode.Unauthenticated, "Private detail")));
        PasswordChangeResult expired = await client.ChangePasswordAsync(input, lifetime.Token);
        _ = interceptor.Options.Headers?.GetValue("authorization");
        Assert.IsTrue(interceptor.Options.Deadline > earliest);
    }
}