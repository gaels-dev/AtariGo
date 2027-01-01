using Microsoft.Extensions.Logging.Abstractions;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Features.Social.Application.Friends;
using AtariGo.Server.Features.Social.Transport;
using AtariGo.Server.Tests.Features.Sessions.Transport;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Social.Transport;

[TestClass]
[TestCategory("Unit")]
public sealed class FriendDirectoryGrpcServiceUnitTests
{
    [TestMethod]
    [DataRow("search", "read", StatusCode.Unavailable)]
    [DataRow("search", "transientRead", StatusCode.Unavailable)]
    [DataRow("send", "save", StatusCode.Unavailable)]
    [DataRow("send", "transientSave", StatusCode.Unavailable)]
    [DataRow("respond", "conflict", StatusCode.Aborted)]
    [DataRow("incoming", "read", StatusCode.Unavailable)]
    [DataRow("sent", "read", StatusCode.Unavailable)]
    [DataRow("cancel", "read", StatusCode.Unavailable)]
    [DataRow("search", "query", StatusCode.InvalidArgument)]
    public async Task FriendOperation_DependencyFailure_MapsStatusAsync(
        string operation, string failureKind, StatusCode expected)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall(operation, cancellation);
        FriendDirectoryGrpcService service = CreateService(new FailingFriendService(() =>
            Task.FromException(SocialTestFailures.Create(failureKind))));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            InvokeAsync(service, call, operation));

        Assert.AreEqual(expected, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow("search", "read")]
    [DataRow("search", "transientRead")]
    [DataRow("send", "save")]
    [DataRow("send", "transientSave")]
    [DataRow("respond", "conflict")]
    [DataRow("incoming", "read")]
    [DataRow("sent", "read")]
    [DataRow("cancel", "read")]
    [DataRow("search", "query")]
    public async Task FriendOperation_DependencyFailure_HidesPrivateDetailsAsync(
        string operation, string failureKind)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall(operation, cancellation);
        FriendDirectoryGrpcService service = CreateService(new FailingFriendService(() =>
            Task.FromException(SocialTestFailures.Create(failureKind))));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            InvokeAsync(service, call, operation));

        Assert.IsFalse(failure?.Status.Detail.Contains("Private", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("send", "save")]
    [DataRow("respond", "conflict")]
    public async Task FriendMutation_DependencyFailure_DoesNotRetryAsync(
        string operation, string failureKind)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall(operation, cancellation);
        FailingFriendService dependency = new FailingFriendService(() =>
            Task.FromException(SocialTestFailures.Create(failureKind)));
        FriendDirectoryGrpcService service = CreateService(dependency);

        await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            InvokeAsync(service, call, operation));

        Assert.AreEqual(1, dependency.InvocationCount);
    }

    [TestMethod]
    [DataRow(StatusCode.Cancelled)]
    [DataRow(StatusCode.PermissionDenied)]
    public async Task FriendOperation_RpcFailure_PreservesStatusAsync(StatusCode expected)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("search", cancellation);
        FriendDirectoryGrpcService service = CreateService(new FailingFriendService(() =>
            Task.FromException(new RpcException(new Status(expected, "Controlled failure.")))));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            InvokeAsync(service, call, "search"));

        Assert.AreEqual(expected, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow(StatusCode.Cancelled)]
    [DataRow(StatusCode.PermissionDenied)]
    public async Task FriendOperation_RpcFailure_PreservesMessageAsync(StatusCode status)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("search", cancellation);
        FriendDirectoryGrpcService service = CreateService(new FailingFriendService(() =>
            Task.FromException(new RpcException(new Status(status, "Controlled failure.")))));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            InvokeAsync(service, call, "search"));

        Assert.AreEqual("Controlled failure.", failure?.Status.Detail);
    }

    [TestMethod]
    public async Task ListRequests_InvalidFilter_ReturnsInvalidArgumentAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("sent", cancellation);
        FriendDirectoryGrpcService service = CreateService(new FailingFriendService(() =>
            Task.CompletedTask));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.ListFriendRequestsBySender(new ListFriendRequestsBySenderRequest
            {
                Filter = (FriendRequestFilter)999
            }, call));

        Assert.AreEqual(StatusCode.InvalidArgument, failure?.StatusCode);
    }

    [TestMethod]
    public async Task ListRequests_InvalidSessionResult_ReturnsUnauthenticatedAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("sent", cancellation);
        FriendDirectoryGrpcService service = CreateService(new FailingFriendService(() =>
            Task.CompletedTask));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            InvokeAsync(service, call, "sent"));

        Assert.AreEqual(StatusCode.Unauthenticated, failure?.StatusCode);
    }

    [TestMethod]
    public async Task CancelRequest_MissingCredential_ReturnsUnauthenticatedAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("cancel", cancellation);
        call.RequestHeaders.Clear();
        FriendDirectoryGrpcService service = CreateService(new FailingFriendService(() =>
            Task.CompletedTask));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            InvokeAsync(service, call, "cancel"));

        Assert.AreEqual(StatusCode.Unauthenticated, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow(0L)]
    [DataRow(-1L)]
    public async Task RespondToRequest_InvalidIdentifier_ReturnsInvalidArgumentAsync(long requestId)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("respond", cancellation);
        FriendDirectoryGrpcService service = CreateService(new FailingFriendService(() =>
            Task.FromException(new ArgumentOutOfRangeException("command.RequestId"))));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.RespondToFriendRequest(new RespondToFriendRequestRequest
            {
                RequestId = requestId, Accept = true
            }, call));

        Assert.AreEqual(StatusCode.InvalidArgument, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow(0L)]
    [DataRow(-1L)]
    public async Task RespondToRequest_InvalidIdentifier_ReturnsSafeMessageAsync(long requestId)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("respond", cancellation);
        FriendDirectoryGrpcService service = CreateService(new FailingFriendService(() =>
            Task.FromException(new ArgumentOutOfRangeException("command.RequestId"))));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.RespondToFriendRequest(new RespondToFriendRequestRequest
            {
                RequestId = requestId, Accept = true
            }, call));

        Assert.AreEqual("The friend request identifier must be positive.", failure?.Status.Detail);
    }

    [TestMethod]
    [DataRow(CancelFriendRequestResult.Cancelled, CancelFriendRequestStatus.Cancelled)]
    [DataRow(CancelFriendRequestResult.NoLongerPending, CancelFriendRequestStatus.NoLongerPending)]
    public async Task CancelRequest_ServiceResult_MapsStatusAsync(
        CancelFriendRequestResult result, CancelFriendRequestStatus expected)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("cancel", cancellation);
        FailingFriendService dependency = new FailingFriendService(() => Task.CompletedTask)
        {
            CancellationResult = result
        };
        FriendDirectoryGrpcService service = CreateService(dependency);

        CancelFriendRequestResponse response = await service.CancelFriendRequest(
            new CancelFriendRequestRequest { RequestId = 1 }, call);

        Assert.AreEqual(expected, response.Status);
    }

    private static FriendDirectoryGrpcService CreateService(IFriendService dependency)
    {
        return new FriendDirectoryGrpcService(dependency,
            NullLogger<FriendDirectoryGrpcService>.Instance);
    }

    private static Task InvokeAsync(
        FriendDirectoryGrpcService service, SessionTestCall call, string operation)
    {
        return operation switch
        {
            "search" => service.SearchUsers(new SearchUsersRequest { Query = "Al" }, call),
            "send" => service.SendFriendRequest(new SendFriendRequestRequest
            {
                RecipientUserId = 2
            }, call),
            "respond" => service.RespondToFriendRequest(new RespondToFriendRequestRequest
            {
                RequestId = 1, Accept = true
            }, call),
            "incoming" => service.GetIncomingFriendRequests(
                new GetIncomingFriendRequestsRequest(), call),
            "sent" => service.ListFriendRequestsBySender(
                new ListFriendRequestsBySenderRequest(), call),
            "cancel" => service.CancelFriendRequest(
                new CancelFriendRequestRequest { RequestId = 1 }, call),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
    }
}
