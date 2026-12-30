using System.Globalization;
using System.Reflection;

using Grpc.Core;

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
public sealed class FriendSearchViewModelTests
{
    [TestMethod]
    public async Task SearchCommand_ValidQuery_SendsTrimmedQueriesAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        SearchUsersResponse response = new SearchUsersResponse();
        response.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(response)
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        viewModel.SearchText = "  Player  ";

        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        client.SearchResponse = Task.FromResult(new SearchUsersResponse());
        viewModel.SearchText = "Other";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        CollectionAssert.AreEqual(new[] { "Player", "Other" }, client.SearchQueries);
    }

    [TestMethod]
    public async Task SearchCommand_ValidQuery_LoadsPlayerIdAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        SearchUsersResponse response = new SearchUsersResponse();
        response.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(response)
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        viewModel.SearchText = "  Player  ";

        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        FriendSearchResultViewModel initialResult = viewModel.SearchResults.Single();
        client.SearchResponse = Task.FromResult(new SearchUsersResponse());
        viewModel.SearchText = "Other";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        Assert.AreEqual(2, initialResult.UserId);
    }

    [TestMethod]
    public async Task SearchCommand_ValidQuery_LoadsPlayerNameAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        SearchUsersResponse response = new SearchUsersResponse();
        response.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(response)
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        viewModel.SearchText = "  Player  ";

        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        FriendSearchResultViewModel initialResult = viewModel.SearchResults.Single();
        client.SearchResponse = Task.FromResult(new SearchUsersResponse());
        viewModel.SearchText = "Other";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        Assert.AreEqual("PlayerTwo", initialResult.UserName);
    }

    [TestMethod]
    public async Task SearchCommand_ValidQuery_SendsUpdatedQueryAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        SearchUsersResponse response = new SearchUsersResponse();
        response.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(response)
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        viewModel.SearchText = "  Player  ";

        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        client.SearchResponse = Task.FromResult(new SearchUsersResponse());
        viewModel.SearchText = "Other";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        Assert.AreEqual("Other", client.LastSearchQuery);
    }

    [TestMethod]
    public async Task SearchCommand_ValidQuery_ReplacesResultsAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        SearchUsersResponse response = new SearchUsersResponse();
        response.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(response)
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        viewModel.SearchText = "  Player  ";

        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        client.SearchResponse = Task.FromResult(new SearchUsersResponse());
        viewModel.SearchText = "Other";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        Assert.HasCount(0, viewModel.SearchResults);
    }

    [TestMethod]
    public async Task SearchCommand_ValidQuery_ShowsEmptyResultStatusAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        SearchUsersResponse response = new SearchUsersResponse();
        response.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(response)
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        viewModel.SearchText = "  Player  ";

        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        client.SearchResponse = Task.FromResult(new SearchUsersResponse());
        viewModel.SearchText = "Other";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        Assert.AreEqual(Localize("FriendSearch_Msg_NoResults"), viewModel.StatusMessage);
    }

    [TestMethod]
    [DataRow(" ", "FriendSearch_Err_MinLength")]
    [DataRow("1234567890123456", "FriendSearch_Err_InvalidLength")]
    public async Task SearchCommand_InvalidQuery_DoesNotCallServiceAsync(
        string query, string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubFriendClient client = new StubFriendClient();
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        viewModel.SearchText = query;

        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        Assert.IsNull(client.LastSearchQuery);
    }

    [TestMethod]
    [DataRow(" ", "FriendSearch_Err_MinLength")]
    [DataRow("1234567890123456", "FriendSearch_Err_InvalidLength")]
    public async Task SearchCommand_InvalidQuery_ShowsLocalizedErrorAsync(
        string query, string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubFriendClient client = new StubFriendClient();
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        viewModel.SearchText = query;

        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        Assert.AreEqual(Localize(messageKey), viewModel.StatusMessage);
    }

    [TestMethod]
    [DataRow(FriendRequestStatus.Sent, "FriendSearch_Msg_RequestSent")]
    [DataRow(FriendRequestStatus.AlreadyFriends, "FriendSearch_Msg_AlreadyFriends")]
    public async Task AddFriendCommand_ConfirmedStatus_SendsRecipientIdAsync(
        FriendRequestStatus status, string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        SearchUsersResponse searchResponse = new SearchUsersResponse();
        searchResponse.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(searchResponse),
            SendResponse = Task.FromResult(new SendFriendRequestResponse { Status = status })
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        viewModel.SearchText = "PlayerTwo";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        FriendSearchResultViewModel player = viewModel.SearchResults.Single();

        await CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);

        Assert.AreEqual(2, client.LastRecipientUserId);
    }

    [TestMethod]
    [DataRow(FriendRequestStatus.Sent, "FriendSearch_Msg_RequestSent")]
    [DataRow(FriendRequestStatus.AlreadyFriends, "FriendSearch_Msg_AlreadyFriends")]
    public async Task AddFriendCommand_ConfirmedStatus_MarksRequestSentAsync(
        FriendRequestStatus status, string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        SearchUsersResponse searchResponse = new SearchUsersResponse();
        searchResponse.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(searchResponse),
            SendResponse = Task.FromResult(new SendFriendRequestResponse { Status = status })
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        viewModel.SearchText = "PlayerTwo";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        FriendSearchResultViewModel player = viewModel.SearchResults.Single();

        await CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);

        Assert.IsTrue(player.IsRequestSent);
    }

    [TestMethod]
    [DataRow(FriendRequestStatus.Sent, "FriendSearch_Msg_RequestSent")]
    [DataRow(FriendRequestStatus.AlreadyFriends, "FriendSearch_Msg_AlreadyFriends")]
    public async Task AddFriendCommand_ConfirmedStatus_DisablesResendingAsync(
        FriendRequestStatus status, string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        SearchUsersResponse searchResponse = new SearchUsersResponse();
        searchResponse.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(searchResponse),
            SendResponse = Task.FromResult(new SendFriendRequestResponse { Status = status })
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        viewModel.SearchText = "PlayerTwo";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        FriendSearchResultViewModel player = viewModel.SearchResults.Single();

        await CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);

        Assert.IsFalse(player.CanSendRequest);
    }

    [TestMethod]
    [DataRow(FriendRequestStatus.Sent, "FriendSearch_Msg_RequestSent")]
    [DataRow(FriendRequestStatus.AlreadyFriends, "FriendSearch_Msg_AlreadyFriends")]
    public async Task AddFriendCommand_ConfirmedStatus_ShowsLocalizedStatusAsync(
        FriendRequestStatus status, string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        SearchUsersResponse searchResponse = new SearchUsersResponse();
        searchResponse.Users.Add(new FriendAccount { UserId = 2, UserName = "PlayerTwo" });
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromResult(searchResponse),
            SendResponse = Task.FromResult(new SendFriendRequestResponse { Status = status })
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        viewModel.SearchText = "PlayerTwo";
        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        FriendSearchResultViewModel player = viewModel.SearchResults.Single();

        await CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);

        Assert.AreEqual(Localize(messageKey), viewModel.StatusMessage);
    }

    [TestMethod]
    [DataRow(FriendRequestStatus.Sent, false)]
    [DataRow(FriendRequestStatus.AlreadyPending, false)]
    [DataRow(FriendRequestStatus.UserNotFound, true)]
    public async Task AddFriendCommand_Response_SetsStatusSeverityAsync(
        FriendRequestStatus status, bool isError)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        var client = new StubFriendClient
        {
            SendResponse = Task.FromResult(new SendFriendRequestResponse { Status = status })
        };
        using var viewModel = new FriendSearchViewModel(navigation, client);
        var player = new FriendSearchResultViewModel(2, "PlayerTwo");

        await CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);

        Assert.AreEqual(isError, viewModel.IsStatusError);
    }

    [TestMethod]
    public async Task SearchCommand_ExpiredSession_ClearsResultsAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RpcException failure = new RpcException(new Status(StatusCode.Unauthenticated,
            "Session expired."));
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromException<SearchUsersResponse>(failure)
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        viewModel.SearchText = "Player";

        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        Assert.HasCount(0, viewModel.SearchResults);
    }

    [TestMethod]
    public async Task SearchCommand_ExpiredSession_ShowsLocalizedErrorAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RpcException failure = new RpcException(new Status(StatusCode.Unauthenticated,
            "Session expired."));
        StubFriendClient client = new StubFriendClient
        {
            SearchResponse = Task.FromException<SearchUsersResponse>(failure)
        };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        viewModel.SearchText = "Player";

        await CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        Assert.AreEqual(Localize("FriendSearch_Err_SessionExpired"),
            viewModel.StatusMessage);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Commands_MissingClient_ShowsLocalizedErrorAsync(bool search)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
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

        Assert.AreEqual(Localize("FriendSearch_Err_Service"), viewModel.StatusMessage);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Commands_MissingClient_KeepsResultsEmptyAsync(bool search)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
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

        Assert.HasCount(0, viewModel.SearchResults);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Commands_MissingClient_DoesNotMarkRequestSentAsync(bool search)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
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

        Assert.IsFalse(player.IsRequestSent);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Commands_MissingClient_DoesNotNavigateAsync(bool search)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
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

        Assert.AreEqual(0, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    [TestMethod]
    public async Task Dispose_PendingFriendRequest_SendsRecipientIdAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<SendFriendRequestResponse> pending =
            new TaskCompletionSource<SendFriendRequestResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient { SendResponse = pending.Task };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        FriendSearchResultViewModel player = new FriendSearchResultViewModel(2, "PlayerTwo");
        Task command = CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);

        viewModel.Dispose();
        pending.SetResult(new SendFriendRequestResponse { Status = FriendRequestStatus.Sent });
        await command;

        Assert.AreEqual(2, client.LastRecipientUserId);
    }

    [TestMethod]
    public async Task Dispose_PendingFriendRequest_CancelsRequestAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<SendFriendRequestResponse> pending =
            new TaskCompletionSource<SendFriendRequestResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient { SendResponse = pending.Task };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        FriendSearchResultViewModel player = new FriendSearchResultViewModel(2, "PlayerTwo");
        Task command = CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);

        viewModel.Dispose();
        pending.SetResult(new SendFriendRequestResponse { Status = FriendRequestStatus.Sent });
        await command;

        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task Dispose_PendingFriendRequest_IgnoresLateConfirmationAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<SendFriendRequestResponse> pending =
            new TaskCompletionSource<SendFriendRequestResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient { SendResponse = pending.Task };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        FriendSearchResultViewModel player = new FriendSearchResultViewModel(2, "PlayerTwo");
        Task command = CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);

        viewModel.Dispose();
        pending.SetResult(new SendFriendRequestResponse { Status = FriendRequestStatus.Sent });
        await command;

        Assert.IsFalse(player.IsRequestSent);
    }

    [TestMethod]
    public async Task Dispose_PendingFriendRequest_PreservesStatusAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<SendFriendRequestResponse> pending =
            new TaskCompletionSource<SendFriendRequestResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient { SendResponse = pending.Task };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        FriendSearchResultViewModel player = new FriendSearchResultViewModel(2, "PlayerTwo");
        Task command = CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);
        string previousStatus = viewModel.StatusMessage;

        viewModel.Dispose();
        pending.SetResult(new SendFriendRequestResponse { Status = FriendRequestStatus.Sent });
        await command;

        Assert.AreEqual(previousStatus, viewModel.StatusMessage);
    }

    [TestMethod]
    public async Task Dispose_PendingFriendRequest_DoesNotNavigateAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource<SendFriendRequestResponse> pending =
            new TaskCompletionSource<SendFriendRequestResponse>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        StubFriendClient client = new StubFriendClient { SendResponse = pending.Task };
        using FriendSearchViewModel viewModel = new FriendSearchViewModel(navigation,
            client);
        FriendSearchResultViewModel player = new FriendSearchResultViewModel(2, "PlayerTwo");
        Task command = CommandExecution.ExecuteAsync(viewModel.AddFriendCommand, player);

        viewModel.Dispose();
        pending.SetResult(new SendFriendRequestResponse { Status = FriendRequestStatus.Sent });
        await command;

        Assert.AreEqual(0, ((RecordingNavigationProxy)navigation).Calls.Count);
    }

    [TestMethod]
    public async Task Dispose_PendingSearch_CancelsRequestAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        var pending = new TaskCompletionSource<SearchUsersResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubFriendClient { SearchResponse = pending.Task };
        using var viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = "player";
        Task command = CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        var response = new SearchUsersResponse();
        response.Users.Add(new FriendAccount { UserId = 2, UserName = "player" });

        viewModel.Dispose();
        pending.SetResult(response);
        await command;

        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task Dispose_PendingSearch_IgnoresLateResultsAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        var pending = new TaskCompletionSource<SearchUsersResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubFriendClient { SearchResponse = pending.Task };
        using var viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = "player";
        Task command = CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);

        var response = new SearchUsersResponse();
        response.Users.Add(new FriendAccount { UserId = 2, UserName = "player" });

        viewModel.Dispose();
        pending.SetResult(response);
        await command;

        Assert.AreEqual(0, viewModel.SearchResults.Count);
    }

    [TestMethod]
    public async Task Dispose_PendingSearch_PreservesStatusAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        var pending = new TaskCompletionSource<SearchUsersResponse>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubFriendClient { SearchResponse = pending.Task };
        using var viewModel = new FriendSearchViewModel(navigation, client);
        viewModel.SearchText = "player";
        Task command = CommandExecution.ExecuteAsync(viewModel.SearchCommand, null);
        string previousStatus = viewModel.StatusMessage;
        var response = new SearchUsersResponse();
        response.Users.Add(new FriendAccount { UserId = 2, UserName = "player" });

        viewModel.Dispose();
        pending.SetResult(response);
        await command;

        Assert.AreEqual(previousStatus, viewModel.StatusMessage);
    }

    private static string Localize(string key)
    {
        return Resources.ResourceManager.GetString(key, CultureInfo.CurrentUICulture)
            ?? key;
    }
}
