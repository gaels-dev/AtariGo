using System.Reflection;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class GameHistoryViewModelTests
{
    [TestMethod]
    [DataRow("HasCount")]
    [DataRow("HasCount2")]
    public async Task RefreshCommand_FailedRefresh_HasCountExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (int Value0, int Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var client = new StubGameHistoryClient
        {
            Response = Task.FromResult(CreateHistory())
        };
        using var viewModel = new GameHistoryViewModel(navigation, client);
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        observations["HasCount"] = (1, System.Linq.Enumerable.Count(viewModel.Entries));
        client.Response = Task.FromResult(
            new GameHistoryQueryResult { Failure = ClientFailureReason.Unavailable });
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        string failureMessage = viewModel.StatusMessage;
        client.Response = Task.FromResult(new GameHistoryQueryResult());
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        viewModel.BackCommand.Execute(null);
        observations["HasCount2"] = (0, System.Linq.Enumerable.Count(viewModel.Entries));
        _ = viewModel.RefreshCommand.CanExecute(null);
        _ = string.IsNullOrWhiteSpace(viewModel.StatusMessage);
        {
            _ = nameof(INavigationService.NavigateToMainMenu);
        }

        (int expectedObservation, int actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("RejectsViewModelIsLoading")]
    [DataRow("RejectsIsNullOrWhiteSpaceViewModelStatusMessage")]
    public async Task RefreshCommand_FailedRefresh_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var client = new StubGameHistoryClient
        {
            Response = Task.FromResult(CreateHistory())
        };
        using var viewModel = new GameHistoryViewModel(navigation, client);
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        client.Response = Task.FromResult(
            new GameHistoryQueryResult { Failure = ClientFailureReason.Unavailable });
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        string failureMessage = viewModel.StatusMessage;
        client.Response = Task.FromResult(new GameHistoryQueryResult());
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        viewModel.BackCommand.Execute(null);
        observations["RejectsViewModelIsLoading"] = viewModel.IsLoading;
        _ = viewModel.RefreshCommand.CanExecute(null);
        observations["RejectsIsNullOrWhiteSpaceViewModelStatusMessage"] = string.IsNullOrWhiteSpace(
            viewModel.StatusMessage);
        {
            _ = nameof(INavigationService.NavigateToMainMenu);
        }

        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public async Task
        RefreshCommand_FailedRefresh_AcceptsViewModelRefreshCommandCanExecuteNullAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var client = new StubGameHistoryClient
        {
            Response = Task.FromResult(CreateHistory())
        };
        using var viewModel = new GameHistoryViewModel(navigation, client);
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        client.Response = Task.FromResult(
            new GameHistoryQueryResult { Failure = ClientFailureReason.Unavailable });
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        string failureMessage = viewModel.StatusMessage;
        client.Response = Task.FromResult(new GameHistoryQueryResult());
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        viewModel.BackCommand.Execute(null);
        Assert.IsTrue(viewModel.RefreshCommand.CanExecute(null));
        _ = string.IsNullOrWhiteSpace(viewModel.StatusMessage);
        {
            _ = nameof(INavigationService.NavigateToMainMenu);
        }
    }


    [TestMethod]
    public async Task RefreshCommand_FailedRefresh_AreNotEqualViewModelStatusMessageAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var client = new StubGameHistoryClient
        {
            Response = Task.FromResult(CreateHistory())
        };
        using var viewModel = new GameHistoryViewModel(navigation, client);
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        client.Response = Task.FromResult(
            new GameHistoryQueryResult { Failure = ClientFailureReason.Unavailable });
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        string failureMessage = viewModel.StatusMessage;
        client.Response = Task.FromResult(new GameHistoryQueryResult());
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        viewModel.BackCommand.Execute(null);
        _ = viewModel.RefreshCommand.CanExecute(null);
        Assert.AreNotEqual(failureMessage, viewModel.StatusMessage);
        _ = string.IsNullOrWhiteSpace(viewModel.StatusMessage);
        {
            _ = nameof(INavigationService.NavigateToMainMenu);
        }
    }


    [TestMethod]
    public async Task
        RefreshCommand_FailedRefresh_ContainsRecordingNavigationProxyNavigationCallsToArrayAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var client = new StubGameHistoryClient
        {
            Response = Task.FromResult(CreateHistory())
        };
        using var viewModel = new GameHistoryViewModel(navigation, client);
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        client.Response = Task.FromResult(
            new GameHistoryQueryResult { Failure = ClientFailureReason.Unavailable });
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        string failureMessage = viewModel.StatusMessage;
        client.Response = Task.FromResult(new GameHistoryQueryResult());
        await CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        viewModel.BackCommand.Execute(null);
        _ = viewModel.RefreshCommand.CanExecute(null);
        _ = string.IsNullOrWhiteSpace(viewModel.StatusMessage);
        CollectionAssert.Contains(
            ((RecordingNavigationProxy)navigation).Calls.ToArray(),
            nameof(INavigationService.NavigateToMainMenu));
    }


    [TestMethod]
    public async Task Dispose_PendingQuery_AcceptsClientRequestTokenIsCancellationRequestedAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var pending = new TaskCompletionSource<GameHistoryQueryResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubGameHistoryClient
        {
            Response = pending.Task
        };
        using var viewModel = new GameHistoryViewModel(navigation, client);
        Task command = CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(CreateHistory());
        await command;
        Assert.IsTrue(client.RequestToken.IsCancellationRequested);
    }


    [TestMethod]
    public async Task Dispose_PendingQuery_HasCountAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var pending = new TaskCompletionSource<GameHistoryQueryResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubGameHistoryClient
        {
            Response = pending.Task
        };
        using var viewModel = new GameHistoryViewModel(navigation, client);
        Task command = CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(CreateHistory());
        await command;
        Assert.HasCount(0, viewModel.Entries);
    }


    [TestMethod]
    public async Task Dispose_PendingQuery_MatchesViewModelStatusMessageAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        var pending = new TaskCompletionSource<GameHistoryQueryResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new StubGameHistoryClient
        {
            Response = pending.Task
        };
        using var viewModel = new GameHistoryViewModel(navigation, client);
        Task command = CommandExecution.ExecuteAsync(viewModel.RefreshCommand, null);
        string previousStatus = viewModel.StatusMessage;
        viewModel.Dispose();
        pending.SetResult(CreateHistory());
        await command;
        Assert.AreEqual(previousStatus, viewModel.StatusMessage);
    }


    private static GameHistoryQueryResult CreateHistory()
    {
        return new GameHistoryQueryResult
        {
            Entries = new[]
            {
                new GameHistoryEntry
                {
                    GameId = 1,
                    PlayedAtUtc = DateTimeOffset.UtcNow,
                    OpponentName = "Rival",
                    Result = "Won",
                    State = "Completed",
                    StoneColor = "Black",
                    OpponentStoneColor = "White"
                }
            }
        };
    }
}