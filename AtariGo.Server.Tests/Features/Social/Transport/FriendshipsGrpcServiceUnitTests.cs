using Microsoft.Extensions.Logging.Abstractions;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Features.Social.Application.Friendships;
using AtariGo.Server.Features.Social.Transport;
using AtariGo.Server.Tests.Features.Sessions.Transport;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Social.Transport;

[TestClass]
[TestCategory("Unit")]
public sealed class FriendshipsGrpcServiceUnitTests
{
    [TestMethod]
    [DataRow("read", StatusCode.Unavailable)]
    [DataRow("transientRead", StatusCode.Unavailable)]
    [DataRow("save", StatusCode.Unavailable)]
    [DataRow("transientSave", StatusCode.Unavailable)]
    [DataRow("conflict", StatusCode.Aborted)]
    [DataRow("targetArgument", StatusCode.InvalidArgument)]
    [DataRow("targetRange", StatusCode.InvalidArgument)]
    public async Task RemoveFriendship_DependencyFailure_MapsStatusAsync(
        string failureKind, StatusCode expected)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("remove", cancellation);
        FriendshipsGrpcService service = CreateService(new FailingFriendshipsService(() =>
            Task.FromException<RemoveFriendshipResult?>(SocialTestFailures.Create(failureKind))));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.RemoveFriendship(CreateRequest(), call));

        Assert.AreEqual(expected, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow("read")]
    [DataRow("transientRead")]
    [DataRow("save")]
    [DataRow("transientSave")]
    [DataRow("conflict")]
    [DataRow("targetArgument")]
    [DataRow("targetRange")]
    public async Task RemoveFriendship_DependencyFailure_HidesPrivateDetailsAsync(
        string failureKind)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("remove", cancellation);
        FriendshipsGrpcService service = CreateService(new FailingFriendshipsService(() =>
            Task.FromException<RemoveFriendshipResult?>(SocialTestFailures.Create(failureKind))));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.RemoveFriendship(CreateRequest(), call));

        Assert.IsFalse(failure?.Status.Detail.Contains("Private", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task RemoveFriendship_DependencyFailure_DoesNotRetryAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("remove", cancellation);
        FailingFriendshipsService dependency = new FailingFriendshipsService(() =>
            Task.FromException<RemoveFriendshipResult?>(SocialTestFailures.Create("save")));
        FriendshipsGrpcService service = CreateService(dependency);

        await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.RemoveFriendship(CreateRequest(), call));

        Assert.AreEqual(1, dependency.InvocationCount);
    }

    [TestMethod]
    [DataRow(StatusCode.Cancelled)]
    [DataRow(StatusCode.PermissionDenied)]
    public async Task RemoveFriendship_RpcFailure_PreservesStatusAsync(StatusCode expected)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("remove", cancellation);
        FriendshipsGrpcService service = CreateService(new FailingFriendshipsService(() =>
            Task.FromException<RemoveFriendshipResult?>(new RpcException(
                new Status(expected, "Controlled failure.")))));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.RemoveFriendship(CreateRequest(), call));

        Assert.AreEqual(expected, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow(StatusCode.Cancelled)]
    [DataRow(StatusCode.PermissionDenied)]
    public async Task RemoveFriendship_RpcFailure_PreservesMessageAsync(StatusCode status)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("remove", cancellation);
        FriendshipsGrpcService service = CreateService(new FailingFriendshipsService(() =>
            Task.FromException<RemoveFriendshipResult?>(new RpcException(
                new Status(status, "Controlled failure.")))));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.RemoveFriendship(CreateRequest(), call));

        Assert.AreEqual("Controlled failure.", failure?.Status.Detail);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RemoveFriendship_RejectedCredential_ReturnsUnauthenticatedAsync(bool missing)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("remove", cancellation);
        if (missing)
        {
            call.RequestHeaders.Clear();
        }
        FriendshipsGrpcService service = CreateService(new FailingFriendshipsService(() =>
            Task.FromResult<RemoveFriendshipResult?>(null)));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.RemoveFriendship(CreateRequest(), call));

        Assert.AreEqual(StatusCode.Unauthenticated, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(1)]
    public async Task RemoveFriendship_InvalidTarget_ReturnsInvalidArgumentAsync(int target)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("remove", cancellation);
        Exception invalidTarget = target <= 0
            ? new ArgumentOutOfRangeException("friendUserId")
            : new ArgumentException("Cannot remove self.", "friendUserId");
        FriendshipsGrpcService service = CreateService(new FailingFriendshipsService(() =>
            Task.FromException<RemoveFriendshipResult?>(invalidTarget)));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.RemoveFriendship(new RemoveFriendshipRequest { FriendUserId = target }, call));

        Assert.AreEqual(StatusCode.InvalidArgument, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow(RemoveFriendshipResult.Removed, RemoveFriendshipStatus.Removed)]
    [DataRow(RemoveFriendshipResult.NotFriends, RemoveFriendshipStatus.AlreadyAbsent)]
    public async Task RemoveFriendship_ServiceResult_MapsStatusAsync(
        RemoveFriendshipResult result, RemoveFriendshipStatus expected)
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        SessionTestCall call = new SessionTestCall("remove", cancellation);
        FriendshipsGrpcService service = CreateService(new FailingFriendshipsService(() =>
            Task.FromResult<RemoveFriendshipResult?>(result)));

        RemoveFriendshipResponse response = await service.RemoveFriendship(CreateRequest(), call);

        Assert.AreEqual(expected, response.Status);
    }

    private static RemoveFriendshipRequest CreateRequest()
    {
        return new RemoveFriendshipRequest { FriendUserId = 2 };
    }

    private static FriendshipsGrpcService CreateService(IFriendshipsService dependency)
    {
        return new FriendshipsGrpcService(dependency,
            NullLogger<FriendshipsGrpcService>.Instance);
    }
}
