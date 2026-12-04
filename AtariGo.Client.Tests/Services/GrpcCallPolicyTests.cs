using Grpc.Core;
using Grpc.Core.Interceptors;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Leaderboard;
using AtariGo.Client.Services.Authentication;
using AtariGo.Client.Services.Sessions;
using AtariGo.Client.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services
{
    [TestClass]
    [TestCategory("Unit")]
    public sealed class GrpcCallPolicyTests
    {
        private const int LeaderboardLimit = 10;

        [TestMethod]
        [DataRow(StatusCode.Unauthenticated, ClientFailureReason.SessionExpired)]
        [DataRow(StatusCode.Unavailable, ClientFailureReason.Unavailable)]
        [DataRow(StatusCode.NotFound, ClientFailureReason.NotFound)]
        public async Task
            ExecuteAsync_TransportFailure_ThrowsExactlyAsyncTaskFromExceptionIntTransportAsync(
            StatusCode status,
            ClientFailureReason expected)
        {
            var transport = new RpcException(new Status(status, "BusinessCode"));
            ClientRequestException failure = await Assert.ThrowsExactlyAsync<ClientRequestException>(
                () => GrpcCallPolicy.ExecuteAsync(() => Task.FromException<int>(transport)));
        }


        [TestMethod]
        [DataRow(
            StatusCode.Unauthenticated,
            ClientFailureReason.SessionExpired,
            "MatchesFailureReason")]
        [DataRow(StatusCode.Unavailable, ClientFailureReason.Unavailable, "MatchesFailureReason")]
        [DataRow(StatusCode.NotFound, ClientFailureReason.NotFound, "MatchesFailureReason")]
        [DataRow(
            StatusCode.Unauthenticated,
            ClientFailureReason.SessionExpired,
            "MatchesFailureErrorCode")]
        [DataRow(
            StatusCode.Unavailable,
            ClientFailureReason.Unavailable,
            "MatchesFailureErrorCode")]
        [DataRow(StatusCode.NotFound, ClientFailureReason.NotFound, "MatchesFailureErrorCode")]
        public async Task ExecuteAsync_TransportFailure_MatchesExpectedValuesAsync(
            StatusCode status,
            ClientFailureReason expected,
            string observationName)
        {
            var observations = new Dictionary<string, (object? Value0, object? Value1)>();
            var transport = new RpcException(new Status(status, "BusinessCode"));
            ClientRequestException failure = await ExceptionRecorder.RecordAsync<ClientRequestException>(
                () => GrpcCallPolicy.ExecuteAsync(() => Task.FromException<int>(transport)));
            observations["MatchesFailureReason"] = (
                (object? )(expected),
                (object? )(failure.Reason));
            observations["MatchesFailureErrorCode"] = (
                (object? )("BusinessCode"),
                (object? )(failure.ErrorCode));
            (
                object? expectedObservation,
                object? actualObservation) = observations[observationName];
            Assert.AreEqual(expectedObservation, actualObservation);
        }


        [TestMethod]
        [DataRow(StatusCode.Unauthenticated, ClientFailureReason.SessionExpired)]
        [DataRow(StatusCode.Unavailable, ClientFailureReason.Unavailable)]
        [DataRow(StatusCode.NotFound, ClientFailureReason.NotFound)]
        public async Task ExecuteAsync_TransportFailure_KeepsFailureInnerExceptionAsync(
            StatusCode status,
            ClientFailureReason expected)
        {
            var transport = new RpcException(new Status(status, "BusinessCode"));
            ClientRequestException failure = await ExceptionRecorder.RecordAsync<ClientRequestException>(
                () => GrpcCallPolicy.ExecuteAsync(() => Task.FromException<int>(transport)));
            Assert.AreSame(transport, failure.InnerException);
        }


        [TestMethod]
        [DataRow(StatusCode.Unauthenticated, ClientFailureReason.SessionExpired)]
        [DataRow(StatusCode.Unavailable, ClientFailureReason.Unavailable)]
        [DataRow(StatusCode.NotFound, ClientFailureReason.NotFound)]
        public async Task
            ExecuteAsync_TransportFailure_RejectsMessageContainsBusinessCodeStringComparisonAsync(
            StatusCode status,
            ClientFailureReason expected)
        {
            var transport = new RpcException(new Status(status, "BusinessCode"));
            ClientRequestException failure = await ExceptionRecorder.RecordAsync<ClientRequestException>(
                () => GrpcCallPolicy.ExecuteAsync(() => Task.FromException<int>(transport)));
            Assert.IsFalse(failure.Message.Contains("BusinessCode", StringComparison.Ordinal));
        }


        [TestMethod]
        public async Task
            ExecuteAsync_SuspensionTrailer_ThrowsExactlyAsyncTaskFromExceptionIntTransportAsync()
        {
            var trailers = new Metadata
            {
                {
                    GrpcFailureCodes.TrailerKey,
                    GrpcFailureCodes.AccountSuspended
                }
            };
            var transport = new RpcException(
                new Status(StatusCode.PermissionDenied, "The account is suspended."),
                trailers);
            ClientRequestException failure = await Assert.ThrowsExactlyAsync<ClientRequestException>(
                () => GrpcCallPolicy.ExecuteAsync(() => Task.FromException<int>(transport)));
        }


        [TestMethod]
        [DataRow("MatchesFailureReason")]
        [DataRow("MatchesFailureErrorCode")]
        public async Task ExecuteAsync_SuspensionTrailer_MatchesExpectedValuesAsync(
            string observationName)
        {
            var observations = new Dictionary<string, (object? Value0, object? Value1)>();
            var trailers = new Metadata
            {
                {
                    GrpcFailureCodes.TrailerKey,
                    GrpcFailureCodes.AccountSuspended
                }
            };
            var transport = new RpcException(
                new Status(StatusCode.PermissionDenied, "The account is suspended."),
                trailers);
            ClientRequestException failure = await ExceptionRecorder.RecordAsync<ClientRequestException>(
                () => GrpcCallPolicy.ExecuteAsync(() => Task.FromException<int>(transport)));
            observations["MatchesFailureReason"] = (
                (object? )(ClientFailureReason.PermissionDenied),
                (object? )(failure.Reason));
            observations["MatchesFailureErrorCode"] = (
                (object? )(GrpcFailureCodes.AccountSuspended),
                (object? )(failure.ErrorCode));
            (
                object? expectedObservation,
                object? actualObservation) = observations[observationName];
            Assert.AreEqual(expectedObservation, actualObservation);
        }


        [TestMethod]
        public async Task ExecuteAsync_SuspensionTrailer_KeepsFailureInnerExceptionAsync()
        {
            var trailers = new Metadata
            {
                {
                    GrpcFailureCodes.TrailerKey,
                    GrpcFailureCodes.AccountSuspended
                }
            };
            var transport = new RpcException(
                new Status(StatusCode.PermissionDenied, "The account is suspended."),
                trailers);
            ClientRequestException failure = await ExceptionRecorder.RecordAsync<ClientRequestException>(
                () => GrpcCallPolicy.ExecuteAsync(() => Task.FromException<int>(transport)));
            Assert.AreSame(transport, failure.InnerException);
        }


        [TestMethod]
        public async Task RpcAdapters_UnaryAndStreamingCalls_MatchesCallCallMethodNameToArrayAsync()
        {
            using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
            using var cancellation = new CancellationTokenSource();
            using var streamCancellation = new CancellationTokenSource();
            var recorder = new RecordingInterceptor();
            CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
            var authentication = new GrpcAuthenticationClient(invoker);
            var registration = new GrpcRegistrationClient(invoker);
            var leaderboard = new GrpcLeaderboardClient(invoker);
            var session = new GrpcSessionClient("test-token", invoker);
            DateTime earliestDeadline = DateTime.UtcNow.AddSeconds(
                GrpcCallPolicy.RequestTimeoutSeconds);
            await authentication.LoginAsync("player", "password", cancellation.Token);
            await registration.RegisterAccountAsync(new RegistrationDraft(), cancellation.Token);
            await leaderboard.GetTopPlayersAsync(LeaderboardLimit, cancellation.Token);
            var callbacks = new SessionRealtimeCallbacks(_ =>
            {
            }, _ => streamCancellation.Cancel(), _ => streamCancellation.Cancel());
            await session.RunRealtimeAsync(callbacks, streamCancellation.Token);
            await session.LogoutAsync(cancellation.Token);
            DateTime latestDeadline = DateTime.UtcNow.AddSeconds(
                GrpcCallPolicy.RequestTimeoutSeconds);
            CollectionAssert.AreEqual(
                new[] { "Login", "RegisterAccount", "GetTopPlayers", "Connect", "Logout" },
                recorder.Calls.Select(call => call.MethodName).ToArray());
            foreach (RecordedGrpcCall call in recorder.Calls.Where(
                call => call.MethodName != "Connect"))
            {
            }

            RecordedGrpcCall streamCall = recorder.Calls.Single(
                call => call.MethodName == "Connect");
        }


        [TestMethod]
        [DataRow("AcceptsCallOptionsDeadlineEarliestDeadline")]
        [DataRow("AcceptsCallOptionsDeadlineLatestDeadline")]
        public async Task RpcAdapters_UnaryAndStreamingCalls_AcceptsExpectedConditionsAsync(
            string observationName)
        {
            var observations = new Dictionary<string, List<bool?>>
            {
                ["AcceptsCallOptionsDeadlineEarliestDeadline"] = new List<bool?>(),
                ["AcceptsCallOptionsDeadlineLatestDeadline"] = new List<bool?>()
            };
            using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
            using var cancellation = new CancellationTokenSource();
            using var streamCancellation = new CancellationTokenSource();
            var recorder = new RecordingInterceptor();
            CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
            var authentication = new GrpcAuthenticationClient(invoker);
            var registration = new GrpcRegistrationClient(invoker);
            var leaderboard = new GrpcLeaderboardClient(invoker);
            var session = new GrpcSessionClient("test-token", invoker);
            DateTime earliestDeadline = DateTime.UtcNow.AddSeconds(
                GrpcCallPolicy.RequestTimeoutSeconds);
            await authentication.LoginAsync("player", "password", cancellation.Token);
            await registration.RegisterAccountAsync(new RegistrationDraft(), cancellation.Token);
            await leaderboard.GetTopPlayersAsync(LeaderboardLimit, cancellation.Token);
            var callbacks = new SessionRealtimeCallbacks(_ =>
            {
            }, _ => streamCancellation.Cancel(), _ => streamCancellation.Cancel());
            await session.RunRealtimeAsync(callbacks, streamCancellation.Token);
            await session.LogoutAsync(cancellation.Token);
            DateTime latestDeadline = DateTime.UtcNow.AddSeconds(
                GrpcCallPolicy.RequestTimeoutSeconds);
            _ = recorder.Calls.Select(call => call.MethodName).ToArray();
            foreach (RecordedGrpcCall call in recorder.Calls.Where(
                call => call.MethodName != "Connect"))
            {
                observations["AcceptsCallOptionsDeadlineEarliestDeadline"].Add(
                    call.Options.Deadline >= earliestDeadline);
                observations["AcceptsCallOptionsDeadlineLatestDeadline"].Add(
                    call.Options.Deadline <= latestDeadline);
            }

            RecordedGrpcCall streamCall = recorder.Calls.Single(
                call => call.MethodName == "Connect");
            List<bool?> actualObservation = observations[observationName];
            Assert.IsTrue(actualObservation.All(value => value == true));
        }


        [TestMethod]
        public async Task
            RpcAdapters_UnaryAndStreamingCalls_MatchesCallOptionsCancellationToken3Async()
        {
            using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
            using var cancellation = new CancellationTokenSource();
            using var streamCancellation = new CancellationTokenSource();
            var recorder = new RecordingInterceptor();
            CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
            var authentication = new GrpcAuthenticationClient(invoker);
            var registration = new GrpcRegistrationClient(invoker);
            var leaderboard = new GrpcLeaderboardClient(invoker);
            var session = new GrpcSessionClient("test-token", invoker);
            DateTime earliestDeadline = DateTime.UtcNow.AddSeconds(
                GrpcCallPolicy.RequestTimeoutSeconds);
            await authentication.LoginAsync("player", "password", cancellation.Token);
            await registration.RegisterAccountAsync(new RegistrationDraft(), cancellation.Token);
            await leaderboard.GetTopPlayersAsync(LeaderboardLimit, cancellation.Token);
            var callbacks = new SessionRealtimeCallbacks(_ =>
            {
            }, _ => streamCancellation.Cancel(), _ => streamCancellation.Cancel());
            await session.RunRealtimeAsync(callbacks, streamCancellation.Token);
            await session.LogoutAsync(cancellation.Token);
            DateTime latestDeadline = DateTime.UtcNow.AddSeconds(
                GrpcCallPolicy.RequestTimeoutSeconds);
            _ = recorder.Calls.Select(call => call.MethodName).ToArray();
            foreach (RecordedGrpcCall call in recorder.Calls.Where(
                call => call.MethodName != "Connect"))
            {
                Assert.AreEqual(cancellation.Token, call.Options.CancellationToken);
            }

            RecordedGrpcCall streamCall = recorder.Calls.Single(
                call => call.MethodName == "Connect");
        }


        [TestMethod]
        public async Task RpcAdapters_UnaryAndStreamingCalls_OmitsStreamCallOptionsDeadlineAsync()
        {
            using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
            using var cancellation = new CancellationTokenSource();
            using var streamCancellation = new CancellationTokenSource();
            var recorder = new RecordingInterceptor();
            CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
            var authentication = new GrpcAuthenticationClient(invoker);
            var registration = new GrpcRegistrationClient(invoker);
            var leaderboard = new GrpcLeaderboardClient(invoker);
            var session = new GrpcSessionClient("test-token", invoker);
            DateTime earliestDeadline = DateTime.UtcNow.AddSeconds(
                GrpcCallPolicy.RequestTimeoutSeconds);
            await authentication.LoginAsync("player", "password", cancellation.Token);
            await registration.RegisterAccountAsync(new RegistrationDraft(), cancellation.Token);
            await leaderboard.GetTopPlayersAsync(LeaderboardLimit, cancellation.Token);
            var callbacks = new SessionRealtimeCallbacks(_ =>
            {
            }, _ => streamCancellation.Cancel(), _ => streamCancellation.Cancel());
            await session.RunRealtimeAsync(callbacks, streamCancellation.Token);
            await session.LogoutAsync(cancellation.Token);
            DateTime latestDeadline = DateTime.UtcNow.AddSeconds(
                GrpcCallPolicy.RequestTimeoutSeconds);
            _ = recorder.Calls.Select(call => call.MethodName).ToArray();
            foreach (RecordedGrpcCall call in recorder.Calls.Where(
                call => call.MethodName != "Connect"))
            {
            }

            RecordedGrpcCall streamCall = recorder.Calls.Single(
                call => call.MethodName == "Connect");
            Assert.IsNull(streamCall.Options.Deadline);
        }


        [TestMethod]
        public async Task
            RpcAdapters_UnaryAndStreamingCalls_MatchesStreamCallOptionsCancellationToken5Async()
        {
            using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
            using var cancellation = new CancellationTokenSource();
            using var streamCancellation = new CancellationTokenSource();
            var recorder = new RecordingInterceptor();
            CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
            var authentication = new GrpcAuthenticationClient(invoker);
            var registration = new GrpcRegistrationClient(invoker);
            var leaderboard = new GrpcLeaderboardClient(invoker);
            var session = new GrpcSessionClient("test-token", invoker);
            DateTime earliestDeadline = DateTime.UtcNow.AddSeconds(
                GrpcCallPolicy.RequestTimeoutSeconds);
            await authentication.LoginAsync("player", "password", cancellation.Token);
            await registration.RegisterAccountAsync(new RegistrationDraft(), cancellation.Token);
            await leaderboard.GetTopPlayersAsync(LeaderboardLimit, cancellation.Token);
            var callbacks = new SessionRealtimeCallbacks(_ =>
            {
            }, _ => streamCancellation.Cancel(), _ => streamCancellation.Cancel());
            await session.RunRealtimeAsync(callbacks, streamCancellation.Token);
            await session.LogoutAsync(cancellation.Token);
            DateTime latestDeadline = DateTime.UtcNow.AddSeconds(
                GrpcCallPolicy.RequestTimeoutSeconds);
            _ = recorder.Calls.Select(call => call.MethodName).ToArray();
            foreach (RecordedGrpcCall call in recorder.Calls.Where(
                call => call.MethodName != "Connect"))
            {
            }

            RecordedGrpcCall streamCall = recorder.Calls.Single(
                call => call.MethodName == "Connect");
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
            using var cancellation = new CancellationTokenSource();
            if (cancelOwner)
            {
                cancellation.Cancel();
            }

            var exception = new RpcException(new Status(statusCode, "Test failure"));
            bool actual = GrpcCallPolicy.IsRequestedCancellation(exception, cancellation.Token);
            Assert.AreEqual(expected, actual);
        }
    }
}