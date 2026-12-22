using System.Globalization;
using System.Reflection;

using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Social.Services;
using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Social.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class FriendRequestsViewModelTests
{
    [TestMethod]
    public async Task Dispose_PendingInitialLoad_CancelsRequestAndIgnoresLateResultsAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        var pending = new TaskCompletionSource<GetIncomingFriendRequestsResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubFriendClient { IncomingResponse = pending.Task };
        using var viewModel = new FriendRequestsViewModel(navigation,
            client);
        string previousStatus = viewModel.StatusMessage;
        var response = new GetIncomingFriendRequestsResponse();
        response.Requests.Add(new IncomingFriendRequest
        {
            RequestId = 3,
            RequesterUserId = 2,
            RequesterUserName = "player"
        });

        // Act
        viewModel.Dispose();
        pending.SetResult(response);
        await viewModel.Initialization;

        // Assert
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
        Assert.AreEqual(0, viewModel.Requests.Count);
        Assert.AreEqual(previousStatus, viewModel.StatusMessage);
    }

    [TestMethod]
    [DataRow(true, FriendRequestResponseStatus.Accepted, "FriendRequests_Msg_Accepted")]
    [DataRow(false, FriendRequestResponseStatus.Rejected, "FriendRequests_Msg_Rejected")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyFriends, "FriendRequests_Msg_AlreadyFriends")]
    [DataRow(true, FriendRequestResponseStatus.NotFound, "FriendRequests_Msg_Stale")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyProcessed, "FriendRequests_Msg_Stale")]
    public async Task Respond_ConfirmedOrStale_RemovesRequestAsync(bool accept,
        FriendRequestResponseStatus status, string messageKey)
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            ResponseStatus = status
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            client);
        await viewModel.Initialization;
        IncomingFriendRequestViewModel request = viewModel.Requests.Single();

        // Act
        await CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand, null);

        // Assert
        Assert.AreEqual(3L, client.LastRespondedRequestId);
        Assert.AreEqual(accept, client.LastAcceptDecision);
        Assert.HasCount(0, viewModel.Requests);
        Assert.AreEqual(Localize(messageKey), viewModel.StatusMessage);
        Assert.IsTrue(request.CanRespond);
        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    public async Task Refresh_UpdatedResponses_ReplacesIncomingAndSentRequestsAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            SentResponse = Task.FromResult(CreateSentResponse(7))
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            client);
        await viewModel.Initialization;
        long firstIncomingId = viewModel.Requests.Single().RequestId;
        long firstSentId = viewModel.Sent.Requests.Single().RequestId;
        client.IncomingResponse = Task.FromResult(CreateIncomingResponse(4));
        client.SentResponse = Task.FromResult(CreateSentResponse(8));

        // Act
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        // Assert
        Assert.AreEqual(3L, firstIncomingId);
        Assert.AreEqual(7L, firstSentId);
        Assert.AreEqual(4L, viewModel.Requests.Single().RequestId);
        Assert.AreEqual(8L, viewModel.Sent.Requests.Single().RequestId);
        CollectionAssert.AreEqual(new[] { string.Empty, string.Empty }, client.PageTokens);
        Assert.AreEqual(string.Empty, viewModel.StatusMessage);
        Assert.IsFalse(viewModel.IsLoading);
    }

    [TestMethod]
    public async Task Refresh_MissingClient_ShowsLocalizedServiceErrorAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            null);
        await viewModel.Initialization;
        string initialStatus = viewModel.StatusMessage;

        // Act
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        // Assert
        Assert.AreEqual(Localize("FriendRequests_Err_Service"), initialStatus);
        Assert.AreEqual(initialStatus, viewModel.StatusMessage);
        Assert.HasCount(0, viewModel.Requests);
        Assert.HasCount(0, viewModel.Sent.Requests);
        Assert.IsFalse(viewModel.IsLoading);
        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Dispose_PendingResponse_CancelsAndIgnoresLateConfirmationAsync(bool accept)
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<RespondToFriendRequestResponse> pending =
            new TaskCompletionSource<RespondToFriendRequestResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            Response = pending.Task
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            client);
        await viewModel.Initialization;
        IncomingFriendRequestViewModel request = viewModel.Requests.Single();
        Task command = CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand, null);
        string previousStatus = viewModel.StatusMessage;

        // Act
        viewModel.Dispose();
        pending.SetResult(new RespondToFriendRequestResponse
        {
            Status = accept
                ? FriendRequestResponseStatus.Accepted : FriendRequestResponseStatus.Rejected
        });
        await command;

        // Assert
        Assert.AreEqual(3L, client.LastRespondedRequestId);
        Assert.AreEqual(accept, client.LastAcceptDecision);
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
        Assert.AreSame(request, viewModel.Requests.Single());
        Assert.AreEqual(previousStatus, viewModel.StatusMessage);
        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    public async Task Dispose_PendingSentLoad_CancelsAndIgnoresLateResultsAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<ListFriendRequestsBySenderResponse> pending =
            new TaskCompletionSource<ListFriendRequestsBySenderResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient { SentResponse = pending.Task };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            client);
        string previousStatus = viewModel.Sent.StatusMessage;

        // Act
        viewModel.Dispose();
        pending.SetResult(CreateSentResponse(7));
        await viewModel.Initialization;

        // Assert
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
        Assert.HasCount(0, viewModel.Sent.Requests);
        Assert.AreEqual(previousStatus, viewModel.Sent.StatusMessage);
        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }

    private static GetIncomingFriendRequestsResponse CreateIncomingResponse(long requestId)
    {
        GetIncomingFriendRequestsResponse response = new GetIncomingFriendRequestsResponse();
        response.Requests.Add(new IncomingFriendRequest
        {
            RequestId = requestId,
            RequesterUserId = 2,
            RequesterUserName = "Player"
        });
        return response;
    }

    private static ListFriendRequestsBySenderResponse CreateSentResponse(long requestId)
    {
        ListFriendRequestsBySenderResponse response = new ListFriendRequestsBySenderResponse();
        response.Requests.Add(new OutgoingFriendRequest
        {
            RequestId = requestId,
            RecipientUserId = 4,
            RecipientUserName = "Recipient"
        });
        return response;
    }

    private static string Localize(string key)
    {
        return Resources.ResourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
    }
}
