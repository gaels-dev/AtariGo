using Grpc.Core;

using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Tests.Features.Social.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Social.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class SentFriendRequestsViewModelTests
{
    [TestMethod]
    public async Task LoadAsync_Refresh_ReplacesPreviousRequestsAsync()
    {
        var client = new StubFriendClient();
        client.SentResponse = Task.FromResult(CreateResponse(1));
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        client.SentResponse = Task.FromResult(CreateResponse(3));

        await viewModel.LoadAsync();

        Assert.AreSequenceEqual(
            new[] { 3L },
            viewModel.Requests.Select(request => request.RequestId).ToArray());
    }

    [TestMethod]
    [DataRow(CancelFriendRequestStatus.Cancelled)]
    [DataRow(CancelFriendRequestStatus.NoLongerPending)]
    public async Task
        Cancel_ConfirmedOrStale_RemovesPendingRowAsync(CancelFriendRequestStatus status)
    {
        var client = new StubFriendClient
        {
            SentResponse = Task.FromResult(CreateResponse(1)),
            CancelStatus = status
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();

        await CommandExecution.ExecuteAsync(viewModel.Requests[0].CancelCommand, null);

        Assert.IsEmpty(viewModel.Requests);
    }

    [TestMethod]
    [DataRow(CancelFriendRequestStatus.Cancelled)]
    [DataRow(CancelFriendRequestStatus.NoLongerPending)]
    public async Task
        Cancel_ConfirmedOrStale_ShowsStatusAsync(CancelFriendRequestStatus status)
    {
        var client = new StubFriendClient
        {
            SentResponse = Task.FromResult(CreateResponse(1)),
            CancelStatus = status
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();

        await CommandExecution.ExecuteAsync(viewModel.Requests[0].CancelCommand, null);

        Assert.IsFalse(string.IsNullOrEmpty(viewModel.StatusMessage));
    }

    [TestMethod]
    public async Task Cancel_ConnectionFailure_PreservesPendingRowAsync()
    {
        var client = new StubFriendClient
        {
            SentResponse = Task.FromResult(CreateResponse(1)),
            CancelResponse = Task.FromException<CancelFriendRequestResponse>(new RpcException(
                new Status(StatusCode.Unavailable, "Test outage")))
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();

        await CommandExecution.ExecuteAsync(viewModel.Requests[0].CancelCommand, null);

        Assert.HasCount(1, viewModel.Requests);
    }

    [TestMethod]
    public async Task Cancel_ConnectionFailure_ShowsErrorAsync()
    {
        var client = new StubFriendClient
        {
            SentResponse = Task.FromResult(CreateResponse(1)),
            CancelResponse = Task.FromException<CancelFriendRequestResponse>(new RpcException(
                new Status(StatusCode.Unavailable, "Test outage")))
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();

        await CommandExecution.ExecuteAsync(viewModel.Requests[0].CancelCommand, null);

        Assert.IsFalse(string.IsNullOrEmpty(viewModel.StatusMessage));
    }

    [TestMethod]
    public async Task Dispose_PendingLoad_CancelsRequestAsync()
    {
        var pending = new TaskCompletionSource<ListFriendRequestsBySenderResponse>();
        var client = new StubFriendClient { SentResponse = pending.Task };
        using var viewModel = new SentFriendRequestsViewModel(client);
        Task loading = viewModel.LoadAsync();

        viewModel.Dispose();
        pending.SetResult(CreateResponse(1));
        await loading;

        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task Dispose_PendingLoad_IgnoresLateRowsAsync()
    {
        var pending = new TaskCompletionSource<ListFriendRequestsBySenderResponse>();
        var client = new StubFriendClient { SentResponse = pending.Task };
        using var viewModel = new SentFriendRequestsViewModel(client);
        Task loading = viewModel.LoadAsync();

        viewModel.Dispose();
        pending.SetResult(CreateResponse(1));
        await loading;

        Assert.IsEmpty(viewModel.Requests);
    }

    [TestMethod]
    public async Task Dispose_PendingLoad_PreservesStatusAsync()
    {
        var pending = new TaskCompletionSource<ListFriendRequestsBySenderResponse>();
        var client = new StubFriendClient { SentResponse = pending.Task };
        using var viewModel = new SentFriendRequestsViewModel(client);
        Task loading = viewModel.LoadAsync();
        string previousStatus = viewModel.StatusMessage;

        viewModel.Dispose();
        pending.SetResult(CreateResponse(1));
        await loading;

        Assert.AreEqual(previousStatus, viewModel.StatusMessage);
    }

    [TestMethod]
    public async Task Dispose_PendingCancellation_CancelsRequestAsync()
    {
        var pending = new TaskCompletionSource<CancelFriendRequestResponse>();
        var client = new StubFriendClient
        {
            SentResponse = Task.FromResult(CreateResponse(1)),
            CancelResponse = pending.Task
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        Task command = CommandExecution.ExecuteAsync(viewModel.Requests[0].CancelCommand, null);

        viewModel.Dispose();
        pending.SetResult(new CancelFriendRequestResponse
        {
            Status = CancelFriendRequestStatus.Cancelled
        });
        await command;

        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task Dispose_PendingCancellation_PreservesPendingRowAsync()
    {
        var pending = new TaskCompletionSource<CancelFriendRequestResponse>();
        var client = new StubFriendClient
        {
            SentResponse = Task.FromResult(CreateResponse(1)),
            CancelResponse = pending.Task
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        Task command = CommandExecution.ExecuteAsync(viewModel.Requests[0].CancelCommand, null);

        viewModel.Dispose();
        pending.SetResult(new CancelFriendRequestResponse
        {
            Status = CancelFriendRequestStatus.Cancelled
        });
        await command;

        Assert.HasCount(1, viewModel.Requests);
    }

    [TestMethod]
    public async Task Dispose_PendingCancellation_IgnoresLateStatusAsync()
    {
        var pending = new TaskCompletionSource<CancelFriendRequestResponse>();
        var client = new StubFriendClient
        {
            SentResponse = Task.FromResult(CreateResponse(1)),
            CancelResponse = pending.Task
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        Task command = CommandExecution.ExecuteAsync(viewModel.Requests[0].CancelCommand, null);
        string previousStatus = viewModel.StatusMessage;

        viewModel.Dispose();
        pending.SetResult(new CancelFriendRequestResponse
        {
            Status = CancelFriendRequestStatus.Cancelled
        });
        await command;

        Assert.AreEqual(previousStatus, viewModel.StatusMessage);
    }

    private static ListFriendRequestsBySenderResponse CreateResponse(long requestId)
    {
        var response = new ListFriendRequestsBySenderResponse();
        response.Requests.Add(new OutgoingFriendRequest
        {
            RequestId = requestId,
            RecipientUserId = 2,
            RecipientUserName = "Player"
        });
        return response;
    }
}
