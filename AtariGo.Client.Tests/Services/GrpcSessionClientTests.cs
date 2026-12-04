using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Services.Transport;
using AtariGo.Client.Services.Sessions;
using AtariGo.Client.Models;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services
{
    [TestClass]
    [TestCategory("Unit")]
    public sealed class GrpcSessionClientTests
    {
        private const int TestCompletionSeconds = 5;

        [TestMethod]
        [DataRow("MatchesReported")]
        [DataRow("MatchesRecorderCallsCount")]
        public async Task RunRealtimeAsync_RevokedCredential_MatchesExpectedValuesAsync(
            string observationName)
        {
            using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
            var recorder = new RecordingInterceptor
            {
                StreamFailure = new RpcException(
                    new Status(StatusCode.Unauthenticated, "Revoked."),
                    new Metadata {
                        { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.CredentialRevoked } })
            };
            var session = new GrpcSessionClient(
                "revoked-token",
                connection.CallInvoker.Intercept(recorder));
            ClientFailureReason? reported = null;
            var callbacks = new SessionRealtimeCallbacks(_ =>
            {
            }, _ =>
            {
            }, reason => reported = reason);
            await session.RunRealtimeAsync(callbacks, CancellationToken.None).WaitAsync(
                TimeSpan.FromSeconds(TestCompletionSeconds));
            (object? expectedObservation, object? actualObservation) = observationName switch
            {
                "MatchesReported" => (
                    (object? )(global::AtariGo.Client.Models.ClientFailureReason? )(ClientFailureReason.CredentialRevoked),
                    (object? )(reported)),
                "MatchesRecorderCallsCount" => ((object? )(1), (object? )(recorder.Calls.Count)),
                _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
            Assert.AreEqual(expectedObservation, actualObservation);
        }


        [TestMethod]
        [DataRow("MatchesCallMethodName")]
        [DataRow("MatchesCallHeadersGetValueAuthorization")]
        public async Task RunRealtimeAsync_AuthenticatedSession_MatchesExpectedValuesAsync(
            string observationName)
        {
            using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
            var recorder = new RecordingInterceptor();
            CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
            var session = new GrpcSessionClient("session-token", invoker);
            using var cancellation = new CancellationTokenSource();
            var callbacks = new SessionRealtimeCallbacks(_ =>
            {
            }, _ => cancellation.Cancel(), _ => cancellation.Cancel());
            await session.RunRealtimeAsync(callbacks, cancellation.Token).WaitAsync(
                TimeSpan.FromSeconds(TestCompletionSeconds));
            RecordedGrpcCall call = recorder.Calls.Single();
            (object? expectedObservation, object? actualObservation) = observationName switch
            {
                "MatchesCallMethodName" => ((object? )("Connect"), (object? )(call.MethodName)),
                "MatchesCallHeadersGetValueAuthorization" => (
                    (object? )("Bearer session-token"),
                    (object? )(call.Headers.GetValue("authorization"))),
                _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
            Assert.AreEqual(expectedObservation, actualObservation);
        }


        [TestMethod]
        [DataRow("MatchesCallCallMethodNameToArray")]
        [DataRow("MatchesGetValueAuthorizationEmptyToArray")]
        public async Task LogoutAsync_TwoSessions_MatchesExpectedValuesAsync(string observationName)
        {
            var observations = new Dictionary<string, (global::System.Collections.ICollection? Value0, global::System.Collections.ICollection? Value1)>(
                );
            using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
            var recorder = new RecordingInterceptor();
            CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
            var firstSession = new GrpcSessionClient("first-token", invoker);
            var secondSession = new GrpcSessionClient("second-token", invoker);
            await firstSession.LogoutAsync();
            await secondSession.LogoutAsync();
            observations["MatchesCallCallMethodNameToArray"] = (
                (new[] { "Logout", "Logout" }).Cast<object?>().ToArray(),
                (recorder.Calls.Select(
                    call => call.MethodName).ToArray()).Cast<object?>().ToArray());
            observations["MatchesGetValueAuthorizationEmptyToArray"] = (
                (new[] { "Bearer first-token", "Bearer second-token" }).Cast<object?>().ToArray(),
                (recorder.Calls.Select(
                    call => call.Headers.GetValue(
                        "authorization") ?? string.Empty).ToArray()).Cast<object?>().ToArray());
            (
                global::System.Collections.ICollection? expectedObservation,
                global::System.Collections.ICollection? actualObservation) = observations[observationName];
            CollectionAssert.AreEqual(expectedObservation, actualObservation);
        }
    }
}