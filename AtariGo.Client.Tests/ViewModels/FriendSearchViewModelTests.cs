using System.Globalization;
using System.Reflection;
using Grpc.Core;
using AtariGo.Client.Properties;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class FriendSearchViewModelTests
{
    [TestMethod]
    public async Task SearchCommand_ValidQuery_MatchesClientSearchQueriesAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        SearchUsersResponse response = new SearchUsersResponse();
        response.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(response)
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = "  Player  ";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        FriendSearchResultViewModel initialResult = viewModel.SearchResults.Single();
        client.SearchResponse = Task.FromResult(new SearchUsersResponse());
        viewModel.SearchText = "Other";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        CollectionAssert.AreEqual(new[] { "Player", "Other" }, client.SearchQueries);
        _ = Localize("FriendSearch_Msg_NoResults");
    }


    [TestMethod]
    [DataRow("MatchesInitialResultUserId")]
    [DataRow("MatchesInitialResultUserName")]
    [DataRow("MatchesClientLastSearchQuery")]
    [DataRow("MatchesViewModelStatusMessage")]
    public async Task SearchCommand_ValidQuery_MatchesExpectedValues2Async(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        SearchUsersResponse response = new SearchUsersResponse();
        response.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(response)
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = "  Player  ";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        FriendSearchResultViewModel initialResult = viewModel.SearchResults.Single();
        client.SearchResponse = Task.FromResult(new SearchUsersResponse());
        viewModel.SearchText = "Other";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        observations["MatchesInitialResultUserId"] = (
            (object? )(2),
            (object? )(initialResult.UserId));
        observations["MatchesInitialResultUserName"] = (
            (object? )("PlayerTwo"),
            (object? )(initialResult.UserName));
        observations["MatchesClientLastSearchQuery"] = (
            (object? )("Other"),
            (object? )(client.LastSearchQuery));
        observations["MatchesViewModelStatusMessage"] = (
            (object? )(Localize("FriendSearch_Msg_NoResults")),
            (object? )(viewModel.StatusMessage));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SearchCommand_ValidQuery_HasCountAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        SearchUsersResponse response = new SearchUsersResponse();
        response.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(response)
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = "  Player  ";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        FriendSearchResultViewModel initialResult = viewModel.SearchResults.Single();
        client.SearchResponse = Task.FromResult(new SearchUsersResponse());
        viewModel.SearchText = "Other";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        Assert.HasCount(0, viewModel.SearchResults);
        _ = Localize("FriendSearch_Msg_NoResults");
    }


    [TestMethod]
    [DataRow(" ", "FriendSearch_Err_MinLength")]
    [DataRow("1234567890123456", "FriendSearch_Err_InvalidLength")]
    public async Task SearchCommand_InvalidQuery_OmitsClientLastSearchQueryAsync(
        string query,
        string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubFriendClient client = new StubFriendClient();
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = query;
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        Assert.IsNull(client.LastSearchQuery);
        _ = Localize(messageKey);
    }


    [TestMethod]
    [DataRow(" ", "FriendSearch_Err_MinLength")]
    [DataRow("1234567890123456", "FriendSearch_Err_InvalidLength")]
    public async Task SearchCommand_InvalidQuery_MatchesViewModelStatusMessageAsync(
        string query,
        string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        StubFriendClient client = new StubFriendClient();
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = query;
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        Assert.AreEqual(Localize(messageKey), viewModel.StatusMessage);
    }


    [TestMethod]
    [DataRow(
        FriendRequestStatus.Sent,
        "FriendSearch_Msg_RequestSent",
        "MatchesClientLastRecipientUserId")]
    [DataRow(
        FriendRequestStatus.AlreadyFriends,
        "FriendSearch_Msg_AlreadyFriends",
        "MatchesClientLastRecipientUserId")]
    [DataRow(
        FriendRequestStatus.Sent,
        "FriendSearch_Msg_RequestSent",
        "MatchesViewModelStatusMessage")]
    [DataRow(
        FriendRequestStatus.AlreadyFriends,
        "FriendSearch_Msg_AlreadyFriends",
        "MatchesViewModelStatusMessage")]
    public async Task AddFriendCommand_ConfirmedStatus_MatchesExpectedValuesAsync(
        FriendRequestStatus status,
        string messageKey,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        SearchUsersResponse searchResponse = new SearchUsersResponse();
        searchResponse.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(searchResponse),
            SendResponse = Task.FromResult(new SendFriendRequestResponse { Status = status })
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = "PlayerTwo";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        FriendSearchResultViewModel player = viewModel.SearchResults.Single();
        await CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);
        observations["MatchesClientLastRecipientUserId"] = (
            (object? )(int? )(2),
            (object? )(client.LastRecipientUserId));
        observations["MatchesViewModelStatusMessage"] = (
            (object? )(Localize(messageKey)),
            (object? )(viewModel.StatusMessage));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(FriendRequestStatus.Sent, "FriendSearch_Msg_RequestSent")]
    [DataRow(FriendRequestStatus.AlreadyFriends, "FriendSearch_Msg_AlreadyFriends")]
    public async Task AddFriendCommand_ConfirmedStatus_AcceptsPlayerIsRequestSentAsync(
        FriendRequestStatus status,
        string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        SearchUsersResponse searchResponse = new SearchUsersResponse();
        searchResponse.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(searchResponse),
            SendResponse = Task.FromResult(new SendFriendRequestResponse { Status = status })
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = "PlayerTwo";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        FriendSearchResultViewModel player = viewModel.SearchResults.Single();
        await CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);
        Assert.IsTrue(player.IsRequestSent);
        _ = Localize(messageKey);
    }


    [TestMethod]
    [DataRow(FriendRequestStatus.Sent, "FriendSearch_Msg_RequestSent")]
    [DataRow(FriendRequestStatus.AlreadyFriends, "FriendSearch_Msg_AlreadyFriends")]
    public async Task AddFriendCommand_ConfirmedStatus_RejectsPlayerCanSendRequestAsync(
        FriendRequestStatus status,
        string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        SearchUsersResponse searchResponse = new SearchUsersResponse();
        searchResponse.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(searchResponse),
            SendResponse = Task.FromResult(new SendFriendRequestResponse { Status = status })
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = "PlayerTwo";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        FriendSearchResultViewModel player = viewModel.SearchResults.Single();
        await CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);
        Assert.IsFalse(player.CanSendRequest);
        _ = Localize(messageKey);
    }


    [TestMethod]
    public async Task SearchCommand_ExpiredSession_HasCountAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RpcException failure = new RpcException(
            new Status(StatusCode.Unauthenticated, "Session expired."));
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromException<SearchUsersResponse>(failure)
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = "Player";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        Assert.HasCount(0, viewModel.SearchResults);
        _ = Localize("FriendSearch_Err_SessionExpired");
    }


    [TestMethod]
    public async Task SearchCommand_ExpiredSession_MatchesViewModelStatusMessageAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RpcException failure = new RpcException(
            new Status(StatusCode.Unauthenticated, "Session expired."));
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromException<SearchUsersResponse>(failure)
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = "Player";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        Assert.AreEqual(Localize("FriendSearch_Err_SessionExpired"), viewModel.StatusMessage);
    }


    [TestMethod]
    [DataRow(true, "MatchesViewModelStatusMessage")]
    [DataRow(false, "MatchesViewModelStatusMessage")]
    [DataRow(true, "MatchesRecordingNavigationProxyNavigationCallsCount")]
    [DataRow(false, "MatchesRecordingNavigationProxyNavigationCallsCount")]
    public async Task Commands_MissingClient_MatchesExpectedValuesAsync(
        bool search,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, null);
        viewModel.SearchText = "Player";
        FriendSearchResultViewModel player = new FriendSearchResultViewModel(2, "PlayerTwo");
        if (search)
        {
            await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        }
        else
        {
            await CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);
        }

        observations["MatchesViewModelStatusMessage"] = (
            (object? )(Localize("FriendSearch_Err_Service")),
            (object? )(viewModel.StatusMessage));
        observations["MatchesRecordingNavigationProxyNavigationCallsCount"] = (
            (object? )(0),
            (object? )(((RecordingNavigationProxy)navigation).Calls.Count));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Commands_MissingClient_HasCountAsync(bool search)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, null);
        viewModel.SearchText = "Player";
        FriendSearchResultViewModel player = new FriendSearchResultViewModel(2, "PlayerTwo");
        if (search)
        {
            await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        }
        else
        {
            await CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);
        }

        _ = Localize("FriendSearch_Err_Service");
        Assert.HasCount(0, viewModel.SearchResults);
    }


    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Commands_MissingClient_RejectsPlayerIsRequestSentAsync(bool search)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, null);
        viewModel.SearchText = "Player";
        FriendSearchResultViewModel player = new FriendSearchResultViewModel(2, "PlayerTwo");
        if (search)
        {
            await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        }
        else
        {
            await CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);
        }

        _ = Localize("FriendSearch_Err_Service");
        Assert.IsFalse(player.IsRequestSent);
    }


    [TestMethod]
    [DataRow("MatchesClientLastRecipientUserId")]
    [DataRow("MatchesViewModelStatusMessage")]
    [DataRow("MatchesRecordingNavigationProxyNavigationCallsCount")]
    public async Task Dispose_PendingFriendRequest_MatchesExpectedValuesAsync(
        string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<SendFriendRequestResponse> pending = new TaskCompletionSource<SendFriendRequestResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient
        {
            SendResponse = pending.Task
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, client);
        FriendSearchResultViewModel player = new FriendSearchResultViewModel(2, "PlayerTwo");
        Task command = CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(new SendFriendRequestResponse { Status = FriendRequestStatus.Sent });
        await command;
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesClientLastRecipientUserId" => (
                (object? )(int? )(2),
                (object? )(client.LastRecipientUserId)),
            "MatchesViewModelStatusMessage" => (
                (object? )(previousStatus),
                (object? )(viewModel.StatusMessage)),
            "MatchesRecordingNavigationProxyNavigationCallsCount" => (
                (object? )(0),
                (object? )(((RecordingNavigationProxy)navigation).Calls.Count)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        Dispose_PendingFriendRequest_AcceptsClientRequestTokenIsCancellationRequestedAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<SendFriendRequestResponse> pending = new TaskCompletionSource<SendFriendRequestResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient
        {
            SendResponse = pending.Task
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, client);
        FriendSearchResultViewModel player = new FriendSearchResultViewModel(2, "PlayerTwo");
        Task command = CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(new SendFriendRequestResponse { Status = FriendRequestStatus.Sent });
        await command;
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }


    [TestMethod]
    public async Task Dispose_PendingFriendRequest_RejectsPlayerIsRequestSentAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        TaskCompletionSource<SendFriendRequestResponse> pending = new TaskCompletionSource<SendFriendRequestResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient
        {
            SendResponse = pending.Task
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation, client);
        FriendSearchResultViewModel player = new FriendSearchResultViewModel(2, "PlayerTwo");
        Task command = CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(new SendFriendRequestResponse { Status = FriendRequestStatus.Sent });
        await command;
        Assert.IsFalse(player.IsRequestSent);
    }


    [TestMethod]
    public async Task Dispose_PendingSearch_AcceptsClientRequestTokenIsCancellationRequestedAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var pending = new TaskCompletionSource<SearchUsersResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubFriendClient
        {
            SearchResponse = pending.Task
        };
        using var viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = "player";
        Task command = CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        string previousStatus = viewModel.StatusMessage;
        var response = new SearchUsersResponse();
        response.Users.Add(new FriendAccount { UserId = 2, UserName = "player" });
        viewModel.Dispose();
        pending.SetResult(response);
        await command;
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }


    [TestMethod]
    [DataRow("MatchesViewModelSearchResultsCount")]
    [DataRow("MatchesViewModelStatusMessage")]
    public async Task Dispose_PendingSearch_MatchesExpectedValuesAsync(string observationName)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var pending = new TaskCompletionSource<SearchUsersResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubFriendClient
        {
            SearchResponse = pending.Task
        };
        using var viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = "player";
        Task command = CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        string previousStatus = viewModel.StatusMessage;
        var response = new SearchUsersResponse();
        response.Users.Add(new FriendAccount { UserId = 2, UserName = "player" });
        viewModel.Dispose();
        pending.SetResult(response);
        await command;
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesViewModelSearchResultsCount" => (
                (object? )(0),
                (object? )(viewModel.SearchResults.Count)),
            "MatchesViewModelStatusMessage" => (
                (object? )(previousStatus),
                (object? )(viewModel.StatusMessage)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static string Localize(string key)
    {
        return Resources.ResourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
    }
}