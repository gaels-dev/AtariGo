using Grpc.Core;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class SentFriendRequestsViewModelTests
{
    [TestMethod]
    public async Task LoadMore_TwoPages_AcceptsHadNextPageAsync()
    {
        var client = new StubFriendClient();
        client.SentPages.Enqueue(CreatePage(1, "next"));
        client.SentPages.Enqueue(CreatePage(2, string.Empty));
        client.SentPages.Enqueue(CreatePage(3, string.Empty));
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        bool hadNextPage = viewModel.CanLoadMore;
        await CommandExecution.ExecuteAsync(viewModel.LoadMoreCommand, null);
        int loadedCount = viewModel.Requests.Count;
        await viewModel.LoadAsync();
        Assert.IsTrue(hadNextPage);
    }


    [TestMethod]
    [DataRow("MatchesLoadedCount")]
    [DataRow("MatchesViewModelRequestsRequestId")]
    public async Task LoadMore_TwoPages_MatchesExpectedValuesAsync(string observationName)
    {
        var client = new StubFriendClient();
        client.SentPages.Enqueue(CreatePage(1, "next"));
        client.SentPages.Enqueue(CreatePage(2, string.Empty));
        client.SentPages.Enqueue(CreatePage(3, string.Empty));
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        bool hadNextPage = viewModel.CanLoadMore;
        await CommandExecution.ExecuteAsync(viewModel.LoadMoreCommand, null);
        int loadedCount = viewModel.Requests.Count;
        await viewModel.LoadAsync();
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesLoadedCount" => ((object? )(2), (object? )(loadedCount)),
            "MatchesViewModelRequestsRequestId" => (
                (object? )(3L),
                (object? )(viewModel.Requests[0].RequestId)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task LoadMore_TwoPages_HasCountAsync()
    {
        var client = new StubFriendClient();
        client.SentPages.Enqueue(CreatePage(1, "next"));
        client.SentPages.Enqueue(CreatePage(2, string.Empty));
        client.SentPages.Enqueue(CreatePage(3, string.Empty));
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        bool hadNextPage = viewModel.CanLoadMore;
        await CommandExecution.ExecuteAsync(viewModel.LoadMoreCommand, null);
        int loadedCount = viewModel.Requests.Count;
        await viewModel.LoadAsync();
        Assert.HasCount(1, viewModel.Requests);
    }


    [TestMethod]
    public async Task LoadMore_TwoPages_RejectsViewModelCanLoadMoreAsync()
    {
        var client = new StubFriendClient();
        client.SentPages.Enqueue(CreatePage(1, "next"));
        client.SentPages.Enqueue(CreatePage(2, string.Empty));
        client.SentPages.Enqueue(CreatePage(3, string.Empty));
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        bool hadNextPage = viewModel.CanLoadMore;
        await CommandExecution.ExecuteAsync(viewModel.LoadMoreCommand, null);
        int loadedCount = viewModel.Requests.Count;
        await viewModel.LoadAsync();
        Assert.IsFalse(viewModel.CanLoadMore);
    }


    [TestMethod]
    public async Task LoadMore_TwoPages_MatchesClientPageTokens5Async()
    {
        var client = new StubFriendClient();
        client.SentPages.Enqueue(CreatePage(1, "next"));
        client.SentPages.Enqueue(CreatePage(2, string.Empty));
        client.SentPages.Enqueue(CreatePage(3, string.Empty));
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        bool hadNextPage = viewModel.CanLoadMore;
        await CommandExecution.ExecuteAsync(viewModel.LoadMoreCommand, null);
        int loadedCount = viewModel.Requests.Count;
        await viewModel.LoadAsync();
        CollectionAssert.AreEqual(new[] { "", "next", "" }, client.PageTokens);
    }


    [TestMethod]
    [DataRow(CancelFriendRequestStatus.Cancelled)]
    [DataRow(CancelFriendRequestStatus.NoLongerPending)]
    public async Task Cancel_ConfirmedOrStale_HasCountAsync(CancelFriendRequestStatus status)
    {
        var client = new StubFriendClient
        {
            SentResponse = Task.FromResult(CreatePage(1, string.Empty)),
            CancelStatus = status
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        await CommandExecution.ExecuteAsync(viewModel.Requests[0].CancelCommand, null);
        Assert.HasCount(0, viewModel.Requests);
        _ = string.IsNullOrEmpty(viewModel.StatusMessage);
    }


    [TestMethod]
    [DataRow(CancelFriendRequestStatus.Cancelled)]
    [DataRow(CancelFriendRequestStatus.NoLongerPending)]
    public async Task Cancel_ConfirmedOrStale_RejectsIsNullOrEmptyViewModelStatusMessageAsync(
        CancelFriendRequestStatus status)
    {
        var client = new StubFriendClient
        {
            SentResponse = Task.FromResult(CreatePage(1, string.Empty)),
            CancelStatus = status
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        await CommandExecution.ExecuteAsync(viewModel.Requests[0].CancelCommand, null);
        Assert.IsFalse(string.IsNullOrEmpty(viewModel.StatusMessage));
    }


    [TestMethod]
    public async Task Cancel_ConnectionFailure_HasCountAsync()
    {
        var client = new StubFriendClient
        {
            SentResponse = Task.FromResult(CreatePage(1, string.Empty)),
            CancelResponse = Task.FromException<CancelFriendRequestResponse>(
                new RpcException(new Status(StatusCode.Unavailable, "Test outage")))
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        await CommandExecution.ExecuteAsync(viewModel.Requests[0].CancelCommand, null);
        Assert.HasCount(1, viewModel.Requests);
        _ = string.IsNullOrEmpty(viewModel.StatusMessage);
    }


    [TestMethod]
    public async Task Cancel_ConnectionFailure_RejectsIsNullOrEmptyViewModelStatusMessageAsync()
    {
        var client = new StubFriendClient
        {
            SentResponse = Task.FromResult(CreatePage(1, string.Empty)),
            CancelResponse = Task.FromException<CancelFriendRequestResponse>(
                new RpcException(new Status(StatusCode.Unavailable, "Test outage")))
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        await CommandExecution.ExecuteAsync(viewModel.Requests[0].CancelCommand, null);
        Assert.IsFalse(string.IsNullOrEmpty(viewModel.StatusMessage));
    }


    [TestMethod]
    public async Task Dispose_PendingLoad_AcceptsClientRequestTokenIsCancellationRequestedAsync()
    {
        var pending = new TaskCompletionSource<ListFriendRequestsBySenderResponse>();
        var client = new StubFriendClient
        {
            SentResponse = pending.Task
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        Task loading = viewModel.LoadAsync();
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(CreatePage(1, string.Empty));
        await loading;
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }


    [TestMethod]
    public async Task Dispose_PendingLoad_HasCountAsync()
    {
        var pending = new TaskCompletionSource<ListFriendRequestsBySenderResponse>();
        var client = new StubFriendClient
        {
            SentResponse = pending.Task
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        Task loading = viewModel.LoadAsync();
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(CreatePage(1, string.Empty));
        await loading;
        Assert.HasCount(0, viewModel.Requests);
    }


    [TestMethod]
    public async Task Dispose_PendingLoad_MatchesViewModelStatusMessageAsync()
    {
        var pending = new TaskCompletionSource<ListFriendRequestsBySenderResponse>();
        var client = new StubFriendClient
        {
            SentResponse = pending.Task
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        Task loading = viewModel.LoadAsync();
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(CreatePage(1, string.Empty));
        await loading;
        Assert.AreEqual(previousStatus, viewModel.StatusMessage);
    }


    [TestMethod]
    public async Task
        Dispose_PendingCancellation_AcceptsClientRequestTokenIsCancellationRequestedAsync()
    {
        var pending = new TaskCompletionSource<CancelFriendRequestResponse>();
        var client = new StubFriendClient
        {
            SentResponse = Task.FromResult(CreatePage(1, string.Empty)),
            CancelResponse = pending.Task
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        Task command = CommandExecution.ExecuteAsync(viewModel.Requests[0].CancelCommand, null);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(
            new CancelFriendRequestResponse { Status = CancelFriendRequestStatus.Cancelled });
        await command;
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }


    [TestMethod]
    public async Task Dispose_PendingCancellation_HasCountAsync()
    {
        var pending = new TaskCompletionSource<CancelFriendRequestResponse>();
        var client = new StubFriendClient
        {
            SentResponse = Task.FromResult(CreatePage(1, string.Empty)),
            CancelResponse = pending.Task
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        Task command = CommandExecution.ExecuteAsync(viewModel.Requests[0].CancelCommand, null);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(
            new CancelFriendRequestResponse { Status = CancelFriendRequestStatus.Cancelled });
        await command;
        Assert.HasCount(1, viewModel.Requests);
    }


    [TestMethod]
    public async Task Dispose_PendingCancellation_MatchesViewModelStatusMessageAsync()
    {
        var pending = new TaskCompletionSource<CancelFriendRequestResponse>();
        var client = new StubFriendClient
        {
            SentResponse = Task.FromResult(CreatePage(1, string.Empty)),
            CancelResponse = pending.Task
        };
        using var viewModel = new SentFriendRequestsViewModel(client);
        await viewModel.LoadAsync();
        Task command = CommandExecution.ExecuteAsync(viewModel.Requests[0].CancelCommand, null);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(
            new CancelFriendRequestResponse { Status = CancelFriendRequestStatus.Cancelled });
        await command;
        Assert.AreEqual(previousStatus, viewModel.StatusMessage);
    }


    private static ListFriendRequestsBySenderResponse CreatePage(long requestId, string nextToken)
    {
        var page = new ListFriendRequestsBySenderResponse
        {
            NextPageToken = nextToken
        };
        page.Requests.Add(
            new OutgoingFriendRequest {
                RequestId = requestId,
                RecipientUserId = 2,
                RecipientUserName = "Player" });
        return page;
    }
}