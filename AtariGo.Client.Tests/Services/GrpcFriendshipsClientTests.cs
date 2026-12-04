using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Services.Transport;
using AtariGo.Client.Services.Friends;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class GrpcFriendshipsClientTests
{
    [TestMethod]
    public async Task RemoveFriendship_TwoSessions_HasCountAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcFriendshipsClient("first", invoker);
        var second = new GrpcFriendshipsClient("second", invoker);
        using var cancellation = new CancellationTokenSource();
        DateTime earliest = DateTime.UtcNow;
        await first.RemoveFriendshipAsync(2, cancellation.Token);
        await second.RemoveFriendshipAsync(1, cancellation.Token);
        Assert.HasCount(2, recorder.Calls);
        _ = recorder.Calls[0].Options.Headers?.GetValue("authorization");
        _ = recorder.Calls[1].Options.Headers?.GetValue("authorization");
    }


    [TestMethod]
    [DataRow("MatchesRecorderCallsMethodName")]
    [DataRow("MatchesOptionsHeadersGetValueAuthorization")]
    [DataRow("MatchesOptionsHeadersGetValueAuthorization2")]
    [DataRow("MatchesRecorderCallsOptionsCancellationToken")]
    [DataRow("MatchesRecorderCallsRequestFriendUserId")]
    public async Task RemoveFriendship_TwoSessions_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcFriendshipsClient("first", invoker);
        var second = new GrpcFriendshipsClient("second", invoker);
        using var cancellation = new CancellationTokenSource();
        DateTime earliest = DateTime.UtcNow;
        await first.RemoveFriendshipAsync(2, cancellation.Token);
        await second.RemoveFriendshipAsync(1, cancellation.Token);
        observations["MatchesRecorderCallsMethodName"] = (
            (object? )("RemoveFriendship"),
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
        observations["MatchesRecorderCallsRequestFriendUserId"] = (
            (object? )(2),
            (object? )(((RemoveFriendshipRequest)recorder.Calls[0].Request!).FriendUserId));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task RemoveFriendship_TwoSessions_AcceptsCallsOptionsDeadlineEarliestAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcFriendshipsClient("first", invoker);
        var second = new GrpcFriendshipsClient("second", invoker);
        using var cancellation = new CancellationTokenSource();
        DateTime earliest = DateTime.UtcNow;
        await first.RemoveFriendshipAsync(2, cancellation.Token);
        await second.RemoveFriendshipAsync(1, cancellation.Token);
        _ = recorder.Calls[0].Options.Headers?.GetValue("authorization");
        _ = recorder.Calls[1].Options.Headers?.GetValue("authorization");
        Assert.IsTrue(recorder.Calls[0].Options.Deadline > earliest);
    }
}