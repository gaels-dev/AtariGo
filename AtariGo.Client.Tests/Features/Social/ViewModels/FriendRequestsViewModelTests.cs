using System.Globalization;
using System.Reflection;

using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Social.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Social.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class FriendRequestsViewModelTests
{
    [TestMethod]
    public async Task Dispose_PendingInitialLoad_CancelsRequestAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        var pending = new TaskCompletionSource<GetIncomingFriendRequestsResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubFriendClient { IncomingResponse = pending.Task };
        using var viewModel = new FriendRequestsViewModel(navigation,
            client);

        var response = new GetIncomingFriendRequestsResponse();
        response.Requests.Add(new IncomingFriendRequest
        {
            RequestId = 3,
            RequesterUserId = 2,
            RequesterUserName = "player"
        });

        viewModel.Dispose();
        pending.SetResult(response);
        await viewModel.Initialization;

        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task Dispose_PendingInitialLoad_IgnoresLateRequestsAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        var pending = new TaskCompletionSource<GetIncomingFriendRequestsResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubFriendClient { IncomingResponse = pending.Task };
        using var viewModel = new FriendRequestsViewModel(navigation,
            client);

        var response = new GetIncomingFriendRequestsResponse();
        response.Requests.Add(new IncomingFriendRequest
        {
            RequestId = 3,
            RequesterUserId = 2,
            RequesterUserName = "player"
        });

        viewModel.Dispose();
        pending.SetResult(response);
        await viewModel.Initialization;

        Assert.AreEqual(0, viewModel.Requests.Count);
    }

    [TestMethod]
    public async Task Dispose_PendingInitialLoad_PreservesStatusAsync()
    {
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

        viewModel.Dispose();
        pending.SetResult(response);
        await viewModel.Initialization;

        Assert.AreEqual(previousStatus, viewModel.StatusMessage);
    }

    [TestMethod]
    [DataRow(true, FriendRequestResponseStatus.Accepted, "FriendRequests_Msg_Accepted")]
    [DataRow(false, FriendRequestResponseStatus.Rejected, "FriendRequests_Msg_Rejected")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyFriends, "FriendRequests_Msg_AlreadyFriends")]
    [DataRow(true, FriendRequestResponseStatus.NotFound, "FriendRequests_Msg_Stale")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyProcessed, "FriendRequests_Msg_Stale")]
    public async Task Respond_ConfirmedOrStale_SendsRequestIdAsync(bool accept,
        FriendRequestResponseStatus status, string messageKey)
    {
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

        await CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand, null);

        Assert.AreEqual(3L, client.LastRespondedRequestId);
    }

    [TestMethod]
    [DataRow(true, FriendRequestResponseStatus.Accepted, "FriendRequests_Msg_Accepted")]
    [DataRow(false, FriendRequestResponseStatus.Rejected, "FriendRequests_Msg_Rejected")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyFriends, "FriendRequests_Msg_AlreadyFriends")]
    [DataRow(true, FriendRequestResponseStatus.NotFound, "FriendRequests_Msg_Stale")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyProcessed, "FriendRequests_Msg_Stale")]
    public async Task Respond_ConfirmedOrStale_SendsDecisionAsync(bool accept,
        FriendRequestResponseStatus status, string messageKey)
    {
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

        await CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand, null);

        Assert.AreEqual(accept, client.LastAcceptDecision);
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

        await CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand, null);

        Assert.HasCount(0, viewModel.Requests);
    }

    [TestMethod]
    [DataRow(true, FriendRequestResponseStatus.Accepted, "FriendRequests_Msg_Accepted")]
    [DataRow(false, FriendRequestResponseStatus.Rejected, "FriendRequests_Msg_Rejected")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyFriends, "FriendRequests_Msg_AlreadyFriends")]
    [DataRow(true, FriendRequestResponseStatus.NotFound, "FriendRequests_Msg_Stale")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyProcessed, "FriendRequests_Msg_Stale")]
    public async Task Respond_ConfirmedOrStale_ShowsStatusAsync(bool accept,
        FriendRequestResponseStatus status, string messageKey)
    {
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

        await CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand, null);

        Assert.AreEqual(Localize(messageKey), viewModel.StatusMessage);
    }

    [TestMethod]
    [DataRow(true, FriendRequestResponseStatus.Accepted, "FriendRequests_Msg_Accepted")]
    [DataRow(false, FriendRequestResponseStatus.Rejected, "FriendRequests_Msg_Rejected")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyFriends, "FriendRequests_Msg_AlreadyFriends")]
    [DataRow(true, FriendRequestResponseStatus.NotFound, "FriendRequests_Msg_Stale")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyProcessed, "FriendRequests_Msg_Stale")]
    public async Task Respond_ConfirmedOrStale_ReleasesRequestCommandAsync(bool accept,
        FriendRequestResponseStatus status, string messageKey)
    {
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

        await CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand, null);

        Assert.IsTrue(request.CanRespond);
    }

    [TestMethod]
    [DataRow(true, FriendRequestResponseStatus.Accepted, "FriendRequests_Msg_Accepted")]
    [DataRow(false, FriendRequestResponseStatus.Rejected, "FriendRequests_Msg_Rejected")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyFriends, "FriendRequests_Msg_AlreadyFriends")]
    [DataRow(true, FriendRequestResponseStatus.NotFound, "FriendRequests_Msg_Stale")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyProcessed, "FriendRequests_Msg_Stale")]
    public async Task Respond_ConfirmedOrStale_DoesNotNavigateAsync(bool accept,
        FriendRequestResponseStatus status, string messageKey)
    {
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

        await CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand, null);

        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    public async Task Refresh_UpdatedResponses_InitiallyLoadsIncomingRequestAsync()
    {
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

        client.IncomingResponse = Task.FromResult(CreateIncomingResponse(4));
        client.SentResponse = Task.FromResult(CreateSentResponse(8));

        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        Assert.AreEqual(3L, firstIncomingId);
    }

    [TestMethod]
    public async Task Refresh_UpdatedResponses_InitiallyLoadsSentRequestAsync()
    {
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

        long firstSentId = viewModel.Sent.Requests.Single().RequestId;
        client.IncomingResponse = Task.FromResult(CreateIncomingResponse(4));
        client.SentResponse = Task.FromResult(CreateSentResponse(8));

        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        Assert.AreEqual(7L, firstSentId);
    }

    [TestMethod]
    public async Task Refresh_UpdatedResponses_ReplacesIncomingRequestAsync()
    {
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

        client.IncomingResponse = Task.FromResult(CreateIncomingResponse(4));
        client.SentResponse = Task.FromResult(CreateSentResponse(8));

        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        Assert.AreEqual(4L, viewModel.Requests.Single().RequestId);
    }

    [TestMethod]
    public async Task Refresh_UpdatedResponses_ReplacesSentRequestAsync()
    {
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

        client.IncomingResponse = Task.FromResult(CreateIncomingResponse(4));
        client.SentResponse = Task.FromResult(CreateSentResponse(8));

        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        Assert.AreEqual(8L, viewModel.Sent.Requests.Single().RequestId);
    }

    [TestMethod]
    public async Task Refresh_UpdatedResponses_RefreshesSentRequestsAsync()
    {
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

        client.IncomingResponse = Task.FromResult(CreateIncomingResponse(4));
        client.SentResponse = Task.FromResult(CreateSentResponse(8));

        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        Assert.AreEqual(2, client.SentRequestCalls);
    }

    [TestMethod]
    public async Task Refresh_UpdatedResponses_ClearsStatusAsync()
    {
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

        client.IncomingResponse = Task.FromResult(CreateIncomingResponse(4));
        client.SentResponse = Task.FromResult(CreateSentResponse(8));

        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        Assert.AreEqual(string.Empty, viewModel.StatusMessage);
    }

    [TestMethod]
    public async Task Refresh_UpdatedResponses_StopsLoadingAsync()
    {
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

        client.IncomingResponse = Task.FromResult(CreateIncomingResponse(4));
        client.SentResponse = Task.FromResult(CreateSentResponse(8));

        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        Assert.IsFalse(viewModel.IsLoading);
    }

    [TestMethod]
    public async Task Refresh_MissingClient_InitiallyShowsServiceErrorAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            null);
        await viewModel.Initialization;
        string initialStatus = viewModel.StatusMessage;

        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        Assert.AreEqual(Localize("FriendRequests_Err_Service"), initialStatus);
    }

    [TestMethod]
    public async Task Refresh_MissingClient_PreservesServiceErrorAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            null);
        await viewModel.Initialization;
        string initialStatus = viewModel.StatusMessage;

        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        Assert.AreEqual(initialStatus, viewModel.StatusMessage);
    }

    [TestMethod]
    public async Task Refresh_MissingClient_KeepsIncomingEmptyAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            null);
        await viewModel.Initialization;

        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        Assert.HasCount(0, viewModel.Requests);
    }

    [TestMethod]
    public async Task Refresh_MissingClient_KeepsSentEmptyAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            null);
        await viewModel.Initialization;

        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        Assert.HasCount(0, viewModel.Sent.Requests);
    }

    [TestMethod]
    public async Task Refresh_MissingClient_StopsLoadingAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            null);
        await viewModel.Initialization;

        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        Assert.IsFalse(viewModel.IsLoading);
    }

    [TestMethod]
    public async Task Refresh_MissingClient_DoesNotNavigateAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            null);
        await viewModel.Initialization;

        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Dispose_PendingResponse_SendsRequestIdAsync(bool accept)
    {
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

        viewModel.Dispose();
        pending.SetResult(new RespondToFriendRequestResponse
        {
            Status = accept
                ? FriendRequestResponseStatus.Accepted : FriendRequestResponseStatus.Rejected
        });
        await command;

        Assert.AreEqual(3L, client.LastRespondedRequestId);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Dispose_PendingResponse_SendsDecisionAsync(bool accept)
    {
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

        viewModel.Dispose();
        pending.SetResult(new RespondToFriendRequestResponse
        {
            Status = accept
                ? FriendRequestResponseStatus.Accepted : FriendRequestResponseStatus.Rejected
        });
        await command;

        Assert.AreEqual(accept, client.LastAcceptDecision);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Dispose_PendingResponse_CancelsRequestAsync(bool accept)
    {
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

        viewModel.Dispose();
        pending.SetResult(new RespondToFriendRequestResponse
        {
            Status = accept
                ? FriendRequestResponseStatus.Accepted : FriendRequestResponseStatus.Rejected
        });
        await command;

        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Dispose_PendingResponse_PreservesRequestAsync(bool accept)
    {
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

        viewModel.Dispose();
        pending.SetResult(new RespondToFriendRequestResponse
        {
            Status = accept
                ? FriendRequestResponseStatus.Accepted : FriendRequestResponseStatus.Rejected
        });
        await command;

        Assert.AreSame(request, viewModel.Requests.Single());
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Dispose_PendingResponse_IgnoresLateStatusAsync(bool accept)
    {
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

        viewModel.Dispose();
        pending.SetResult(new RespondToFriendRequestResponse
        {
            Status = accept
                ? FriendRequestResponseStatus.Accepted : FriendRequestResponseStatus.Rejected
        });
        await command;

        Assert.AreEqual(previousStatus, viewModel.StatusMessage);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Dispose_PendingResponse_DoesNotNavigateAsync(bool accept)
    {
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

        viewModel.Dispose();
        pending.SetResult(new RespondToFriendRequestResponse
        {
            Status = accept
                ? FriendRequestResponseStatus.Accepted : FriendRequestResponseStatus.Rejected
        });
        await command;

        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    public async Task Dispose_PendingSentLoad_CancelsRequestAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<ListFriendRequestsBySenderResponse> pending =
            new TaskCompletionSource<ListFriendRequestsBySenderResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient { SentResponse = pending.Task };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            client);

        viewModel.Dispose();
        pending.SetResult(CreateSentResponse(7));
        await viewModel.Initialization;

        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task Dispose_PendingSentLoad_IgnoresLateSentRequestsAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<ListFriendRequestsBySenderResponse> pending =
            new TaskCompletionSource<ListFriendRequestsBySenderResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient { SentResponse = pending.Task };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            client);

        viewModel.Dispose();
        pending.SetResult(CreateSentResponse(7));
        await viewModel.Initialization;

        Assert.HasCount(0, viewModel.Sent.Requests);
    }

    [TestMethod]
    public async Task Dispose_PendingSentLoad_PreservesStatusAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<ListFriendRequestsBySenderResponse> pending =
            new TaskCompletionSource<ListFriendRequestsBySenderResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient { SentResponse = pending.Task };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            client);
        string previousStatus = viewModel.Sent.StatusMessage;

        viewModel.Dispose();
        pending.SetResult(CreateSentResponse(7));
        await viewModel.Initialization;

        Assert.AreEqual(previousStatus, viewModel.Sent.StatusMessage);
    }

    [TestMethod]
    public async Task Dispose_PendingSentLoad_DoesNotNavigateAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<ListFriendRequestsBySenderResponse> pending =
            new TaskCompletionSource<ListFriendRequestsBySenderResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient { SentResponse = pending.Task };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation,
            client);

        viewModel.Dispose();
        pending.SetResult(CreateSentResponse(7));
        await viewModel.Initialization;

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
