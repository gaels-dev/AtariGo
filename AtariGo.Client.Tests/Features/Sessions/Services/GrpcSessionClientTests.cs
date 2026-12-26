using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Tests.Shared.Services.Transport;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Client.Features.Sessions.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Sessions.Services
{
    [TestClass]
    [TestCategory("Unit")]
    public sealed class GrpcSessionClientTests
    {
        private const int TestCompletionSeconds = 5;

        [TestMethod]
        public async Task RunRealtimeAsync_RevokedCredential_ReportsReasonAndDoesNotRetryAsync()
        {
            // Arrange
            using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
            var recorder = new RecordingInterceptor
            {
                StreamFailure = new RpcException(new Status(StatusCode.Unauthenticated,
                    "Revoked."), new Metadata
                    {
                        { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.CredentialRevoked }
                    })
            };
            var session = new GrpcSessionClient("revoked-token",
                connection.CallInvoker.Intercept(recorder));
            ClientFailureReason? reported = null;
            var callbacks = new SessionRealtimeCallbacks(_ => { }, _ => { },
                reason => reported = reason);

            // Act
            await session.RunRealtimeAsync(callbacks, CancellationToken.None)
                .WaitAsync(TimeSpan.FromSeconds(TestCompletionSeconds));

            // Assert
            Assert.AreEqual(ClientFailureReason.CredentialRevoked, reported);
            Assert.AreEqual(1, recorder.Calls.Count);
        }

        [TestMethod]
        public async Task RunRealtimeAsync_AuthenticatedSession_UsesTokenOnStreamAsync()
        {
            // Arrange
            using var connection = new GrpcClientConnection(
                new Uri("https://localhost:7061"));
            var recorder = new RecordingInterceptor();
            CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
            var session = new GrpcSessionClient("session-token", invoker);
            using var cancellation = new CancellationTokenSource();
            var callbacks = new SessionRealtimeCallbacks(
                _ => { },
                _ => cancellation.Cancel(),
                _ => cancellation.Cancel());

            // Act
            await session.RunRealtimeAsync(callbacks, cancellation.Token)
                .WaitAsync(TimeSpan.FromSeconds(TestCompletionSeconds));

            // Assert
            RecordedGrpcCall call = recorder.Calls.Single();
            Assert.AreEqual("Connect", call.MethodName);
            Assert.AreEqual(
                "Bearer session-token",
                call.Headers.GetValue("authorization"));
        }

        [TestMethod]
        public async Task LogoutAsync_TwoSessions_PreservesEachTokenAsync()
        {
            // Arrange
            using var connection = new GrpcClientConnection(
                new Uri("https://localhost:7061"));
            var recorder = new RecordingInterceptor();
            CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
            var firstSession = new GrpcSessionClient("first-token", invoker);
            var secondSession = new GrpcSessionClient("second-token", invoker);

            // Act
            await firstSession.LogoutAsync();
            await secondSession.LogoutAsync();

            // Assert
            CollectionAssert.AreEqual(
                new[] { "Logout", "Logout" },
                recorder.Calls.Select(call => call.MethodName).ToArray());
            CollectionAssert.AreEqual(
                new[] { "Bearer first-token", "Bearer second-token" },
                recorder.Calls.Select(call =>
                    call.Headers.GetValue("authorization") ?? string.Empty).ToArray());
        }
    }
}
