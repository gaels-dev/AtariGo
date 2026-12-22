using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Features.Social.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Features.Sessions.Transport;

namespace AtariGo.Server.Tests.Features.Sessions.Transport;

[TestClass]
[TestCategory("Unit")]
public sealed class SessionGrpcServiceTests
{
    [TestMethod]
    public async Task Connect_CancelledWhileWritingSnapshot_ClearsConnectionAsync()
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();
        using var registry = new SessionConnectionRegistry();
        using var mutations = new FriendMutationCoordinator();
        var call = new SessionTestCall(nameof(SessionGrpcService.Connect), cancellation);
        var sessions = new SessionServiceStub();
        var service = new SessionGrpcService(sessions, registry,
            NullLogger<SessionGrpcService>.Instance, mutations);

        // Act
        Task connection = service.Connect(call, call, call);

        // Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() => connection);
        Assert.IsNotNull(call.WrittenEvent?.FriendPresenceSnapshot);
        Assert.AreEqual(SessionServiceStub.SessionId, sessions.ClosedSessionId);
        Assert.IsFalse(registry.IsSessionConnected(SessionServiceStub.SessionId));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SessionOperation_DatabaseFailure_ReturnsUnavailableAsync(bool logout)
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();
        using var registry = new SessionConnectionRegistry();
        using var mutations = new FriendMutationCoordinator();
        string method = logout
            ? nameof(SessionGrpcService.Logout)
            : nameof(SessionGrpcService.Connect);
        var call = new SessionTestCall(method, cancellation);
        var sessions = new SessionServiceStub(new DbUpdateException("Simulated database failure."));
        var service = new SessionGrpcService(sessions, registry,
            NullLogger<SessionGrpcService>.Instance, mutations);

        // Act
        Task request = logout
            ? service.Logout(new LogoutRequest(), call)
            : service.Connect(call, call, call);

        // Assert
        RpcException error = await Assert.ThrowsAsync<RpcException>(() => request);
        Assert.AreEqual(StatusCode.Unavailable, error.StatusCode);
        Assert.AreEqual(DatabaseConnectionSettings.OperationFailureMessage, error.Status.Detail);
        Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
            error.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }
}
