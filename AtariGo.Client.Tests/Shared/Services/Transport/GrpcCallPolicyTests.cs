using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Features.Leaderboard.Services;
using AtariGo.Client.Features.Sessions.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Shared.Services.Transport;

[TestClass]
[TestCategory("Unit")]
public sealed class GrpcCallPolicyTests
{
    private const int LeaderboardLimit = 10;
    private const string TestServerAddress = "https://localhost:7061";

    [TestMethod]
    [DataRow(StatusCode.Unauthenticated, ClientFailureReason.SessionExpired)]
    [DataRow(StatusCode.Unavailable, ClientFailureReason.Unavailable)]
    [DataRow(StatusCode.NotFound, ClientFailureReason.NotFound)]
    public async Task ExecuteAsync_TransportFailure_ExposesApplicationReasonAsync(
        StatusCode status,
        ClientFailureReason expected)
    {
        RpcException transport = new RpcException(new Status(status, "BusinessCode"));

        ClientRequestException? failure = await CaptureClientFailureAsync(transport);

        Assert.AreEqual(expected, failure?.Reason);
    }

    [TestMethod]
    [DataRow(StatusCode.Unauthenticated)]
    [DataRow(StatusCode.Unavailable)]
    [DataRow(StatusCode.NotFound)]
    public async Task ExecuteAsync_TransportFailure_PreservesErrorCodeAsync(StatusCode status)
    {
        RpcException transport = new RpcException(new Status(status, "BusinessCode"));

        ClientRequestException? failure = await CaptureClientFailureAsync(transport);

        Assert.AreEqual("BusinessCode", failure?.ErrorCode);
    }

    [TestMethod]
    [DataRow(StatusCode.Unauthenticated)]
    [DataRow(StatusCode.Unavailable)]
    [DataRow(StatusCode.NotFound)]
    public async Task ExecuteAsync_TransportFailure_PreservesInnerExceptionAsync(StatusCode status)
    {
        RpcException transport = new RpcException(new Status(status, "BusinessCode"));

        ClientRequestException? failure = await CaptureClientFailureAsync(transport);

        Assert.AreSame(transport, failure?.InnerException);
    }

    [TestMethod]
    [DataRow(StatusCode.Unauthenticated)]
    [DataRow(StatusCode.Unavailable)]
    [DataRow(StatusCode.NotFound)]
    public async Task ExecuteAsync_TransportFailure_DoesNotLeakErrorCodeInMessageAsync(
        StatusCode status)
    {
        RpcException transport = new RpcException(new Status(status, "BusinessCode"));

        ClientRequestException? failure = await CaptureClientFailureAsync(transport);

        Assert.IsFalse(
            failure?.Message.Contains("BusinessCode", StringComparison.Ordinal) ?? true);
    }

    [TestMethod]
    public async Task ExecuteAsync_SuspensionTrailer_PreservesPermissionDeniedReasonAsync()
    {
        RpcException transport = CreateSuspensionException();

        ClientRequestException? failure = await CaptureClientFailureAsync(transport);

        Assert.AreEqual(ClientFailureReason.PermissionDenied, failure?.Reason);
    }

    [TestMethod]
    public async Task ExecuteAsync_SuspensionTrailer_PreservesSpecificErrorCodeAsync()
    {
        RpcException transport = CreateSuspensionException();

        ClientRequestException? failure = await CaptureClientFailureAsync(transport);

        Assert.AreEqual(GrpcFailureCodes.AccountSuspended, failure?.ErrorCode);
    }

    [TestMethod]
    public async Task ExecuteAsync_SuspensionTrailer_PreservesInnerExceptionAsync()
    {
        RpcException transport = CreateSuspensionException();

        ClientRequestException? failure = await CaptureClientFailureAsync(transport);

        Assert.AreSame(transport, failure?.InnerException);
    }

    [TestMethod]
    public async Task RpcAdapters_AllOperations_RecordsExpectedMethodOrderAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        using CancellationTokenSource streamCancellation = new CancellationTokenSource();
        AdapterCallReport report = await RecordAdapterCallsAsync(cancellation, streamCancellation);

