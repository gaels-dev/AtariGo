using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using Grpc.Core;
using AtariGo.Client.Models;
using AtariGo.Client.Properties;
using AtariGo.Client.Services.Games;
using AtariGo.Client.Services.Matchmaking;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Client.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class SearchingOpponentViewModelTests
{
    private const int TestTimeoutSeconds = 5;

    private static readonly TimeSpan testCountdownDuration = TimeSpan.FromMinutes(1);

    [TestMethod]
    [DataRow("MatchesViewModelCountdownSeconds")]
    [DataRow("MatchesViewModelStatusMessage")]
    public async Task SearchTask_CancelledMatch_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        CancelledMatchmakingClient matchmakingClient = new CancelledMatchmakingClient(
            testCountdownDuration);
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation,
            matchmakingClient,
            CreateSearchContext("Player"));
        await matchmakingClient.Requeued.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        observations["MatchesViewModelCountdownSeconds"] = (
            (object? )(0),
            (object? )(viewModel.CountdownSeconds));
        observations["MatchesViewModelStatusMessage"] = (
            (object? )(Resources.ResourceManager.GetString(
                "SearchingOpponent_Msg_OpponentDisconnected",
                CultureInfo.CurrentUICulture)),
            (object? )(viewModel.StatusMessage));
        viewModel.Dispose();
        await viewModel.SearchTask;
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        CancelCommand_WaitingForMatch_MatchesRecordingNavigationProxyNavigationCallsToArrayAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        CancelledMatchmakingClient matchmakingClient = new CancelledMatchmakingClient(
            testCountdownDuration);
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation,
            matchmakingClient,
            CreateSearchContext("Player"));
        await matchmakingClient.Requeued.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        viewModel.CancelCommand.Execute(null);
        await viewModel.SearchTask;
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.NavigateToMainMenu) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }


    [TestMethod]
    public async Task CancelCommand_WaitingForMatch_MatchesViewModelCountdownSeconds2Async()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        CancelledMatchmakingClient matchmakingClient = new CancelledMatchmakingClient(
            testCountdownDuration);
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation,
            matchmakingClient,
            CreateSearchContext("Player"));
        await matchmakingClient.Requeued.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        viewModel.CancelCommand.Execute(null);
        await viewModel.SearchTask;
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToMainMenu)
            };
        }

        Assert.AreEqual(0, viewModel.CountdownSeconds);
    }


    [TestMethod]
    public async Task SearchTask_PublicGameStarted_HasCountAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        PublicGameStarted game = new PublicGameStarted
        {
            GameId = 42,
            OpponentName = "Opponent",
            StoneColor = "Black"
        };
        StubGameSessionClient gameClient = new StubGameSessionClient();
        gameClient.Streams.Enqueue(new StubGameSessionStream());
        using GameplaySession prepared = new GameplaySession(gameClient);
        StartedMatchmakingClient matchmaking = new StartedMatchmakingClient(game);
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation,
            matchmaking,
            new PublicMatchSearchContext(
                new ClientSessionContext { PlayerName = "Guest-Player", IsGuest = true },
                () => prepared));
        await matchmaking.PreparationDelivered.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        Assert.HasCount(0, recorder.Calls);
        matchmaking.CompleteStart();
        await viewModel.SearchTask;
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToPublicGame)
            };
        }

        PublicMatchNavigationContext context = (PublicMatchNavigationContext)(recorder.LastNavigationArgument!);
    }


    [TestMethod]
    public async Task SearchTask_PublicGameStarted_MatchesRecorderCallsToArrayAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        PublicGameStarted game = new PublicGameStarted
        {
            GameId = 42,
            OpponentName = "Opponent",
            StoneColor = "Black"
        };
        StubGameSessionClient gameClient = new StubGameSessionClient();
        gameClient.Streams.Enqueue(new StubGameSessionStream());
        using GameplaySession prepared = new GameplaySession(gameClient);
        StartedMatchmakingClient matchmaking = new StartedMatchmakingClient(game);
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation,
            matchmaking,
            new PublicMatchSearchContext(
                new ClientSessionContext { PlayerName = "Guest-Player", IsGuest = true },
                () => prepared));
        await matchmaking.PreparationDelivered.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        matchmaking.CompleteStart();
        await viewModel.SearchTask;
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.NavigateToPublicGame) },
            recorder.Calls.ToArray());
        PublicMatchNavigationContext context = (PublicMatchNavigationContext)(recorder.LastNavigationArgument!);
    }


    [TestMethod]
    public async Task SearchTask_PublicGameStarted_HasTypeRecorderLastNavigationArgumentAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        PublicGameStarted game = new PublicGameStarted
        {
            GameId = 42,
            OpponentName = "Opponent",
            StoneColor = "Black"
        };
        StubGameSessionClient gameClient = new StubGameSessionClient();
        gameClient.Streams.Enqueue(new StubGameSessionStream());
        using GameplaySession prepared = new GameplaySession(gameClient);
        StartedMatchmakingClient matchmaking = new StartedMatchmakingClient(game);
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation,
            matchmaking,
            new PublicMatchSearchContext(
                new ClientSessionContext { PlayerName = "Guest-Player", IsGuest = true },
                () => prepared));
        await matchmaking.PreparationDelivered.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        matchmaking.CompleteStart();
        await viewModel.SearchTask;
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToPublicGame)
            };
        }

        PublicMatchNavigationContext context = Assert.IsInstanceOfType<PublicMatchNavigationContext>(
            recorder.LastNavigationArgument);
    }


    [TestMethod]
    public async Task SearchTask_PublicGameStarted_KeepsContextGameAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        PublicGameStarted game = new PublicGameStarted
        {
            GameId = 42,
            OpponentName = "Opponent",
            StoneColor = "Black"
        };
        StubGameSessionClient gameClient = new StubGameSessionClient();
        gameClient.Streams.Enqueue(new StubGameSessionStream());
        using GameplaySession prepared = new GameplaySession(gameClient);
        StartedMatchmakingClient matchmaking = new StartedMatchmakingClient(game);
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation,
            matchmaking,
            new PublicMatchSearchContext(
                new ClientSessionContext { PlayerName = "Guest-Player", IsGuest = true },
                () => prepared));
        await matchmaking.PreparationDelivered.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        matchmaking.CompleteStart();
        await viewModel.SearchTask;
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToPublicGame)
            };
        }

        PublicMatchNavigationContext context = (PublicMatchNavigationContext)(recorder.LastNavigationArgument!);
        Assert.AreSame(game, context.Game);
    }


    [TestMethod]
    public async Task SearchTask_PublicGameStarted_KeepsContextPreparedSession5Async()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        PublicGameStarted game = new PublicGameStarted
        {
            GameId = 42,
            OpponentName = "Opponent",
            StoneColor = "Black"
        };
        StubGameSessionClient gameClient = new StubGameSessionClient();
        gameClient.Streams.Enqueue(new StubGameSessionStream());
        using GameplaySession prepared = new GameplaySession(gameClient);
        StartedMatchmakingClient matchmaking = new StartedMatchmakingClient(game);
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation,
            matchmaking,
            new PublicMatchSearchContext(
                new ClientSessionContext { PlayerName = "Guest-Player", IsGuest = true },
                () => prepared));
        await matchmaking.PreparationDelivered.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        matchmaking.CompleteStart();
        await viewModel.SearchTask;
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToPublicGame)
            };
        }

        PublicMatchNavigationContext context = (PublicMatchNavigationContext)(recorder.LastNavigationArgument!);
        Assert.AreSame(prepared, context.PreparedSession);
    }


    [TestMethod]
    public async Task SearchTask_PublicGameStarted_AcceptsContextIsGuestAsync()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        PublicGameStarted game = new PublicGameStarted
        {
            GameId = 42,
            OpponentName = "Opponent",
            StoneColor = "Black"
        };
        StubGameSessionClient gameClient = new StubGameSessionClient();
        gameClient.Streams.Enqueue(new StubGameSessionStream());
        using GameplaySession prepared = new GameplaySession(gameClient);
        StartedMatchmakingClient matchmaking = new StartedMatchmakingClient(game);
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation,
            matchmaking,
            new PublicMatchSearchContext(
                new ClientSessionContext { PlayerName = "Guest-Player", IsGuest = true },
                () => prepared));
        await matchmaking.PreparationDelivered.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        matchmaking.CompleteStart();
        await viewModel.SearchTask;
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToPublicGame)
            };
        }

        PublicMatchNavigationContext context = (PublicMatchNavigationContext)(recorder.LastNavigationArgument!);
        Assert.IsTrue(context.IsGuest);
    }


    [TestMethod]
    public async Task SearchTask_PublicGameStarted_MatchesContextPlayerName7Async()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        PublicGameStarted game = new PublicGameStarted
        {
            GameId = 42,
            OpponentName = "Opponent",
            StoneColor = "Black"
        };
        StubGameSessionClient gameClient = new StubGameSessionClient();
        gameClient.Streams.Enqueue(new StubGameSessionStream());
        using GameplaySession prepared = new GameplaySession(gameClient);
        StartedMatchmakingClient matchmaking = new StartedMatchmakingClient(game);
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation,
            matchmaking,
            new PublicMatchSearchContext(
                new ClientSessionContext { PlayerName = "Guest-Player", IsGuest = true },
                () => prepared));
        await matchmaking.PreparationDelivered.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        matchmaking.CompleteStart();
        await viewModel.SearchTask;
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToPublicGame)
            };
        }

        PublicMatchNavigationContext context = (PublicMatchNavigationContext)(recorder.LastNavigationArgument!);
        Assert.AreEqual("Guest-Player", context.PlayerName);
    }


    [TestMethod]
    [DataRow(
        StatusCode.Unavailable,
        "Connection_Err_Unavailable",
        "MatchesViewModelCountdownSeconds")]
    [DataRow(
        StatusCode.DeadlineExceeded,
        "Connection_Err_Unavailable",
        "MatchesViewModelCountdownSeconds")]
    [DataRow(
        StatusCode.Cancelled,
        "SearchingOpponent_Err_ConnectionClosed",
        "MatchesViewModelCountdownSeconds")]
    [DataRow(
        StatusCode.Unknown,
        "SearchingOpponent_Err_ConnectionClosed",
        "MatchesViewModelCountdownSeconds")]
    [DataRow(
        StatusCode.OK,
        "SearchingOpponent_Err_ConnectionClosed",
        "MatchesViewModelCountdownSeconds")]
    [DataRow(StatusCode.Unavailable, "Connection_Err_Unavailable", "MatchesDialogTitle")]
    [DataRow(StatusCode.DeadlineExceeded, "Connection_Err_Unavailable", "MatchesDialogTitle")]
    [DataRow(StatusCode.Cancelled, "SearchingOpponent_Err_ConnectionClosed", "MatchesDialogTitle")]
    [DataRow(StatusCode.Unknown, "SearchingOpponent_Err_ConnectionClosed", "MatchesDialogTitle")]
    [DataRow(StatusCode.OK, "SearchingOpponent_Err_ConnectionClosed", "MatchesDialogTitle")]
    [DataRow(StatusCode.Unavailable, "Connection_Err_Unavailable", "MatchesDialogMessage")]
    [DataRow(StatusCode.DeadlineExceeded, "Connection_Err_Unavailable", "MatchesDialogMessage")]
    [DataRow(
        StatusCode.Cancelled,
        "SearchingOpponent_Err_ConnectionClosed",
        "MatchesDialogMessage")]
    [DataRow(StatusCode.Unknown, "SearchingOpponent_Err_ConnectionClosed", "MatchesDialogMessage")]
    [DataRow(StatusCode.OK, "SearchingOpponent_Err_ConnectionClosed", "MatchesDialogMessage")]
    public async Task SearchTask_CountdownStreamEnds_MatchesExpectedValuesAsync(
        StatusCode status,
        string messageKey,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation,
            new EndedMatchmakingClient(status),
            CreateSearchContext("Player"));
        await viewModel.SearchTask.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        observations["MatchesViewModelCountdownSeconds"] = (
            (object? )(0),
            (object? )(viewModel.CountdownSeconds));
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToMainMenu),
                nameof(INavigationService.OpenDialog)
            };
        }

        GameOverDialogViewModel dialog = (GameOverDialogViewModel)(recorder.LastNavigationArgument!);
        string? title = Resources.ResourceManager.GetString(
            "SearchingOpponent_Title_ConnectionClosed",
            CultureInfo.CurrentUICulture);
        observations["MatchesDialogTitle"] = ((object? )(title), (object? )(dialog.Title));
        observations["MatchesDialogMessage"] = (
            (object? )(Resources.ResourceManager.GetString(
                messageKey,
                CultureInfo.CurrentUICulture)),
            (object? )(dialog.Message));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(StatusCode.Unavailable, "Connection_Err_Unavailable")]
    [DataRow(StatusCode.DeadlineExceeded, "Connection_Err_Unavailable")]
    [DataRow(StatusCode.Cancelled, "SearchingOpponent_Err_ConnectionClosed")]
    [DataRow(StatusCode.Unknown, "SearchingOpponent_Err_ConnectionClosed")]
    [DataRow(StatusCode.OK, "SearchingOpponent_Err_ConnectionClosed")]
    public async Task SearchTask_CountdownStreamEnds_MatchesRecorderCallsToArray2Async(
        StatusCode status,
        string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation,
            new EndedMatchmakingClient(status),
            CreateSearchContext("Player"));
        await viewModel.SearchTask.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        CollectionAssert.AreEqual(
            new[] {
                nameof(INavigationService.NavigateToMainMenu),
                nameof(INavigationService.OpenDialog) },
            recorder.Calls.ToArray());
        GameOverDialogViewModel dialog = (GameOverDialogViewModel)(recorder.LastNavigationArgument!);
        string? title = Resources.ResourceManager.GetString(
            "SearchingOpponent_Title_ConnectionClosed",
            CultureInfo.CurrentUICulture);
        _ = Resources.ResourceManager.GetString(messageKey, CultureInfo.CurrentUICulture);
    }


    [TestMethod]
    [DataRow(StatusCode.Unavailable, "Connection_Err_Unavailable")]
    [DataRow(StatusCode.DeadlineExceeded, "Connection_Err_Unavailable")]
    [DataRow(StatusCode.Cancelled, "SearchingOpponent_Err_ConnectionClosed")]
    [DataRow(StatusCode.Unknown, "SearchingOpponent_Err_ConnectionClosed")]
    [DataRow(StatusCode.OK, "SearchingOpponent_Err_ConnectionClosed")]
    public async Task SearchTask_CountdownStreamEnds_HasTypeRecorderLastNavigationArgumentAsync(
        StatusCode status,
        string messageKey)
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation,
            new EndedMatchmakingClient(status),
            CreateSearchContext("Player"));
        await viewModel.SearchTask.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToMainMenu),
                nameof(INavigationService.OpenDialog)
            };
        }

        GameOverDialogViewModel dialog = Assert.IsInstanceOfType<GameOverDialogViewModel>(
            recorder.LastNavigationArgument);
        string? title = Resources.ResourceManager.GetString(
            "SearchingOpponent_Title_ConnectionClosed",
            CultureInfo.CurrentUICulture);
        _ = Resources.ResourceManager.GetString(messageKey, CultureInfo.CurrentUICulture);
    }


    private static PublicMatchSearchContext CreateSearchContext(string playerName)
    {
        return new PublicMatchSearchContext(
            new ClientSessionContext { PlayerName = playerName },
            () => throw new AssertFailedException("The game should not be prepared."));
    }


    private sealed class EndedMatchmakingClient : IMatchmakingClient
    {
        private readonly StatusCode _status;

        public EndedMatchmakingClient(StatusCode status)
        {
            _status = status;
        }


        public async IAsyncEnumerable<MatchmakingEvent> SearchPublicMatchAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield return new MatchmakingEvent
            {
                MatchCountdownStarted = new MatchCountdownStarted
                {
                    OpponentName = "Opponent",
                    CountdownEndsAtUnixMilliseconds = DateTimeOffset.UtcNow.Add(
                        testCountdownDuration).ToUnixTimeMilliseconds()
                }
            };
            if (_status != StatusCode.OK)
            {
                throw new RpcException(new Status(_status, "PRIVATE_MATCHMAKING_DETAIL"));
            }
        }
    }


    private sealed class StartedMatchmakingClient : IMatchmakingClient
    {
        private readonly PublicGameStarted _game;

        private readonly TaskCompletionSource _prepared = new(
            TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly TaskCompletionSource _started = new(
            TaskCreationOptions.RunContinuationsAsynchronously);

        public StartedMatchmakingClient(PublicGameStarted game)
        {
            _game = game;
        }


        public Task PreparationDelivered => _prepared.Task;


        public void CompleteStart()
        {
            _started.TrySetResult();
        }


        public async IAsyncEnumerable<MatchmakingEvent> SearchPublicMatchAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield return new MatchmakingEvent
            {
                PublicGamePrepared = new PublicGamePrepared
                {
                    GameId = _game.GameId
                }
            };
            _prepared.TrySetResult();
            await _started.Task.WaitAsync(cancellationToken);
            yield return new MatchmakingEvent
            {
                PublicGameStarted = _game
            };
        }
    }


    private sealed class CancelledMatchmakingClient : IMatchmakingClient
    {
        private readonly TimeSpan _countdownDuration;

        private readonly TaskCompletionSource<bool> _requeued = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        public CancelledMatchmakingClient(TimeSpan countdownDuration)
        {
            _countdownDuration = countdownDuration;
        }


        public Task Requeued => _requeued.Task;


        public async IAsyncEnumerable<MatchmakingEvent> SearchPublicMatchAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            yield return new MatchmakingEvent
            {
                SearchQueued = new SearchQueued()
            };
            yield return new MatchmakingEvent
            {
                MatchCountdownStarted = new MatchCountdownStarted
                {
                    OpponentName = "Opponent",
                    CountdownEndsAtUnixMilliseconds = DateTimeOffset.UtcNow.Add(
                        _countdownDuration).ToUnixTimeMilliseconds()
                }
            };
            yield return new MatchmakingEvent
            {
                MatchCountdownCancelled = new MatchCountdownCancelled()
            };
            yield return new MatchmakingEvent
            {
                SearchQueued = new SearchQueued()
            };
            _requeued.TrySetResult(true);
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }
    }
}