using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Services.Transport;
using AtariGo.Client.Services.Rooms;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class GrpcRoomsClientTests
{
    [TestMethod]
    public async Task UpdateRoomConfiguration_TwoSessions_HasCountAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcRoomsClient("first", invoker);
        var second = new GrpcRoomsClient("second", invoker);
        using var cancellation = new CancellationTokenSource();
        DateTime earliest = DateTime.UtcNow;
        var request = new UpdateRoomConfigurationRequest
        {
            RoomId = 42,
            ExpectedVersion = 7,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };
        await first.UpdateRoomConfigurationAsync(request, cancellation.Token);
        await second.UpdateRoomConfigurationAsync(request, cancellation.Token);
        Assert.HasCount(2, recorder.Calls);
        _ = recorder.Calls[0].Options.Headers?.GetValue("authorization");
        _ = recorder.Calls[1].Options.Headers?.GetValue("authorization");
        _ = recorder.Calls[0].Options.Deadline <= DateTime.UtcNow.AddSeconds(
            GrpcCallPolicy.RequestTimeoutSeconds);
    }


    [TestMethod]
    [DataRow("MatchesRecorderCallsMethodName")]
    [DataRow("MatchesOptionsHeadersGetValueAuthorization")]
    [DataRow("MatchesOptionsHeadersGetValueAuthorization2")]
    [DataRow("MatchesRecorderCallsOptionsCancellationToken")]
    public async Task UpdateRoomConfiguration_TwoSessions_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcRoomsClient("first", invoker);
        var second = new GrpcRoomsClient("second", invoker);
        using var cancellation = new CancellationTokenSource();
        DateTime earliest = DateTime.UtcNow;
        var request = new UpdateRoomConfigurationRequest
        {
            RoomId = 42,
            ExpectedVersion = 7,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };
        await first.UpdateRoomConfigurationAsync(request, cancellation.Token);
        await second.UpdateRoomConfigurationAsync(request, cancellation.Token);
        observations["MatchesRecorderCallsMethodName"] = (
            (object? )("UpdateRoomConfiguration"),
            (object? )(recorder.Calls[0].MethodName));
        observations["MatchesOptionsHeadersGetValueAuthorization"] = (
            (object? )("Bearer first"),
            (object? )(recorder.Calls[0].Options.Headers?.GetValue("authorization")));
        observations["MatchesOptionsHeadersGetValueAuthorization2"] = (
            (object? )("Bearer second"),
            (object? )(recorder.Calls[1].Options.Headers?.GetValue("authorization")));
        observations["MatchesRecorderCallsOptionsCancellationToken"] = (
            (object? )(cancellation.Token),
            (object? )(recorder.Calls[0].Options.CancellationToken));
        _ = recorder.Calls[0].Options.Deadline <= DateTime.UtcNow.AddSeconds(
            GrpcCallPolicy.RequestTimeoutSeconds);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsCallsOptionsDeadlineEarliest")]
    [DataRow("AcceptsUtcNowAddSecondsGrpcCallPolicyRequestTimeoutSeconds")]
    public async Task UpdateRoomConfiguration_TwoSessions_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcRoomsClient("first", invoker);
        var second = new GrpcRoomsClient("second", invoker);
        using var cancellation = new CancellationTokenSource();
        DateTime earliest = DateTime.UtcNow;
        var request = new UpdateRoomConfigurationRequest
        {
            RoomId = 42,
            ExpectedVersion = 7,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };
        await first.UpdateRoomConfigurationAsync(request, cancellation.Token);
        await second.UpdateRoomConfigurationAsync(request, cancellation.Token);
        _ = recorder.Calls[0].Options.Headers?.GetValue("authorization");
        _ = recorder.Calls[1].Options.Headers?.GetValue("authorization");
        observations["AcceptsCallsOptionsDeadlineEarliest"] = recorder.Calls[0].Options.Deadline > earliest;
        observations["AcceptsUtcNowAddSecondsGrpcCallPolicyRequestTimeoutSeconds"] = recorder.Calls[0].Options.Deadline <= DateTime.UtcNow.AddSeconds(
            GrpcCallPolicy.RequestTimeoutSeconds);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task UpdateRoomConfiguration_TwoSessions_KeepsRecorderCallsRequestAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcRoomsClient("first", invoker);
        var second = new GrpcRoomsClient("second", invoker);
        using var cancellation = new CancellationTokenSource();
        DateTime earliest = DateTime.UtcNow;
        var request = new UpdateRoomConfigurationRequest
        {
            RoomId = 42,
            ExpectedVersion = 7,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };
        await first.UpdateRoomConfigurationAsync(request, cancellation.Token);
        await second.UpdateRoomConfigurationAsync(request, cancellation.Token);
        _ = recorder.Calls[0].Options.Headers?.GetValue("authorization");
        _ = recorder.Calls[1].Options.Headers?.GetValue("authorization");
        _ = recorder.Calls[0].Options.Deadline <= DateTime.UtcNow.AddSeconds(
            GrpcCallPolicy.RequestTimeoutSeconds);
        Assert.AreSame(request, recorder.Calls[0].Request);
    }
}