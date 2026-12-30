using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Features.Social.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Client.Tests.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Social.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GrpcFriendshipsClientTests
{
    [TestMethod]
    public async Task RemoveFriendship_TwoSessions_MakesTwoCallsAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcFriendshipsClient("first", invoker);
        var second = new GrpcFriendshipsClient("second", invoker);
        using var cancellation = new CancellationTokenSource();

        await first.RemoveFriendshipAsync(2, cancellation.Token);
        await second.RemoveFriendshipAsync(1, cancellation.Token);

        Assert.HasCount(2, recorder.Calls);
    }

    [TestMethod]
    public async Task RemoveFriendship_TwoSessions_UsesExpectedEndpointAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcFriendshipsClient("first", invoker);
        var second = new GrpcFriendshipsClient("second", invoker);
        using var cancellation = new CancellationTokenSource();

        await first.RemoveFriendshipAsync(2, cancellation.Token);
        await second.RemoveFriendshipAsync(1, cancellation.Token);

        Assert.AreEqual("RemoveFriendship", recorder.Calls[0].MethodName);
    }

    [TestMethod]
    public async Task RemoveFriendship_TwoSessions_SendsFirstTokenAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcFriendshipsClient("first", invoker);
        var second = new GrpcFriendshipsClient("second", invoker);
        using var cancellation = new CancellationTokenSource();

        await first.RemoveFriendshipAsync(2, cancellation.Token);
        await second.RemoveFriendshipAsync(1, cancellation.Token);

        Assert.AreEqual("Bearer first",
            recorder.Calls[0].Options.Headers?.GetValue("authorization"));
    }

    [TestMethod]
    public async Task RemoveFriendship_TwoSessions_SendsSecondTokenAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcFriendshipsClient("first", invoker);
        var second = new GrpcFriendshipsClient("second", invoker);
        using var cancellation = new CancellationTokenSource();

        await first.RemoveFriendshipAsync(2, cancellation.Token);
        await second.RemoveFriendshipAsync(1, cancellation.Token);

        Assert.AreEqual("Bearer second",
            recorder.Calls[1].Options.Headers?.GetValue("authorization"));
    }

    [TestMethod]
    public async Task RemoveFriendship_TwoSessions_ForwardsCancellationAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcFriendshipsClient("first", invoker);
        var second = new GrpcFriendshipsClient("second", invoker);
        using var cancellation = new CancellationTokenSource();

        await first.RemoveFriendshipAsync(2, cancellation.Token);
        await second.RemoveFriendshipAsync(1, cancellation.Token);

        Assert.AreEqual(cancellation.Token, recorder.Calls[0].Options.CancellationToken);
    }

    [TestMethod]
    public async Task RemoveFriendship_TwoSessions_SetsFutureDeadlineAsync()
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

        Assert.IsTrue(recorder.Calls[0].Options.Deadline > earliest);
    }

    [TestMethod]
    public async Task RemoveFriendship_TwoSessions_SendsFriendIdAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var first = new GrpcFriendshipsClient("first", invoker);
        var second = new GrpcFriendshipsClient("second", invoker);
        using var cancellation = new CancellationTokenSource();

        await first.RemoveFriendshipAsync(2, cancellation.Token);
        await second.RemoveFriendshipAsync(1, cancellation.Token);

        Assert.AreEqual(2, ((RemoveFriendshipRequest)recorder.Calls[0].Request!).FriendUserId);
    }
}
