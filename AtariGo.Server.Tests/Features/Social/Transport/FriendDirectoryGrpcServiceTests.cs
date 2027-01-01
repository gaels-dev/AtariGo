using Microsoft.EntityFrameworkCore;

using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Server.Tests.Features.Social.Support;
using AtariGo.Contracts;

using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Social.Transport;

[TestClass]
[TestCategory("Integration")]
public sealed class FriendDirectoryGrpcServiceTests
{
    private const int TestTimeoutSeconds = 10;

    [TestMethod]
    public async Task SentRequests_AuthenticatedSender_ReturnsNewestFirstAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        FriendDirectory.FriendDirectoryClient client =
            new FriendDirectory.FriendDirectoryClient(channel);
        await client.SendFriendRequestAsync(
            new SendFriendRequestRequest { RecipientUserId = 2 }, Options("host"));
        await client.SendFriendRequestAsync(
            new SendFriendRequestRequest { RecipientUserId = 3 }, Options("host"));

        ListFriendRequestsBySenderResponse sent = await client.ListFriendRequestsBySenderAsync(
            new ListFriendRequestsBySenderRequest(), Options("host"));

        Assert.AreSequenceEqual(new[] { 3, 2 }, sent.Requests.Select(
            request => request.RecipientUserId).ToArray());
    }

    [TestMethod]
    public async Task CancelFriendRequest_OwnerCancels_RemovesIncomingRequestAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        FriendDirectory.FriendDirectoryClient client =
            new FriendDirectory.FriendDirectoryClient(channel);
        await client.SendFriendRequestAsync(
            new SendFriendRequestRequest { RecipientUserId = 2 }, Options("host"));
        ListFriendRequestsBySenderResponse sent = await client.ListFriendRequestsBySenderAsync(
            new ListFriendRequestsBySenderRequest(), Options("host"));
        long requestId = sent.Requests.Single().RequestId;

        await client.CancelFriendRequestAsync(
            new CancelFriendRequestRequest { RequestId = requestId }, Options("host"));
        GetIncomingFriendRequestsResponse after = await client.GetIncomingFriendRequestsAsync(
            new GetIncomingFriendRequestsRequest(), Options("guest"));

        Assert.IsEmpty(after.Requests);
    }

    [TestMethod]
    [DataRow("search", "argument", StatusCode.Unknown)]
    [DataRow("respond", "range", StatusCode.Unknown)]
    public async Task FriendOperation_Failure_PreservesExpectedStatusCodeAsync(
        string operationName, string failureKind, StatusCode expectedStatus)
    {
        var service = new FailingFriendService(() => FailAsync(failureKind));
        await using SocialTransportTestHost server =
            await SocialTransportTestHost.StartAsync(service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => InvokeOperationAsync(client, operationName));

        Assert.AreEqual(expectedStatus, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow("search", "argument", StatusCode.Unknown)]
    [DataRow("respond", "range", StatusCode.Unknown)]
    public async Task FriendOperation_Failure_RejectsDetailContainingPrivateAsync(
        string operationName, string failureKind, StatusCode expectedStatus)
    {
        var service = new FailingFriendService(() => FailAsync(failureKind));
        await using SocialTransportTestHost server =
            await SocialTransportTestHost.StartAsync(service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => InvokeOperationAsync(client, operationName));

        Assert.IsFalse(failure?.Status.Detail.Contains("Private", StringComparison.Ordinal));
    }

    private static Task FailAsync(string failureKind)
    {
        return Task.FromException(SocialTestFailures.Create(failureKind));
    }

    private static Task InvokeOperationAsync(
        FriendDirectory.FriendDirectoryClient client, string operationName)
    {
        CallOptions options = Options("host");
        return operationName switch
        {
            "search" => client.SearchUsersAsync(new SearchUsersRequest { Query = "Al" },
                options).ResponseAsync,
            "send" => client.SendFriendRequestAsync(new SendFriendRequestRequest
            {
                RecipientUserId = 2
            }, options).ResponseAsync,
            "respond" => client.RespondToFriendRequestAsync(new RespondToFriendRequestRequest
            {
                RequestId = 1,
                Accept = true
            }, options).ResponseAsync,
            "incoming" => client.GetIncomingFriendRequestsAsync(
                new GetIncomingFriendRequestsRequest(), options).ResponseAsync,
            "sent" => client.ListFriendRequestsBySenderAsync(
                new ListFriendRequestsBySenderRequest(), options).ResponseAsync,
            "cancel" => client.CancelFriendRequestAsync(new CancelFriendRequestRequest
            {
                RequestId = 1
            }, options).ResponseAsync,
            _ => throw new ArgumentOutOfRangeException(nameof(operationName))
        };
    }

    private static CallOptions Options(string token)
    {
        return new CallOptions(new Metadata { { "authorization", $"Bearer {token}" } },
            DateTime.UtcNow.AddSeconds(TestTimeoutSeconds));
    }
}
