using System.Reflection;

using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Games.Services;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;

namespace AtariGo.Client.Tests.Features.Games.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class GameHistoryViewModelTests
{
    private const int ZeroEntries = 0;
    private const int SingleEntry = 1;
    private const long SampleGameId = 1;
    private const string OpponentName = "Rival";
    private const string WonResult = "Won";
    private const string CompletedState = "Completed";
    private const string BlackColor = "Black";
    private const string WhiteColor = "White";

    [TestMethod]
    public async Task RefreshCommand_InitialLoad_PopulatesEntriesAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGameHistoryClient client = new StubGameHistoryClient
        {
            Response = Task.FromResult(CreateHistory())
        };
        using GameHistoryViewModel viewModel = new GameHistoryViewModel(navigation, client);

        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        Assert.HasCount(SingleEntry, viewModel.Entries);
    }

    [TestMethod]
    public async Task RefreshCommand_FailedRefresh_ClearsPreviousHistoryAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGameHistoryClient client = new StubGameHistoryClient
        {
            Response = Task.FromResult(CreateHistory())
        };
        using GameHistoryViewModel viewModel = new GameHistoryViewModel(navigation, client);
        await RunFailedRefreshAsync(viewModel, client);

        Assert.HasCount(ZeroEntries, viewModel.Entries);
    }

    [TestMethod]
    public async Task RefreshCommand_FailedRefresh_StopsLoadingAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGameHistoryClient client = new StubGameHistoryClient
        {
            Response = Task.FromResult(CreateHistory())
        };
        using GameHistoryViewModel viewModel = new GameHistoryViewModel(navigation, client);
        await RunFailedRefreshAsync(viewModel, client);

        Assert.IsFalse(viewModel.IsLoading);
    }

    [TestMethod]
    public async Task RefreshCommand_FailedRefresh_AllowsRetryAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGameHistoryClient client = new StubGameHistoryClient
        {
            Response = Task.FromResult(CreateHistory())
        };
        using GameHistoryViewModel viewModel = new GameHistoryViewModel(navigation, client);
        await RunFailedRefreshAsync(viewModel, client);

        Assert.IsTrue(viewModel.RefreshCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task RefreshCommand_FailedRefreshAndRetry_UpdatesStatusMessageAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGameHistoryClient client = new StubGameHistoryClient
        {
            Response = Task.FromResult(CreateHistory())
        };
        using GameHistoryViewModel viewModel = new GameHistoryViewModel(navigation, client);
        string failureMessage = await RunFailedRefreshAndRetryAsync(viewModel, client);

        Assert.AreNotEqual(failureMessage, viewModel.StatusMessage);
    }

    [TestMethod]
    public async Task RefreshCommand_FailedRefreshAndRetry_ShowsNonEmptyStatusAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGameHistoryClient client = new StubGameHistoryClient
        {
            Response = Task.FromResult(CreateHistory())
        };
        using GameHistoryViewModel viewModel = new GameHistoryViewModel(navigation, client);
        await RunFailedRefreshAndRetryAsync(viewModel, client);

        Assert.IsFalse(string.IsNullOrWhiteSpace(viewModel.StatusMessage));
    }

    [TestMethod]
    public async Task BackCommand_AfterRefresh_NavigatesToMainMenuAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGameHistoryClient client = new StubGameHistoryClient
        {
            Response = Task.FromResult(CreateHistory())
        };
        using GameHistoryViewModel viewModel = new GameHistoryViewModel(navigation, client);
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);

        viewModel.BackCommand.Execute(null);

        string[] calls = ((RecordingNavigationProxy)navigation).Calls.ToArray();
        CollectionAssert.Contains(calls, nameof(INavigationService.NavigateToMainMenu));
    }

    [TestMethod]
    public async Task Dispose_PendingQuery_CancelsRequestTokenAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGameHistoryClient client = new StubGameHistoryClient();
        using GameHistoryViewModel viewModel = new GameHistoryViewModel(navigation, client);
        await RunDisposeDuringPendingQueryAsync(viewModel, client);

        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task Dispose_PendingQuery_IgnoresLateEntriesAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGameHistoryClient client = new StubGameHistoryClient();
        using GameHistoryViewModel viewModel = new GameHistoryViewModel(navigation, client);
        await RunDisposeDuringPendingQueryAsync(viewModel, client);

        Assert.HasCount(ZeroEntries, viewModel.Entries);
    }

    [TestMethod]
    public async Task Dispose_PendingQuery_PreservesStatusMessageAsync()
    {
        INavigationService navigation = CreateNavigation();
        StubGameHistoryClient client = new StubGameHistoryClient();
        using GameHistoryViewModel viewModel = new GameHistoryViewModel(navigation, client);
        string previousStatus = await RunDisposeDuringPendingQueryAsync(viewModel, client);

        Assert.AreEqual(previousStatus, viewModel.StatusMessage);
    }

    private static INavigationService CreateNavigation()
    {
        return DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
    }

    private static async Task<string> RunFailedRefreshAndRetryAsync(
        GameHistoryViewModel viewModel,
        StubGameHistoryClient client)
    {
        string failureMessage = await RunFailedRefreshAsync(viewModel, client);
        client.Response = Task.FromResult(new GameHistoryQueryResult());
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        return failureMessage;
    }

    private static async Task<string> RunFailedRefreshAsync(
        GameHistoryViewModel viewModel,
        StubGameHistoryClient client)
    {
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        client.Response = Task.FromResult(new GameHistoryQueryResult
        {
            Failure = ClientFailureReason.Unavailable
        });
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        return viewModel.StatusMessage;
    }

    private static async Task<string> RunDisposeDuringPendingQueryAsync(
        GameHistoryViewModel viewModel,
        StubGameHistoryClient client)
    {
        TaskCompletionSource<GameHistoryQueryResult> pending =
            new TaskCompletionSource<GameHistoryQueryResult>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        client.Response = pending.Task;
        Task command = CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(CreateHistory());
        await command;
        return previousStatus;
    }

    private static GameHistoryQueryResult CreateHistory()
    {
        return new GameHistoryQueryResult
        {
            Entries = new[]
            {
                new GameHistoryEntry
                {
                    GameId = SampleGameId,
                    PlayedAtUtc = DateTimeOffset.UtcNow,
                    OpponentName = OpponentName,
                    Result = WonResult,
                    State = CompletedState,
                    StoneColor = BlackColor,
                    OpponentStoneColor = WhiteColor
                }
            }
        };
    }
}