        CollectionAssert.AreEqual(
            new[] { "Login", "RegisterAccount", "GetTopPlayers", "Connect", "Logout" },
            report.Calls.Select(call => call.MethodName).ToArray());
    }

    [TestMethod]
    [DataRow("Login")]
    [DataRow("RegisterAccount")]
    [DataRow("GetTopPlayers")]
    [DataRow("Logout")]
    public async Task RpcAdapters_UnaryCalls_ApplyRequestTimeoutDeadlineAsync(string methodName)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        using CancellationTokenSource streamCancellation = new CancellationTokenSource();
        AdapterCallReport report = await RecordAdapterCallsAsync(cancellation, streamCancellation);
        RecordedGrpcCall call = report.Calls.Single(item => item.MethodName == methodName);

        Assert.IsTrue(
            call.Options.Deadline >= report.EarliestDeadline
                && call.Options.Deadline <= report.LatestDeadline);
    }

    [TestMethod]
    [DataRow("Login")]
    [DataRow("RegisterAccount")]
    [DataRow("GetTopPlayers")]
    [DataRow("Logout")]
    public async Task RpcAdapters_UnaryCalls_PropagateCancellationTokenAsync(string methodName)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        using CancellationTokenSource streamCancellation = new CancellationTokenSource();
        AdapterCallReport report = await RecordAdapterCallsAsync(cancellation, streamCancellation);
        RecordedGrpcCall call = report.Calls.Single(item => item.MethodName == methodName);

        Assert.AreEqual(cancellation.Token, call.Options.CancellationToken);
    }

    [TestMethod]
    public async Task RpcAdapters_StreamingCall_DoesNotApplyDeadlineAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        using CancellationTokenSource streamCancellation = new CancellationTokenSource();
        AdapterCallReport report = await RecordAdapterCallsAsync(cancellation, streamCancellation);
        RecordedGrpcCall streamCall = report.Calls.Single(call => call.MethodName == "Connect");

        Assert.IsNull(streamCall.Options.Deadline);
    }

    [TestMethod]
    public async Task RpcAdapters_StreamingCall_PropagatesStreamCancellationTokenAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        using CancellationTokenSource streamCancellation = new CancellationTokenSource();
        AdapterCallReport report = await RecordAdapterCallsAsync(cancellation, streamCancellation);
        RecordedGrpcCall streamCall = report.Calls.Single(call => call.MethodName == "Connect");

        Assert.AreEqual(streamCancellation.Token, streamCall.Options.CancellationToken);
    }

    [TestMethod]
    [DataRow(StatusCode.Cancelled, true, true)]
    [DataRow(StatusCode.Cancelled, false, false)]
    [DataRow(StatusCode.Unavailable, true, false)]
    [DataRow(StatusCode.DeadlineExceeded, false, false)]
    public void IsRequestedCancellation_RpcStatus_RequiresOwnerCancellation(
        StatusCode statusCode,
        bool cancelOwner,
        bool expected)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        if (cancelOwner)
        {
            cancellation.Cancel();
        }
        RpcException exception = new RpcException(new Status(statusCode, "Test failure"));

        bool actual = GrpcCallPolicy.IsRequestedCancellation(exception, cancellation.Token);

        Assert.AreEqual(expected, actual);
    }

    private static RpcException CreateSuspensionException()
    {
        Metadata trailers = new Metadata
        {
            { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.AccountSuspended }
        };
        return new RpcException(
            new Status(StatusCode.PermissionDenied, "The account is suspended."),
            trailers);
    }

    private static async Task<ClientRequestException?> CaptureClientFailureAsync(
        RpcException transport)
    {
        try
        {
            await GrpcCallPolicy.ExecuteAsync(() => Task.FromException<int>(transport));
            return null;
        }
        catch (ClientRequestException exception)
        {
            return exception;
        }
    }

    private static async Task<AdapterCallReport> RecordAdapterCallsAsync(
        CancellationTokenSource cancellation,
        CancellationTokenSource streamCancellation)
    {
        using GrpcClientConnection connection = new GrpcClientConnection(
            new Uri(TestServerAddress));
        RecordingInterceptor recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        GrpcAuthenticationClient authentication = new GrpcAuthenticationClient(invoker);
        GrpcRegistrationClient registration = new GrpcRegistrationClient(invoker);
        GrpcLeaderboardClient leaderboard = new GrpcLeaderboardClient(invoker);
        GrpcSessionClient session = new GrpcSessionClient("test-token", invoker);
        DateTime earliestDeadline = DateTime.UtcNow.AddSeconds(
            GrpcCallPolicy.RequestTimeoutSeconds);

        await authentication.LoginAsync("player", "password", cancellation.Token);
        await registration.RegisterAccountAsync(new RegistrationDraft(), cancellation.Token);
        await leaderboard.GetTopPlayersAsync(LeaderboardLimit, cancellation.Token);
        SessionRealtimeCallbacks callbacks = new SessionRealtimeCallbacks(
            _ => { },
            _ => streamCancellation.Cancel(),
            _ => streamCancellation.Cancel());
        await session.RunRealtimeAsync(callbacks, streamCancellation.Token);
        await session.LogoutAsync(cancellation.Token);
        DateTime latestDeadline = DateTime.UtcNow.AddSeconds(
            GrpcCallPolicy.RequestTimeoutSeconds);

        return new AdapterCallReport(recorder.Calls, earliestDeadline, latestDeadline);
    }

    private sealed record AdapterCallReport(
        IReadOnlyList<RecordedGrpcCall> Calls,
        DateTime EarliestDeadline,
        DateTime LatestDeadline);
}