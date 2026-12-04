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
public sealed class GrpcPasswordRecoveryClientTests
{
    [TestMethod]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing)]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable)]
    [DataRow(GrpcFailureCodes.ServerUnavailable)]
    public async Task
        ResetAsync_DatabaseFailure_ThrowsAsyncResetAsyncInputCancellationTokenNoneAsync(
        string code)
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new RecoveryResponseInterceptor
        {
            Response = Task.FromException<PasswordRecoveryResponse>(
                new RpcException(
                    new Status(StatusCode.FailedPrecondition, "Private detail"),
                    new Metadata { { GrpcFailureCodes.TrailerKey, code } }))
        };
        var client = new GrpcPasswordRecoveryClient(connection.CallInvoker.Intercept(interceptor));
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => client.ResetAsync(input, CancellationToken.None));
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
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesInterceptorRequestNewPassword")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesInterceptorRequestNewPassword")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesInterceptorRequestNewPassword")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesInterceptorRequestCode")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesInterceptorRequestCode")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesInterceptorRequestCode")]
    [DataRow(GrpcFailureCodes.DatabaseSchemaMissing, "MatchesInterceptorRequestConfirmation")]
    [DataRow(GrpcFailureCodes.DatabaseUnavailable, "MatchesInterceptorRequestConfirmation")]
    [DataRow(GrpcFailureCodes.ServerUnavailable, "MatchesInterceptorRequestConfirmation")]
    public async Task ResetAsync_DatabaseFailure_MatchesExpectedValuesAsync(
        string code,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new RecoveryResponseInterceptor
        {
            Response = Task.FromException<PasswordRecoveryResponse>(
                new RpcException(
                    new Status(StatusCode.FailedPrecondition, "Private detail"),
                    new Metadata { { GrpcFailureCodes.TrailerKey, code } }))
        };
        var client = new GrpcPasswordRecoveryClient(connection.CallInvoker.Intercept(interceptor));
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.ResetAsync(input, CancellationToken.None));
        observations["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"] = (
            (object? )(code),
            (object? )(failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey)));
        observations["MatchesInterceptorCalls"] = ((object? )(1), (object? )(interceptor.Calls));
        observations["MatchesInterceptorRequestNewPassword"] = (
            (object? )(string.Empty),
            (object? )(interceptor.Request!.NewPassword));
        observations["MatchesInterceptorRequestCode"] = (
            (object? )(string.Empty),
            (object? )(interceptor.Request!.Code));
        observations["MatchesInterceptorRequestConfirmation"] = (
            (object? )(string.Empty),
            (object? )(interceptor.Request!.Confirmation));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesRejected")]
    [DataRow("MatchesUnknown")]
    [DataRow("MatchesInterceptorCalls")]
    [DataRow("MatchesInterceptorOptionsCancellationToken")]
    [DataRow("MatchesInterceptorRequestCode")]
    [DataRow("MatchesInterceptorRequestNewPassword")]
    [DataRow("MatchesInterceptorRequestConfirmation")]
    public async Task ResetAsync_LostResponse_MatchesExpectedValuesAsync(string observationName)
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new RecoveryResponseInterceptor();
        var client = new GrpcPasswordRecoveryClient(connection.CallInvoker.Intercept(interceptor));
        using var lifetime = new CancellationTokenSource();
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();
        DateTime started = DateTime.UtcNow;
        PasswordRecoveryResult rejected = await client.ResetAsync(input, lifetime.Token);
        interceptor.Response = Task.FromException<PasswordRecoveryResponse>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Private detail")));
        PasswordRecoveryResult unknown = await client.ResetAsync(input, lifetime.Token);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesRejected" => (
                (object? )(PasswordRecoveryResult.NotSaved),
                (object? )(rejected)),
            "MatchesUnknown" => (
                (object? )(PasswordRecoveryResult.Unconfirmed),
                (object? )(unknown)),
            "MatchesInterceptorCalls" => ((object? )(2), (object? )(interceptor.Calls)),
            "MatchesInterceptorOptionsCancellationToken" => (
                (object? )(lifetime.Token),
                (object? )(interceptor.Options.CancellationToken)),
            "MatchesInterceptorRequestCode" => (
                (object? )(string.Empty),
                (object? )(interceptor.Request!.Code)),
            "MatchesInterceptorRequestNewPassword" => (
                (object? )(string.Empty),
                (object? )(interceptor.Request!.NewPassword)),
            "MatchesInterceptorRequestConfirmation" => (
                (object? )(string.Empty),
                (object? )(interceptor.Request!.Confirmation)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ResetAsync_LostResponse_AcceptsInterceptorOptionsDeadlineStartedAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new RecoveryResponseInterceptor();
        var client = new GrpcPasswordRecoveryClient(connection.CallInvoker.Intercept(interceptor));
        using var lifetime = new CancellationTokenSource();
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();
        DateTime started = DateTime.UtcNow;
        PasswordRecoveryResult rejected = await client.ResetAsync(input, lifetime.Token);
        interceptor.Response = Task.FromException<PasswordRecoveryResponse>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Private detail")));
        PasswordRecoveryResult unknown = await client.ResetAsync(input, lifetime.Token);
        Assert.IsTrue(interceptor.Options.Deadline > started);
    }


    [TestMethod]
    public async Task ResetAsync_LostResponse_OmitsInterceptorOptionsHeadersAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new RecoveryResponseInterceptor();
        var client = new GrpcPasswordRecoveryClient(connection.CallInvoker.Intercept(interceptor));
        using var lifetime = new CancellationTokenSource();
        PasswordRecoveryInput input = PasswordRecoveryDialogViewModelTests.CreateInput();
        DateTime started = DateTime.UtcNow;
        PasswordRecoveryResult rejected = await client.ResetAsync(input, lifetime.Token);
        interceptor.Response = Task.FromException<PasswordRecoveryResponse>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Private detail")));
        PasswordRecoveryResult unknown = await client.ResetAsync(input, lifetime.Token);
        Assert.IsNull(interceptor.Options.Headers);
    }
}