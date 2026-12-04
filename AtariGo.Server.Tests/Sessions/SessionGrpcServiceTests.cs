using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Grpc.Core;
using AtariGo.Contracts;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Application.Social;
using AtariGo.Server.Configuration;
using AtariGo.Server.Services.Sessions;

namespace AtariGo.Server.Tests.Sessions;
[TestClass]
[TestCategory("Unit")]
public sealed class SessionGrpcServiceTests
{
    [TestMethod]
    public async Task Connect_CancelledWhileWritingSnapshot_ThrowsAsyncConnectionAsync()
    {
        using var cancellation = new CancellationTokenSource();
        using var registry = new SessionConnectionRegistry();
        using var mutations = new FriendMutationCoordinator();
        var call = new SessionTestCall(nameof(SessionGrpcService.Connect), cancellation);
        var sessions = new SessionServiceStub();
        var service = new SessionGrpcService(
            sessions,
            registry,
            NullLogger<SessionGrpcService>.Instance,
            mutations);
        Task connection = service.Connect(call, call, call);
        await Assert.ThrowsAsync<OperationCanceledException>(() => connection);
        _ = registry.IsSessionConnected(SessionServiceStub.SessionId);
    }


    [TestMethod]
    public async Task
        Connect_CancelledWhileWritingSnapshot_HasCallWrittenEventFriendPresenceSnapshotAsync()
    {
        using var cancellation = new CancellationTokenSource();
        using var registry = new SessionConnectionRegistry();
        using var mutations = new FriendMutationCoordinator();
        var call = new SessionTestCall(nameof(SessionGrpcService.Connect), cancellation);
        var sessions = new SessionServiceStub();
        var service = new SessionGrpcService(
            sessions,
            registry,
            NullLogger<SessionGrpcService>.Instance,
            mutations);
        Task connection = service.Connect(call, call, call);
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(() => connection);
        Assert.IsNotNull(call.WrittenEvent?.FriendPresenceSnapshot);
        _ = registry.IsSessionConnected(SessionServiceStub.SessionId);
    }


    [TestMethod]
    public async Task Connect_CancelledWhileWritingSnapshot_MatchesSessionsClosedSessionIdAsync()
    {
        using var cancellation = new CancellationTokenSource();
        using var registry = new SessionConnectionRegistry();
        using var mutations = new FriendMutationCoordinator();
        var call = new SessionTestCall(nameof(SessionGrpcService.Connect), cancellation);
        var sessions = new SessionServiceStub();
        var service = new SessionGrpcService(
            sessions,
            registry,
            NullLogger<SessionGrpcService>.Instance,
            mutations);
        Task connection = service.Connect(call, call, call);
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(() => connection);
        Assert.AreEqual(SessionServiceStub.SessionId, sessions.ClosedSessionId);
        _ = registry.IsSessionConnected(SessionServiceStub.SessionId);
    }


    [TestMethod]
    public async Task
        Connect_CancelledWhileWritingSnapshot_RejectsRegistryIsSessionConnectedSessionServiceStubSessionIdAsync()
    {
        using var cancellation = new CancellationTokenSource();
        using var registry = new SessionConnectionRegistry();
        using var mutations = new FriendMutationCoordinator();
        var call = new SessionTestCall(nameof(SessionGrpcService.Connect), cancellation);
        var sessions = new SessionServiceStub();
        var service = new SessionGrpcService(
            sessions,
            registry,
            NullLogger<SessionGrpcService>.Instance,
            mutations);
        Task connection = service.Connect(call, call, call);
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(() => connection);
        Assert.IsFalse(registry.IsSessionConnected(SessionServiceStub.SessionId));
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SessionOperation_DatabaseFailure_ThrowsAsyncRequestAsync(bool logout)
    {
        using var cancellation = new CancellationTokenSource();
        using var registry = new SessionConnectionRegistry();
        using var mutations = new FriendMutationCoordinator();
        string method = logout ? nameof(SessionGrpcService.Logout) : nameof(
            SessionGrpcService.Connect);
        var call = new SessionTestCall(method, cancellation);
        var sessions = new SessionServiceStub(new DbUpdateException("Simulated database failure."));
        var service = new SessionGrpcService(
            sessions,
            registry,
            NullLogger<SessionGrpcService>.Instance,
            mutations);
        Task request = logout ? service.Logout(
            new LogoutRequest(),
            call) : service.Connect(call, call, call);
        RpcException error = await Assert.ThrowsAsync<RpcException>(() => request);
    }


    [TestMethod]
    [DataRow(false, "MatchesErrorStatusCode")]
    [DataRow(true, "MatchesErrorStatusCode")]
    [DataRow(false, "MatchesErrorStatusDetail")]
    [DataRow(true, "MatchesErrorStatusDetail")]
    [DataRow(false, "MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow(true, "MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    public async Task SessionOperation_DatabaseFailure_MatchesExpectedValuesAsync(
        bool logout,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var cancellation = new CancellationTokenSource();
        using var registry = new SessionConnectionRegistry();
        using var mutations = new FriendMutationCoordinator();
        string method = logout ? nameof(SessionGrpcService.Logout) : nameof(
            SessionGrpcService.Connect);
        var call = new SessionTestCall(method, cancellation);
        var sessions = new SessionServiceStub(new DbUpdateException("Simulated database failure."));
        var service = new SessionGrpcService(
            sessions,
            registry,
            NullLogger<SessionGrpcService>.Instance,
            mutations);
        Task request = logout ? service.Logout(
            new LogoutRequest(),
            call) : service.Connect(call, call, call);
        RpcException error = await ExceptionRecorder.RecordAsync<RpcException>(() => request);
        observations["MatchesErrorStatusCode"] = (
            (object? )(StatusCode.Unavailable),
            (object? )(error.StatusCode));
        observations["MatchesErrorStatusDetail"] = (
            (object? )(DatabaseConnectionSettings.OperationFailureMessage),
            (object? )(error.Status.Detail));
        observations["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"] = (
            (object? )(GrpcFailureCodes.ServerUnavailable),
            (object? )(error.Trailers.GetValue(GrpcFailureCodes.TrailerKey)));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }
}