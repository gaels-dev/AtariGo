using Microsoft.EntityFrameworkCore;
using Grpc.Core;
using Grpc.Net.Client;
using AtariGo.Contracts;

namespace AtariGo.Server.Tests.Friends;
[TestClass]
[TestCategory("Integration")]
public sealed class FriendDirectoryGrpcServiceTests
{
    private const int TestTimeoutSeconds = 10;

    [TestMethod]
    public async Task SentRequests_AuthenticatedSender_RejectsIsNullOrEmptySentNextPageTokenAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        CallOptions host = Options("host");
        await client.SendFriendRequestAsync(
            new SendFriendRequestRequest { RecipientUserId = 2 },
            host);
        await client.SendFriendRequestAsync(
            new SendFriendRequestRequest { RecipientUserId = 3 },
            host);
        ListFriendRequestsBySenderResponse sent = await client.ListFriendRequestsBySenderAsync(
            new ListFriendRequestsBySenderRequest { Page = new PageRequest { PageSize = 1 } },
            host);
        ListFriendRequestsBySenderResponse next = await client.ListFriendRequestsBySenderAsync(
            new ListFriendRequestsBySenderRequest {
                Page = new PageRequest { PageToken = sent.NextPageToken } },
            host);
        long requestId = sent.Requests.Single().RequestId;
        CancelFriendRequestResponse denied = await client.CancelFriendRequestAsync(
            new CancelFriendRequestRequest { RequestId = requestId },
            Options("other"));
        GetIncomingFriendRequestsResponse received = await client.GetIncomingFriendRequestsAsync(
            new GetIncomingFriendRequestsRequest(),
            Options("guest"));
        CancelFriendRequestResponse cancelled = await client.CancelFriendRequestAsync(
            new CancelFriendRequestRequest { RequestId = requestId },
            host);
        GetIncomingFriendRequestsResponse after = await client.GetIncomingFriendRequestsAsync(
            new GetIncomingFriendRequestsRequest(),
            Options("guest"));
        Assert.IsFalse(string.IsNullOrEmpty(sent.NextPageToken));
        _ = string.IsNullOrEmpty(next.NextPageToken);
    }


    [TestMethod]
    [DataRow("MatchesNextRequestsSingleRecipientUserId")]
    [DataRow("MatchesDeniedStatus")]
    [DataRow("MatchesCancelledStatus")]
    public async Task SentRequests_AuthenticatedSender_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        CallOptions host = Options("host");
        await client.SendFriendRequestAsync(
            new SendFriendRequestRequest { RecipientUserId = 2 },
            host);
        await client.SendFriendRequestAsync(
            new SendFriendRequestRequest { RecipientUserId = 3 },
            host);
        ListFriendRequestsBySenderResponse sent = await client.ListFriendRequestsBySenderAsync(
            new ListFriendRequestsBySenderRequest { Page = new PageRequest { PageSize = 1 } },
            host);
        ListFriendRequestsBySenderResponse next = await client.ListFriendRequestsBySenderAsync(
            new ListFriendRequestsBySenderRequest {
                Page = new PageRequest { PageToken = sent.NextPageToken } },
            host);
        long requestId = sent.Requests.Single().RequestId;
        CancelFriendRequestResponse denied = await client.CancelFriendRequestAsync(
            new CancelFriendRequestRequest { RequestId = requestId },
            Options("other"));
        GetIncomingFriendRequestsResponse received = await client.GetIncomingFriendRequestsAsync(
            new GetIncomingFriendRequestsRequest(),
            Options("guest"));
        CancelFriendRequestResponse cancelled = await client.CancelFriendRequestAsync(
            new CancelFriendRequestRequest { RequestId = requestId },
            host);
        GetIncomingFriendRequestsResponse after = await client.GetIncomingFriendRequestsAsync(
            new GetIncomingFriendRequestsRequest(),
            Options("guest"));
        _ = string.IsNullOrEmpty(sent.NextPageToken);
        observations["MatchesNextRequestsSingleRecipientUserId"] = (
            (object? )(3),
            (object? )(next.Requests.Single().RecipientUserId));
        _ = string.IsNullOrEmpty(next.NextPageToken);
        observations["MatchesDeniedStatus"] = (
            (object? )(CancelFriendRequestStatus.NoLongerPending),
            (object? )(denied.Status));
        observations["MatchesCancelledStatus"] = (
            (object? )(CancelFriendRequestStatus.Cancelled),
            (object? )(cancelled.Status));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SentRequests_AuthenticatedSender_AcceptsIsNullOrEmptyNextNextPageTokenAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        CallOptions host = Options("host");
        await client.SendFriendRequestAsync(
            new SendFriendRequestRequest { RecipientUserId = 2 },
            host);
        await client.SendFriendRequestAsync(
            new SendFriendRequestRequest { RecipientUserId = 3 },
            host);
        ListFriendRequestsBySenderResponse sent = await client.ListFriendRequestsBySenderAsync(
            new ListFriendRequestsBySenderRequest { Page = new PageRequest { PageSize = 1 } },
            host);
        ListFriendRequestsBySenderResponse next = await client.ListFriendRequestsBySenderAsync(
            new ListFriendRequestsBySenderRequest {
                Page = new PageRequest { PageToken = sent.NextPageToken } },
            host);
        long requestId = sent.Requests.Single().RequestId;
        CancelFriendRequestResponse denied = await client.CancelFriendRequestAsync(
            new CancelFriendRequestRequest { RequestId = requestId },
            Options("other"));
        GetIncomingFriendRequestsResponse received = await client.GetIncomingFriendRequestsAsync(
            new GetIncomingFriendRequestsRequest(),
            Options("guest"));
        CancelFriendRequestResponse cancelled = await client.CancelFriendRequestAsync(
            new CancelFriendRequestRequest { RequestId = requestId },
            host);
        GetIncomingFriendRequestsResponse after = await client.GetIncomingFriendRequestsAsync(
            new GetIncomingFriendRequestsRequest(),
            Options("guest"));
        _ = string.IsNullOrEmpty(sent.NextPageToken);
        Assert.IsTrue(string.IsNullOrEmpty(next.NextPageToken));
    }


    [TestMethod]
    [DataRow("HasCount")]
    [DataRow("HasCount2")]
    public async Task SentRequests_AuthenticatedSender_HasCountExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (int Value0, int Value1)>();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        CallOptions host = Options("host");
        await client.SendFriendRequestAsync(
            new SendFriendRequestRequest { RecipientUserId = 2 },
            host);
        await client.SendFriendRequestAsync(
            new SendFriendRequestRequest { RecipientUserId = 3 },
            host);
        ListFriendRequestsBySenderResponse sent = await client.ListFriendRequestsBySenderAsync(
            new ListFriendRequestsBySenderRequest { Page = new PageRequest { PageSize = 1 } },
            host);
        ListFriendRequestsBySenderResponse next = await client.ListFriendRequestsBySenderAsync(
            new ListFriendRequestsBySenderRequest {
                Page = new PageRequest { PageToken = sent.NextPageToken } },
            host);
        long requestId = sent.Requests.Single().RequestId;
        CancelFriendRequestResponse denied = await client.CancelFriendRequestAsync(
            new CancelFriendRequestRequest { RequestId = requestId },
            Options("other"));
        GetIncomingFriendRequestsResponse received = await client.GetIncomingFriendRequestsAsync(
            new GetIncomingFriendRequestsRequest(),
            Options("guest"));
        CancelFriendRequestResponse cancelled = await client.CancelFriendRequestAsync(
            new CancelFriendRequestRequest { RequestId = requestId },
            host);
        GetIncomingFriendRequestsResponse after = await client.GetIncomingFriendRequestsAsync(
            new GetIncomingFriendRequestsRequest(),
            Options("guest"));
        _ = string.IsNullOrEmpty(sent.NextPageToken);
        _ = string.IsNullOrEmpty(next.NextPageToken);
        observations["HasCount"] = (1, System.Linq.Enumerable.Count(received.Requests));
        observations["HasCount2"] = (0, System.Linq.Enumerable.Count(after.Requests));
        (int expectedObservation, int actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        ListSentRequests_InvalidPageOrSession_ThrowsAsyncInvalidOptionsHostResponseAsyncAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        RpcException invalidPage = await Assert.ThrowsAsync<RpcException>(
            () => client.ListFriendRequestsBySenderAsync(
                new ListFriendRequestsBySenderRequest {
                    Page = new PageRequest { PageToken = "invalid!" } },
                Options("host")).ResponseAsync);
        RpcException invalidSession = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.ListFriendRequestsBySenderAsync(
                new ListFriendRequestsBySenderRequest(),
                Options("invalid")).ResponseAsync);
        RpcException missingToken = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.CancelFriendRequestAsync(
                new CancelFriendRequestRequest { RequestId = 1 }).ResponseAsync);
    }


    [TestMethod]
    public async Task
        ListSentRequests_InvalidPageOrSession_ThrowsAsyncListFriendRequestsBySenderRequestOptionsInvalidRespons2Async()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        RpcException invalidPage = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.ListFriendRequestsBySenderAsync(
                new ListFriendRequestsBySenderRequest {
                    Page = new PageRequest { PageToken = "invalid!" } },
                Options("host")).ResponseAsync);
        RpcException invalidSession = await Assert.ThrowsAsync<RpcException>(
            () => client.ListFriendRequestsBySenderAsync(
                new ListFriendRequestsBySenderRequest(),
                Options("invalid")).ResponseAsync);
        RpcException missingToken = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.CancelFriendRequestAsync(
                new CancelFriendRequestRequest { RequestId = 1 }).ResponseAsync);
    }


    [TestMethod]
    public async Task
        ListSentRequests_InvalidPageOrSession_ThrowsAsyncNewCancelFriendRequestRequestRequestIdResponseAsync3Async()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        RpcException invalidPage = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.ListFriendRequestsBySenderAsync(
                new ListFriendRequestsBySenderRequest {
                    Page = new PageRequest { PageToken = "invalid!" } },
                Options("host")).ResponseAsync);
        RpcException invalidSession = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.ListFriendRequestsBySenderAsync(
                new ListFriendRequestsBySenderRequest(),
                Options("invalid")).ResponseAsync);
        RpcException missingToken = await Assert.ThrowsAsync<RpcException>(
            () => client.CancelFriendRequestAsync(
                new CancelFriendRequestRequest { RequestId = 1 }).ResponseAsync);
    }


    [TestMethod]
    [DataRow("MatchesInvalidPageStatusCode")]
    [DataRow("MatchesInvalidSessionStatusCode")]
    [DataRow("MatchesMissingTokenStatusCode")]
    public async Task ListSentRequests_InvalidPageOrSession_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        RpcException invalidPage = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.ListFriendRequestsBySenderAsync(
                new ListFriendRequestsBySenderRequest {
                    Page = new PageRequest { PageToken = "invalid!" } },
                Options("host")).ResponseAsync);
        RpcException invalidSession = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.ListFriendRequestsBySenderAsync(
                new ListFriendRequestsBySenderRequest(),
                Options("invalid")).ResponseAsync);
        RpcException missingToken = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.CancelFriendRequestAsync(
                new CancelFriendRequestRequest { RequestId = 1 }).ResponseAsync);
        observations["MatchesInvalidPageStatusCode"] = (
            (object? )(StatusCode.InvalidArgument),
            (object? )(invalidPage.StatusCode));
        observations["MatchesInvalidSessionStatusCode"] = (
            (object? )(StatusCode.Unauthenticated),
            (object? )(invalidSession.StatusCode));
        observations["MatchesMissingTokenStatusCode"] = (
            (object? )(StatusCode.Unauthenticated),
            (object? )(missingToken.StatusCode));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(0L)]
    [DataRow(-1L)]
    public async Task
        RespondToFriendRequest_InvalidIdentifier_ThrowsExactlyAsyncRequestOptionsGuestResponseAsyncAsync(
        long requestId)
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        var request = new RespondToFriendRequestRequest
        {
            RequestId = requestId,
            Accept = true
        };
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(
            () => client.RespondToFriendRequestAsync(request, Options("guest")).ResponseAsync);
    }


    [TestMethod]
    [DataRow(0L, "MatchesFailureStatusCode")]
    [DataRow(-1L, "MatchesFailureStatusCode")]
    [DataRow(0L, "MatchesFailureStatusDetail")]
    [DataRow(-1L, "MatchesFailureStatusDetail")]
    public async Task RespondToFriendRequest_InvalidIdentifier_MatchesExpectedValuesAsync(
        long requestId,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        var request = new RespondToFriendRequestRequest
        {
            RequestId = requestId,
            Accept = true
        };
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RespondToFriendRequestAsync(request, Options("guest")).ResponseAsync);
        observations["MatchesFailureStatusCode"] = (
            (object? )(StatusCode.InvalidArgument),
            (object? )(failure.StatusCode));
        observations["MatchesFailureStatusDetail"] = (
            (object? )("The friend request identifier must be positive."),
            (object? )(failure.Status.Detail));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("search", "read", StatusCode.Unavailable)]
    [DataRow("search", "transientRead", StatusCode.Unavailable)]
    [DataRow("send", "save", StatusCode.Unavailable)]
    [DataRow("send", "transientSave", StatusCode.Unavailable)]
    [DataRow("respond", "conflict", StatusCode.Aborted)]
    [DataRow("incoming", "read", StatusCode.Unavailable)]
    [DataRow("sent", "read", StatusCode.Unavailable)]
    [DataRow("cancel", "read", StatusCode.Unavailable)]
    [DataRow("search", "argument", StatusCode.Unknown)]
    [DataRow("respond", "range", StatusCode.Unknown)]
    [DataRow("search", "query", StatusCode.InvalidArgument)]
    public async Task
        FriendOperation_Failure_ThrowsExactlyAsyncInvokeOperationAsyncClientOperationNameAsync(
        string operationName,
        string failureKind,
        StatusCode expectedStatus)
    {
        var service = new FailingFriendService(() => FailAsync(failureKind));
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(
            () => InvokeOperationAsync(client, operationName));
    }


    [TestMethod]
    [DataRow("search", "read", StatusCode.Unavailable)]
    [DataRow("search", "transientRead", StatusCode.Unavailable)]
    [DataRow("send", "save", StatusCode.Unavailable)]
    [DataRow("send", "transientSave", StatusCode.Unavailable)]
    [DataRow("respond", "conflict", StatusCode.Aborted)]
    [DataRow("incoming", "read", StatusCode.Unavailable)]
    [DataRow("sent", "read", StatusCode.Unavailable)]
    [DataRow("cancel", "read", StatusCode.Unavailable)]
    [DataRow("search", "argument", StatusCode.Unknown)]
    [DataRow("respond", "range", StatusCode.Unknown)]
    [DataRow("search", "query", StatusCode.InvalidArgument)]
    public async Task FriendOperation_Failure_MatchesFailureStatusCodeAsync(
        string operationName,
        string failureKind,
        StatusCode expectedStatus)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        var service = new FailingFriendService(() => FailAsync(failureKind));
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => InvokeOperationAsync(client, operationName));
        {
            expectedObservation = (object? )(expectedStatus);
            actualObservation = (object? )(failure.StatusCode);
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("search", "read", StatusCode.Unavailable)]
    [DataRow("search", "transientRead", StatusCode.Unavailable)]
    [DataRow("send", "save", StatusCode.Unavailable)]
    [DataRow("send", "transientSave", StatusCode.Unavailable)]
    [DataRow("respond", "conflict", StatusCode.Aborted)]
    [DataRow("incoming", "read", StatusCode.Unavailable)]
    [DataRow("sent", "read", StatusCode.Unavailable)]
    [DataRow("cancel", "read", StatusCode.Unavailable)]
    [DataRow("search", "argument", StatusCode.Unknown)]
    [DataRow("respond", "range", StatusCode.Unknown)]
    [DataRow("search", "query", StatusCode.InvalidArgument)]
    public async Task FriendOperation_Failure_MatchesServiceInvocationCountAsync(
        string operationName,
        string failureKind,
        StatusCode expectedStatus)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        var service = new FailingFriendService(() => FailAsync(failureKind));
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => InvokeOperationAsync(client, operationName));
        {
            expectedObservation = (object? )(1);
            actualObservation = (object? )(service.InvocationCount);
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("search", "read", StatusCode.Unavailable)]
    [DataRow("search", "transientRead", StatusCode.Unavailable)]
    [DataRow("send", "save", StatusCode.Unavailable)]
    [DataRow("send", "transientSave", StatusCode.Unavailable)]
    [DataRow("respond", "conflict", StatusCode.Aborted)]
    [DataRow("incoming", "read", StatusCode.Unavailable)]
    [DataRow("sent", "read", StatusCode.Unavailable)]
    [DataRow("cancel", "read", StatusCode.Unavailable)]
    [DataRow("search", "argument", StatusCode.Unknown)]
    [DataRow("respond", "range", StatusCode.Unknown)]
    [DataRow("search", "query", StatusCode.InvalidArgument)]
    public async Task FriendOperation_Failure_RejectsDetailContainsPrivateStringComparisonAsync(
        string operationName,
        string failureKind,
        StatusCode expectedStatus)
    {
        var service = new FailingFriendService(() => FailAsync(failureKind));
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => InvokeOperationAsync(client, operationName));
        Assert.IsFalse(failure.Status.Detail.Contains("Private", StringComparison.Ordinal));
    }


    [TestMethod]
    [DataRow(StatusCode.Cancelled)]
    [DataRow(StatusCode.PermissionDenied)]
    public async Task
        FriendOperation_GrpcFailure_ThrowsExactlyAsyncInvokeOperationAsyncClientSearchAsync(
        StatusCode status)
    {
        var service = new FailingFriendService(
            () => throw new RpcException(new Status(status, "Controlled failure.")));
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(
            () => InvokeOperationAsync(client, "search"));
    }


    [TestMethod]
    [DataRow(StatusCode.Cancelled, "MatchesFailureStatusCode")]
    [DataRow(StatusCode.PermissionDenied, "MatchesFailureStatusCode")]
    [DataRow(StatusCode.Cancelled, "MatchesFailureStatusDetail")]
    [DataRow(StatusCode.PermissionDenied, "MatchesFailureStatusDetail")]
    [DataRow(StatusCode.Cancelled, "MatchesServiceInvocationCount")]
    [DataRow(StatusCode.PermissionDenied, "MatchesServiceInvocationCount")]
    public async Task FriendOperation_GrpcFailure_MatchesExpectedValuesAsync(
        StatusCode status,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var service = new FailingFriendService(
            () => throw new RpcException(new Status(status, "Controlled failure.")));
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new FriendDirectory.FriendDirectoryClient(channel);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => InvokeOperationAsync(client, "search"));
        observations["MatchesFailureStatusCode"] = (
            (object? )(status),
            (object? )(failure.StatusCode));
        observations["MatchesFailureStatusDetail"] = (
            (object? )("Controlled failure."),
            (object? )(failure.Status.Detail));
        observations["MatchesServiceInvocationCount"] = (
            (object? )(1),
            (object? )(service.InvocationCount));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static Task FailAsync(string failureKind)
    {
        switch (failureKind)
        {
            case "read":
                throw new FriendTestDatabaseException(false);
            case "transientRead":
                throw new FriendTestDatabaseException(true);
            case "save":
                throw new DbUpdateException("Private persistence detail.");
            case "transientSave":
                throw new DbUpdateException(
                    "Private persistence detail.",
                    new FriendTestDatabaseException(true));
            case "conflict":
                throw new DbUpdateConcurrencyException("Private concurrency detail.");
            case "argument":
                throw new ArgumentException("Private dependency detail.", "configuration");
            case "range":
                throw new ArgumentOutOfRangeException(
                    "configuration",
                    "Private dependency detail.");
            case "query":
                throw new ArgumentException("Private argument detail.", "query");
            default:
                throw new ArgumentOutOfRangeException(nameof(failureKind));
        }
    }


    private static Task InvokeOperationAsync(
        FriendDirectory.FriendDirectoryClient client,
        string operationName)
    {
        CallOptions options = Options("host");
        return operationName switch
        {
            "search" => client.SearchUsersAsync(
                new SearchUsersRequest { Query = "Al" },
                options).ResponseAsync,
            "send" => client.SendFriendRequestAsync(
                new SendFriendRequestRequest { RecipientUserId = 2 },
                options).ResponseAsync,
            "respond" => client.RespondToFriendRequestAsync(
                new RespondToFriendRequestRequest { RequestId = 1, Accept = true },
                options).ResponseAsync,
            "incoming" => client.GetIncomingFriendRequestsAsync(
                new GetIncomingFriendRequestsRequest(),
                options).ResponseAsync,
            "sent" => client.ListFriendRequestsBySenderAsync(
                new ListFriendRequestsBySenderRequest(),
                options).ResponseAsync,
            "cancel" => client.CancelFriendRequestAsync(
                new CancelFriendRequestRequest { RequestId = 1 },
                options).ResponseAsync,
            _ => throw new ArgumentOutOfRangeException(nameof(operationName))};
    }


    private static CallOptions Options(string token)
    {
        return new CallOptions(
            new Metadata { { "authorization", $"Bearer {token}" } },
            DateTime.UtcNow.AddSeconds(TestTimeoutSeconds));
    }
}