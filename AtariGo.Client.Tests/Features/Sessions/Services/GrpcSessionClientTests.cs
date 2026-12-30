using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Features.Sessions.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Client.Tests.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Sessions.Services
{
    [TestClass]
    [TestCategory("Unit")]
    public sealed class GrpcSessionClientTests
    {
        private const int TestCompletionSeconds = 5;

        [TestMethod]
        public async Task RunRealtimeAsync_RevokedCredential_ReportsRevokedCredentialAsync()
        {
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

            await session.RunRealtimeAsync(callbacks, CancellationToken.None)
                .WaitAsync(TimeSpan.FromSeconds(TestCompletionSeconds));

            Assert.AreEqual(ClientFailureReason.CredentialRevoked, reported);
        }

        [TestMethod]
        public async Task RunRealtimeAsync_RevokedCredential_DoesNotRetryAsync()
        {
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

            await session.RunRealtimeAsync(callbacks, CancellationToken.None)
                .WaitAsync(TimeSpan.FromSeconds(TestCompletionSeconds));

            Assert.AreEqual(1, recorder.Calls.Count);
        }

        [TestMethod]
        public async Task RunRealtimeAsync_AuthenticatedSession_UsesConnectEndpointAsync()
        {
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

            await session.RunRealtimeAsync(callbacks, cancellation.Token)
                .WaitAsync(TimeSpan.FromSeconds(TestCompletionSeconds));

            RecordedGrpcCall call = recorder.Calls.Single();
            Assert.AreEqual("Connect", call.MethodName);
        }

        [TestMethod]
        public async Task RunRealtimeAsync_AuthenticatedSession_SendsSessionTokenAsync()
        {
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

            await session.RunRealtimeAsync(callbacks, cancellation.Token)
                .WaitAsync(TimeSpan.FromSeconds(TestCompletionSeconds));

            RecordedGrpcCall call = recorder.Calls.Single();

            Assert.AreEqual(
                "Bearer session-token",
                call.Headers.GetValue("authorization"));
        }

        [TestMethod]
        public async Task LogoutAsync_TwoSessions_UsesLogoutForBothSessionsAsync()
        {
            using var connection = new GrpcClientConnection(
                new Uri("https://localhost:7061"));
            var recorder = new RecordingInterceptor();
            CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
            var firstSession = new GrpcSessionClient("first-token", invoker);
            var secondSession = new GrpcSessionClient("second-token", invoker);

            await firstSession.LogoutAsync();
            await secondSession.LogoutAsync();

            CollectionAssert.AreEqual(
                new[] { "Logout", "Logout" },
                recorder.Calls.Select(call => call.MethodName).ToArray());
        }

        [TestMethod]
        public async Task LogoutAsync_TwoSessions_PreservesTokensAsync()
        {
            using var connection = new GrpcClientConnection(
                new Uri("https://localhost:7061"));
            var recorder = new RecordingInterceptor();
            CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
            var firstSession = new GrpcSessionClient("first-token", invoker);
            var secondSession = new GrpcSessionClient("second-token", invoker);

            await firstSession.LogoutAsync();
            await secondSession.LogoutAsync();

            CollectionAssert.AreEqual(
                new[] { "Bearer first-token", "Bearer second-token" },
                recorder.Calls.Select(call =>
                    call.Headers.GetValue("authorization") ?? string.Empty).ToArray());
        }
    }
}
