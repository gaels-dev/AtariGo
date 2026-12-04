using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Services.Transport;
using AtariGo.Client.Services.Friends;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class GrpcFriendClientTests
{
    [TestMethod]
    public async Task Requests_AllFriendOperations_MatchesCallCallMethodNameToArrayAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        using var cancellation = new CancellationTokenSource();
        var recorder = new RecordingInterceptor();
        var client = new GrpcFriendClient(
            "first-token",
            connection.CallInvoker.Intercept(recorder));
        DateTime earliest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);
        await client.SearchUsersAsync("player", cancellation.Token);
        await client.SendFriendRequestAsync(2, cancellation.Token);
        await client.GetIncomingFriendRequestsAsync(cancellation.Token);
        await client.RespondToFriendRequestAsync(3, true, cancellation.Token);
        await client.ListFriendRequestsBySenderAsync("cursor", cancellation.Token);
        await client.CancelFriendRequestAsync(3, cancellation.Token);
        DateTime latest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);
        CollectionAssert.AreEqual(
            new[] {
                "SearchUsers",
                "SendFriendRequest",
                "GetIncomingFriendRequests",
                "RespondToFriendRequest",
                "ListFriendRequestsBySender",
                "CancelFriendRequest" },
            recorder.Calls.Select(call => call.MethodName).ToArray());
        foreach (RecordedGrpcCall call in recorder.Calls)
        {
            _ = call.Options.Headers?.GetValue("authorization");
        }
    }


    [TestMethod]
    [DataRow("MatchesCallOptionsCancellationToken")]
    [DataRow("MatchesOptionsHeadersGetValueAuthorization")]
    public async Task Requests_AllFriendOperations_MatchesExpectedValues2Async(
        string observationName)
    {
        var observations = new Dictionary<string, List<(object? Value0, object? Value1)>>
        {
            ["MatchesCallOptionsCancellationToken"] = new List<(object? Value0, object? Value1)>(),
            ["MatchesOptionsHeadersGetValueAuthorization"] = new List<(object? Value0, object? Value1)>(
                )
        };
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        using var cancellation = new CancellationTokenSource();
        var recorder = new RecordingInterceptor();
        var client = new GrpcFriendClient(
            "first-token",
            connection.CallInvoker.Intercept(recorder));
        DateTime earliest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);
        await client.SearchUsersAsync("player", cancellation.Token);
        await client.SendFriendRequestAsync(2, cancellation.Token);
        await client.GetIncomingFriendRequestsAsync(cancellation.Token);
        await client.RespondToFriendRequestAsync(3, true, cancellation.Token);
        await client.ListFriendRequestsBySenderAsync("cursor", cancellation.Token);
        await client.CancelFriendRequestAsync(3, cancellation.Token);
        DateTime latest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);
        _ = recorder.Calls.Select(call => call.MethodName).ToArray();
        foreach (RecordedGrpcCall call in recorder.Calls)
        {
            observations["MatchesCallOptionsCancellationToken"].Add(
                ((object? )(cancellation.Token), (object? )(call.Options.CancellationToken)));
            observations["MatchesOptionsHeadersGetValueAuthorization"].Add(
                (
                    (object? )("Bearer first-token"),
                    (object? )(call.Options.Headers?.GetValue("authorization"))));
        }

        List<object?> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<object?> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    public async Task Requests_AllFriendOperations_AcceptsCallOptionsDeadlineLatestAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        using var cancellation = new CancellationTokenSource();
        var recorder = new RecordingInterceptor();
        var client = new GrpcFriendClient(
            "first-token",
            connection.CallInvoker.Intercept(recorder));
        DateTime earliest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);
        await client.SearchUsersAsync("player", cancellation.Token);
        await client.SendFriendRequestAsync(2, cancellation.Token);
        await client.GetIncomingFriendRequestsAsync(cancellation.Token);
        await client.RespondToFriendRequestAsync(3, true, cancellation.Token);
        await client.ListFriendRequestsBySenderAsync("cursor", cancellation.Token);
        await client.CancelFriendRequestAsync(3, cancellation.Token);
        DateTime latest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);
        _ = recorder.Calls.Select(call => call.MethodName).ToArray();
        foreach (RecordedGrpcCall call in recorder.Calls)
        {
            Assert.IsTrue(call.Options.Deadline >= earliest && call.Options.Deadline <= latest);
            _ = call.Options.Headers?.GetValue("authorization");
        }
    }


    [TestMethod]
    [DataRow("MatchesOptionsHeadersGetValueAuthorization")]
    [DataRow("MatchesOptionsHeadersGetValueAuthorization2")]
    public async Task SearchUsers_TwoSessionsOnOneInvoker_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcFriendClient("first-token", invoker);
        var second = new GrpcFriendClient("second-token", invoker);
        await first.SearchUsersAsync("player");
        await second.SearchUsersAsync("player");
        observations["MatchesOptionsHeadersGetValueAuthorization"] = (
            (object? )("Bearer first-token"),
            (object? )(recorder.Calls[0].Options.Headers?.GetValue("authorization")));
        observations["MatchesOptionsHeadersGetValueAuthorization2"] = (
            (object? )("Bearer second-token"),
            (object? )(recorder.Calls[1].Options.Headers?.GetValue("authorization")));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        SearchUsers_TwoSessionsOnOneInvoker_AreNotSameRecorderCallsOptionsHeadersAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcFriendClient("first-token", invoker);
        var second = new GrpcFriendClient("second-token", invoker);
        await first.SearchUsersAsync("player");
        await second.SearchUsersAsync("player");
        _ = recorder.Calls[0].Options.Headers?.GetValue("authorization");
        _ = recorder.Calls[1].Options.Headers?.GetValue("authorization");
        Assert.AreNotSame(recorder.Calls[0].Options.Headers, recorder.Calls[1].Options.Headers);
    }
}