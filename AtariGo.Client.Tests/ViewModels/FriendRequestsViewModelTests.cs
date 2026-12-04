using System.Globalization;
using System.Reflection;
using AtariGo.Client.Properties;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class FriendRequestsViewModelTests
{
    [TestMethod]
    public async Task
        Dispose_PendingInitialLoad_AcceptsClientRequestTokenIsCancellationRequestedAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var pending = new TaskCompletionSource<GetIncomingFriendRequestsResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubFriendClient
        {
            IncomingResponse = pending.Task
        };
        using var viewModel = new FriendRequestsViewModel(navigation, client);
        string previousStatus = viewModel.StatusMessage;
        var response = new GetIncomingFriendRequestsResponse();
        response.Requests.Add(
            new IncomingFriendRequest {
                RequestId = 3,
                RequesterUserId = 2,
                RequesterUserName = "player" });
        viewModel.Dispose();
        pending.SetResult(response);
        await viewModel.Initialization;
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }


    [TestMethod]
    [DataRow("MatchesViewModelRequestsCount")]
    [DataRow("MatchesViewModelStatusMessage")]
    public async Task Dispose_PendingInitialLoad_MatchesExpectedValuesAsync(string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var pending = new TaskCompletionSource<GetIncomingFriendRequestsResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubFriendClient
        {
            IncomingResponse = pending.Task
        };
        using var viewModel = new FriendRequestsViewModel(navigation, client);
        string previousStatus = viewModel.StatusMessage;
        var response = new GetIncomingFriendRequestsResponse();
        response.Requests.Add(
            new IncomingFriendRequest {
                RequestId = 3,
                RequesterUserId = 2,
                RequesterUserName = "player" });
        viewModel.Dispose();
        pending.SetResult(response);
        await viewModel.Initialization;
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesViewModelRequestsCount" => (
                (object? )(0),
                (object? )(viewModel.Requests.Count)),
            "MatchesViewModelStatusMessage" => (
                (object? )(previousStatus),
                (object? )(viewModel.StatusMessage)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(true, FriendRequestResponseStatus.Accepted, "FriendRequests_Msg_Accepted")]
    [DataRow(false, FriendRequestResponseStatus.Rejected, "FriendRequests_Msg_Rejected")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyFriends, "FriendRequests_Msg_AlreadyFriends")]
    [DataRow(true, FriendRequestResponseStatus.NotFound, "FriendRequests_Msg_Stale")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyProcessed, "FriendRequests_Msg_Stale")]
    public async Task Respond_ConfirmedOrStale_MatchesClientLastRespondedRequestIdAsync(
        bool accept,
        FriendRequestResponseStatus status,
        string messageKey)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            ResponseStatus = status
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        await viewModel.Initialization;
        IncomingFriendRequestViewModel request = viewModel.Requests.Single();
        await CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand,
            null);
        {
            expectedObservation = (object? )(long? )(3L);
            actualObservation = (object? )(client.LastRespondedRequestId);
        }

        {
            _ = Localize(messageKey);
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(true, FriendRequestResponseStatus.Accepted, "FriendRequests_Msg_Accepted")]
    [DataRow(false, FriendRequestResponseStatus.Rejected, "FriendRequests_Msg_Rejected")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyFriends, "FriendRequests_Msg_AlreadyFriends")]
    [DataRow(true, FriendRequestResponseStatus.NotFound, "FriendRequests_Msg_Stale")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyProcessed, "FriendRequests_Msg_Stale")]
    public async Task Respond_ConfirmedOrStale_MatchesClientLastAcceptDecisionAsync(
        bool accept,
        FriendRequestResponseStatus status,
        string messageKey)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            ResponseStatus = status
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        await viewModel.Initialization;
        IncomingFriendRequestViewModel request = viewModel.Requests.Single();
        await CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand,
            null);
        {
            expectedObservation = (object? )(bool? )(accept);
            actualObservation = (object? )(client.LastAcceptDecision);
        }

        {
            _ = Localize(messageKey);
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(true, FriendRequestResponseStatus.Accepted, "FriendRequests_Msg_Accepted")]
    [DataRow(false, FriendRequestResponseStatus.Rejected, "FriendRequests_Msg_Rejected")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyFriends, "FriendRequests_Msg_AlreadyFriends")]
    [DataRow(true, FriendRequestResponseStatus.NotFound, "FriendRequests_Msg_Stale")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyProcessed, "FriendRequests_Msg_Stale")]
    public async Task Respond_ConfirmedOrStale_MatchesViewModelStatusMessageAsync(
        bool accept,
        FriendRequestResponseStatus status,
        string messageKey)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            ResponseStatus = status
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        await viewModel.Initialization;
        IncomingFriendRequestViewModel request = viewModel.Requests.Single();
        await CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand,
            null);
        {
            expectedObservation = (object? )(Localize(messageKey));
            actualObservation = (object? )(viewModel.StatusMessage);
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(true, FriendRequestResponseStatus.Accepted, "FriendRequests_Msg_Accepted")]
    [DataRow(false, FriendRequestResponseStatus.Rejected, "FriendRequests_Msg_Rejected")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyFriends, "FriendRequests_Msg_AlreadyFriends")]
    [DataRow(true, FriendRequestResponseStatus.NotFound, "FriendRequests_Msg_Stale")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyProcessed, "FriendRequests_Msg_Stale")]
    public async Task Respond_ConfirmedOrStale_HasCountAsync(
        bool accept,
        FriendRequestResponseStatus status,
        string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            ResponseStatus = status
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        await viewModel.Initialization;
        IncomingFriendRequestViewModel request = viewModel.Requests.Single();
        await CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand,
            null);
        Assert.HasCount(0, viewModel.Requests);
        _ = Localize(messageKey);
    }


    [TestMethod]
    [DataRow(true, FriendRequestResponseStatus.Accepted, "FriendRequests_Msg_Accepted")]
    [DataRow(false, FriendRequestResponseStatus.Rejected, "FriendRequests_Msg_Rejected")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyFriends, "FriendRequests_Msg_AlreadyFriends")]
    [DataRow(true, FriendRequestResponseStatus.NotFound, "FriendRequests_Msg_Stale")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyProcessed, "FriendRequests_Msg_Stale")]
    public async Task Respond_ConfirmedOrStale_AcceptsRequestCanRespondAsync(
        bool accept,
        FriendRequestResponseStatus status,
        string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            ResponseStatus = status
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        await viewModel.Initialization;
        IncomingFriendRequestViewModel request = viewModel.Requests.Single();
        await CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand,
            null);
        _ = Localize(messageKey);
        Assert.IsTrue(request.CanRespond);
    }


    [TestMethod]
    [DataRow(true, FriendRequestResponseStatus.Accepted, "FriendRequests_Msg_Accepted")]
    [DataRow(false, FriendRequestResponseStatus.Rejected, "FriendRequests_Msg_Rejected")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyFriends, "FriendRequests_Msg_AlreadyFriends")]
    [DataRow(true, FriendRequestResponseStatus.NotFound, "FriendRequests_Msg_Stale")]
    [DataRow(true, FriendRequestResponseStatus.AlreadyProcessed, "FriendRequests_Msg_Stale")]
    public async Task Respond_ConfirmedOrStale_HasCount4Async(
        bool accept,
        FriendRequestResponseStatus status,
        string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            ResponseStatus = status
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        await viewModel.Initialization;
        IncomingFriendRequestViewModel request = viewModel.Requests.Single();
        await CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand,
            null);
        _ = Localize(messageKey);
        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }


    [TestMethod]
    [DataRow("MatchesFirstIncomingId")]
    [DataRow("MatchesFirstSentId")]
    [DataRow("MatchesViewModelRequestsSingleRequestId")]
    [DataRow("MatchesSentRequestsSingleRequestId")]
    [DataRow("MatchesViewModelStatusMessage")]
    public async Task Refresh_UpdatedResponses_MatchesExpectedValuesAsync(string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            SentResponse = Task.FromResult(CreateSentResponse(7))
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        await viewModel.Initialization;
        long firstIncomingId = viewModel.Requests.Single().RequestId;
        long firstSentId = viewModel.Sent.Requests.Single().RequestId;
        client.IncomingResponse = Task.FromResult(CreateIncomingResponse(4));
        client.SentResponse = Task.FromResult(CreateSentResponse(8));
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesFirstIncomingId" => ((object? )(3L), (object? )(firstIncomingId)),
            "MatchesFirstSentId" => ((object? )(7L), (object? )(firstSentId)),
            "MatchesViewModelRequestsSingleRequestId" => (
                (object? )(4L),
                (object? )(viewModel.Requests.Single().RequestId)),
            "MatchesSentRequestsSingleRequestId" => (
                (object? )(8L),
                (object? )(viewModel.Sent.Requests.Single().RequestId)),
            "MatchesViewModelStatusMessage" => (
                (object? )(string.Empty),
                (object? )(viewModel.StatusMessage)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task Refresh_UpdatedResponses_MatchesClientPageTokens2Async()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            SentResponse = Task.FromResult(CreateSentResponse(7))
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        await viewModel.Initialization;
        long firstIncomingId = viewModel.Requests.Single().RequestId;
        long firstSentId = viewModel.Sent.Requests.Single().RequestId;
        client.IncomingResponse = Task.FromResult(CreateIncomingResponse(4));
        client.SentResponse = Task.FromResult(CreateSentResponse(8));
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        CollectionAssert.AreEqual(new[] { string.Empty, string.Empty }, client.PageTokens);
    }


    [TestMethod]
    public async Task Refresh_UpdatedResponses_RejectsViewModelIsLoadingAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            SentResponse = Task.FromResult(CreateSentResponse(7))
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        await viewModel.Initialization;
        long firstIncomingId = viewModel.Requests.Single().RequestId;
        long firstSentId = viewModel.Sent.Requests.Single().RequestId;
        client.IncomingResponse = Task.FromResult(CreateIncomingResponse(4));
        client.SentResponse = Task.FromResult(CreateSentResponse(8));
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        Assert.IsFalse(viewModel.IsLoading);
    }


    [TestMethod]
    [DataRow("MatchesInitialStatus")]
    [DataRow("MatchesViewModelStatusMessage")]
    public async Task Refresh_MissingClient_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, null);
        await viewModel.Initialization;
        string initialStatus = viewModel.StatusMessage;
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        observations["MatchesInitialStatus"] = (
            (object? )(Localize("FriendRequests_Err_Service")),
            (object? )(initialStatus));
        observations["MatchesViewModelStatusMessage"] = (
            (object? )(initialStatus),
            (object? )(viewModel.StatusMessage));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task Refresh_MissingClient_HasCountAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, null);
        await viewModel.Initialization;
        string initialStatus = viewModel.StatusMessage;
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        _ = Localize("FriendRequests_Err_Service");
        Assert.HasCount(0, viewModel.Requests);
    }


    [TestMethod]
    public async Task Refresh_MissingClient_HasCount3Async()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, null);
        await viewModel.Initialization;
        string initialStatus = viewModel.StatusMessage;
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        _ = Localize("FriendRequests_Err_Service");
        Assert.HasCount(0, viewModel.Sent.Requests);
    }


    [TestMethod]
    public async Task Refresh_MissingClient_RejectsViewModelIsLoadingAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, null);
        await viewModel.Initialization;
        string initialStatus = viewModel.StatusMessage;
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        _ = Localize("FriendRequests_Err_Service");
        Assert.IsFalse(viewModel.IsLoading);
    }


    [TestMethod]
    public async Task Refresh_MissingClient_HasCount5Async()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, null);
        await viewModel.Initialization;
        string initialStatus = viewModel.StatusMessage;
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        _ = Localize("FriendRequests_Err_Service");
        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }


    [TestMethod]
    [DataRow(true, "MatchesClientLastRespondedRequestId")]
    [DataRow(false, "MatchesClientLastRespondedRequestId")]
    [DataRow(true, "MatchesClientLastAcceptDecision")]
    [DataRow(false, "MatchesClientLastAcceptDecision")]
    [DataRow(true, "MatchesViewModelStatusMessage")]
    [DataRow(false, "MatchesViewModelStatusMessage")]
    public async Task Dispose_PendingResponse_MatchesExpectedValuesAsync(
        bool accept,
        string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<RespondToFriendRequestResponse> pending = new TaskCompletionSource<RespondToFriendRequestResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            Response = pending.Task
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        await viewModel.Initialization;
        IncomingFriendRequestViewModel request = viewModel.Requests.Single();
        Task command = CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand,
            null);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(
            new RespondToFriendRequestResponse {
                Status = accept ? FriendRequestResponseStatus.Accepted : FriendRequestResponseStatus.Rejected });
        await command;
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesClientLastRespondedRequestId" => (
                (object? )(long? )(3L),
                (object? )(client.LastRespondedRequestId)),
            "MatchesClientLastAcceptDecision" => (
                (object? )(bool? )(accept),
                (object? )(client.LastAcceptDecision)),
            "MatchesViewModelStatusMessage" => (
                (object? )(previousStatus),
                (object? )(viewModel.StatusMessage)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Dispose_PendingResponse_AcceptsClientRequestTokenIsCancellationRequestedAsync(
        bool accept)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<RespondToFriendRequestResponse> pending = new TaskCompletionSource<RespondToFriendRequestResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            Response = pending.Task
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        await viewModel.Initialization;
        IncomingFriendRequestViewModel request = viewModel.Requests.Single();
        Task command = CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand,
            null);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(
            new RespondToFriendRequestResponse {
                Status = accept ? FriendRequestResponseStatus.Accepted : FriendRequestResponseStatus.Rejected });
        await command;
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }


    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Dispose_PendingResponse_KeepsViewModelRequestsSingleAsync(bool accept)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<RespondToFriendRequestResponse> pending = new TaskCompletionSource<RespondToFriendRequestResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            Response = pending.Task
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        await viewModel.Initialization;
        IncomingFriendRequestViewModel request = viewModel.Requests.Single();
        Task command = CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand,
            null);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(
            new RespondToFriendRequestResponse {
                Status = accept ? FriendRequestResponseStatus.Accepted : FriendRequestResponseStatus.Rejected });
        await command;
        Assert.AreSame(request, viewModel.Requests.Single());
    }


    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Dispose_PendingResponse_HasCountAsync(bool accept)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<RespondToFriendRequestResponse> pending = new TaskCompletionSource<RespondToFriendRequestResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient
        {
            IncomingResponse = Task.FromResult(CreateIncomingResponse(3)),
            Response = pending.Task
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        await viewModel.Initialization;
        IncomingFriendRequestViewModel request = viewModel.Requests.Single();
        Task command = CommandExecution.ExecuteAsync(
            accept ? request.AcceptCommand : request.RejectCommand,
            null);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(
            new RespondToFriendRequestResponse {
                Status = accept ? FriendRequestResponseStatus.Accepted : FriendRequestResponseStatus.Rejected });
        await command;
        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }


    [TestMethod]
    public async Task
        Dispose_PendingSentLoad_AcceptsClientRequestTokenIsCancellationRequestedAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<ListFriendRequestsBySenderResponse> pending = new TaskCompletionSource<ListFriendRequestsBySenderResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient
        {
            SentResponse = pending.Task
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        string previousStatus = viewModel.Sent.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(CreateSentResponse(7));
        await viewModel.Initialization;
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }


    [TestMethod]
    public async Task Dispose_PendingSentLoad_HasCountAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<ListFriendRequestsBySenderResponse> pending = new TaskCompletionSource<ListFriendRequestsBySenderResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient
        {
            SentResponse = pending.Task
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        string previousStatus = viewModel.Sent.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(CreateSentResponse(7));
        await viewModel.Initialization;
        Assert.HasCount(0, viewModel.Sent.Requests);
    }


    [TestMethod]
    public async Task Dispose_PendingSentLoad_MatchesViewModelSentStatusMessageAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<ListFriendRequestsBySenderResponse> pending = new TaskCompletionSource<ListFriendRequestsBySenderResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient
        {
            SentResponse = pending.Task
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        string previousStatus = viewModel.Sent.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(CreateSentResponse(7));
        await viewModel.Initialization;
        Assert.AreEqual(previousStatus, viewModel.Sent.StatusMessage);
    }


    [TestMethod]
    public async Task Dispose_PendingSentLoad_HasCount4Async()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<ListFriendRequestsBySenderResponse> pending = new TaskCompletionSource<ListFriendRequestsBySenderResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient
        {
            SentResponse = pending.Task
        };
        using FriendRequestsViewModel viewModel = new FriendRequestsViewModel(navigation, client);
        string previousStatus = viewModel.Sent.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(CreateSentResponse(7));
        await viewModel.Initialization;
        Assert.HasCount(0, ((RecordingNavigationProxy)navigation).Calls);
    }


    private static GetIncomingFriendRequestsResponse CreateIncomingResponse(long requestId)
    {
        GetIncomingFriendRequestsResponse response = new GetIncomingFriendRequestsResponse();
        response.Requests.Add(
            new IncomingFriendRequest {
                RequestId = requestId,
                RequesterUserId = 2,
                RequesterUserName = "Player" });
        return response;
    }


    private static ListFriendRequestsBySenderResponse CreateSentResponse(long requestId)
    {
        ListFriendRequestsBySenderResponse response = new ListFriendRequestsBySenderResponse();
        response.Requests.Add(
            new OutgoingFriendRequest {
                RequestId = requestId,
                RecipientUserId = 4,
                RecipientUserName = "Recipient" });
        return response;
    }


    private static string Localize(string key)
    {
        return Resources.ResourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
    }
}