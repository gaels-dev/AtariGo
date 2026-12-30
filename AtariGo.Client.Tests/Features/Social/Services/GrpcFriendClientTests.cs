using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Features.Social.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Client.Tests.Shared.Services.Transport;

namespace AtariGo.Client.Tests.Features.Social.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GrpcFriendClientTests
{
    [TestMethod]
    [DataRow("SearchUsers")]
    [DataRow("SendFriendRequest")]
    [DataRow("GetIncomingFriendRequests")]
    [DataRow("RespondToFriendRequest")]
    [DataRow("ListFriendRequestsBySender")]
    [DataRow("CancelFriendRequest")]
    public async Task Requests_FriendOperation_UsesExpectedEndpointAsync(string operation)
    {
        (RecordedGrpcCall call, _, _, _) =
            await RecordOperationAsync(operation);

        Assert.AreEqual(operation, call.MethodName);
    }

    [TestMethod]
    [DataRow("SearchUsers")]
    [DataRow("SendFriendRequest")]
    [DataRow("GetIncomingFriendRequests")]
    [DataRow("RespondToFriendRequest")]
    [DataRow("ListFriendRequestsBySender")]
    [DataRow("CancelFriendRequest")]
    public async Task Requests_FriendOperation_ForwardsCancellationAsync(string operation)
    {
        (RecordedGrpcCall call, CancellationToken token, _, _) =
            await RecordOperationAsync(operation);

        Assert.AreEqual(token, call.Options.CancellationToken);
    }

    [TestMethod]
    [DataRow("SearchUsers")]
    [DataRow("SendFriendRequest")]
    [DataRow("GetIncomingFriendRequests")]
    [DataRow("RespondToFriendRequest")]
    [DataRow("ListFriendRequestsBySender")]
    [DataRow("CancelFriendRequest")]
    public async Task Requests_FriendOperation_SetsDeadlineAfterRequestStartAsync(string operation)
    {
        (RecordedGrpcCall call, _, DateTime earliest, _) =
            await RecordOperationAsync(operation);

        Assert.IsTrue(call.Options.Deadline >= earliest);
    }

    [TestMethod]
    [DataRow("SearchUsers")]
    [DataRow("SendFriendRequest")]
    [DataRow("GetIncomingFriendRequests")]
    [DataRow("RespondToFriendRequest")]
    [DataRow("ListFriendRequestsBySender")]
    [DataRow("CancelFriendRequest")]
    public async Task
        Requests_FriendOperation_BoundsDeadlineByRequestCompletionAsync(string operation)
    {
        (RecordedGrpcCall call, _, _, DateTime latest) =
            await RecordOperationAsync(operation);

        Assert.IsTrue(call.Options.Deadline <= latest);
    }

    [TestMethod]
    [DataRow("SearchUsers")]
    [DataRow("SendFriendRequest")]
    [DataRow("GetIncomingFriendRequests")]
    [DataRow("RespondToFriendRequest")]
    [DataRow("ListFriendRequestsBySender")]
    [DataRow("CancelFriendRequest")]
    public async Task Requests_FriendOperation_SendsSessionTokenAsync(string operation)
    {
        (RecordedGrpcCall call, _, _, _) =
            await RecordOperationAsync(operation);

        Assert.AreEqual("Bearer first-token", call.Options.Headers?.GetValue("authorization"));
    }

    [TestMethod]
    public async Task SearchUsers_TwoSessions_PreservesFirstTokenAsync()
    {
        Metadata?[] headers = await ReadSessionHeadersAsync();

        Assert.AreEqual("Bearer first-token", headers[0]?.GetValue("authorization"));
    }

    [TestMethod]
    public async Task SearchUsers_TwoSessions_PreservesSecondTokenAsync()
    {
        Metadata?[] headers = await ReadSessionHeadersAsync();

        Assert.AreEqual("Bearer second-token", headers[1]?.GetValue("authorization"));
    }

    [TestMethod]
    public async Task SearchUsers_TwoSessions_KeepsHeadersSeparateAsync()
    {
        Metadata?[] headers = await ReadSessionHeadersAsync();

        Assert.AreNotSame(headers[0], headers[1]);
    }

    private static async Task<(
        RecordedGrpcCall Call,
        CancellationToken Token,
        DateTime Earliest,
        DateTime Latest)> RecordOperationAsync(string operation)
    {
        using GrpcClientConnection connection = new GrpcClientConnection(
            new Uri("https://localhost:7061"));
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        RecordingInterceptor recorder = new RecordingInterceptor();
        GrpcFriendClient client = new GrpcFriendClient("first-token",
            connection.CallInvoker.Intercept(recorder));
        DateTime earliest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);
        await ExecuteOperationAsync(client, operation, cancellation.Token);
        DateTime latest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);
        return (recorder.Calls.Single(), cancellation.Token, earliest, latest);
    }

    private static Task ExecuteOperationAsync(
        GrpcFriendClient client,
        string operation,
        CancellationToken cancellationToken)
    {
        return operation switch
        {
            "SearchUsers" => client.SearchUsersAsync("player", cancellationToken),
            "SendFriendRequest" => client.SendFriendRequestAsync(2, cancellationToken),
            "GetIncomingFriendRequests" => client.GetIncomingFriendRequestsAsync(cancellationToken),
            "RespondToFriendRequest" =>
                client.RespondToFriendRequestAsync(3, true, cancellationToken),
            "ListFriendRequestsBySender" =>
                client.ListFriendRequestsBySenderAsync(cancellationToken),
            "CancelFriendRequest" => client.CancelFriendRequestAsync(3, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
    }

    private static async Task<Metadata?[]> ReadSessionHeadersAsync()
    {
        using GrpcClientConnection connection = new GrpcClientConnection(
            new Uri("https://localhost:7061"));
        RecordingInterceptor recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        GrpcFriendClient first = new GrpcFriendClient("first-token", invoker);
        GrpcFriendClient second = new GrpcFriendClient("second-token", invoker);
        await first.SearchUsersAsync("player");
        await second.SearchUsersAsync("player");
        return recorder.Calls.Select(call => call.Options.Headers).ToArray();
    }
}
