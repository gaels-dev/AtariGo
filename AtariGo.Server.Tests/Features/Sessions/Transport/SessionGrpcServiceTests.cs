using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Features.Sessions.Transport;
using AtariGo.Server.Features.Social.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Sessions.Transport;

[TestClass]
[TestCategory("Unit")]
public sealed class SessionGrpcServiceTests
{
    [TestMethod]
    public async Task Connect_SnapshotWriteCancelled_PropagatesCancellationAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        SessionTestCall call = new SessionTestCall(
            nameof(SessionGrpcService.Connect), cancellation);
        SessionGrpcService service = CreateService(new SessionServiceStub(), registry, mutations);

        Task connection = service.Connect(call, call, call);

        await Assert.ThrowsAsync<OperationCanceledException>(() => connection);
    }

    [TestMethod]
    public async Task Connect_SnapshotWriteCancelled_AttemptsPresenceSnapshotAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        SessionTestCall call = new SessionTestCall(
            nameof(SessionGrpcService.Connect), cancellation);
        SessionGrpcService service = CreateService(new SessionServiceStub(), registry, mutations);

        await TestExceptionCapture.CaptureAsync<OperationCanceledException>(() =>
            service.Connect(call, call, call));

        Assert.IsNotNull(call.WrittenEvent?.FriendPresenceSnapshot);
    }

    [TestMethod]
    public async Task Connect_SnapshotWriteCancelled_ClosesSessionAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        SessionTestCall call = new SessionTestCall(
            nameof(SessionGrpcService.Connect), cancellation);
        SessionServiceStub sessions = new SessionServiceStub();
        SessionGrpcService service = CreateService(sessions, registry, mutations);

        await TestExceptionCapture.CaptureAsync<OperationCanceledException>(() =>
            service.Connect(call, call, call));

        Assert.AreEqual(SessionServiceStub.SessionId, sessions.ClosedSessionId);
    }

    [TestMethod]
    public async Task Connect_SnapshotWriteCancelled_RemovesConnectionAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        SessionTestCall call = new SessionTestCall(
            nameof(SessionGrpcService.Connect), cancellation);
        SessionGrpcService service = CreateService(new SessionServiceStub(), registry, mutations);

        await TestExceptionCapture.CaptureAsync<OperationCanceledException>(() =>
            service.Connect(call, call, call));

        Assert.IsFalse(registry.IsSessionConnected(SessionServiceStub.SessionId));
    }

    [TestMethod]
    [DataRow(nameof(SessionGrpcService.Connect))]
    [DataRow(nameof(SessionGrpcService.Logout))]
    public async Task SessionOperation_DatabaseFailure_ReturnsUnavailableAsync(string operation)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        SessionTestCall call = new SessionTestCall(operation, cancellation);
        SessionServiceStub sessions = new SessionServiceStub(
            new DbUpdateException("Simulated database failure."));
        SessionGrpcService service = CreateService(sessions, registry, mutations);

        RpcException? error = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            InvokeAsync(service, call, operation));

        Assert.AreEqual(StatusCode.Unavailable, error?.StatusCode);
    }

    [TestMethod]
    [DataRow(nameof(SessionGrpcService.Connect))]
    [DataRow(nameof(SessionGrpcService.Logout))]
    public async Task SessionOperation_DatabaseFailure_ReturnsSafeMessageAsync(string operation)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        SessionTestCall call = new SessionTestCall(operation, cancellation);
        SessionServiceStub sessions = new SessionServiceStub(
            new DbUpdateException("Simulated database failure."));
        SessionGrpcService service = CreateService(sessions, registry, mutations);

        RpcException? error = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            InvokeAsync(service, call, operation));

        Assert.AreEqual(DatabaseConnectionSettings.OperationFailureMessage, error?.Status.Detail);
    }

    [TestMethod]
    [DataRow(nameof(SessionGrpcService.Connect))]
    [DataRow(nameof(SessionGrpcService.Logout))]
    public async Task SessionOperation_DatabaseFailure_ReturnsFailureCodeAsync(string operation)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        using SessionConnectionRegistry registry = new SessionConnectionRegistry();
        using FriendMutationCoordinator mutations = new FriendMutationCoordinator();
        SessionTestCall call = new SessionTestCall(operation, cancellation);
        SessionServiceStub sessions = new SessionServiceStub(
            new DbUpdateException("Simulated database failure."));
        SessionGrpcService service = CreateService(sessions, registry, mutations);

        RpcException? error = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            InvokeAsync(service, call, operation));

        Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
            error?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    private static SessionGrpcService CreateService(ISessionService sessions,
        SessionConnectionRegistry registry, FriendMutationCoordinator mutations)
    {
        return new SessionGrpcService(sessions, registry,
            NullLogger<SessionGrpcService>.Instance, mutations);
    }

    private static Task InvokeAsync(
        SessionGrpcService service, SessionTestCall call, string operation)
    {
        return operation switch
        {
            nameof(SessionGrpcService.Connect) => service.Connect(call, call, call),
            nameof(SessionGrpcService.Logout) => service.Logout(new LogoutRequest(), call),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
    }
}
