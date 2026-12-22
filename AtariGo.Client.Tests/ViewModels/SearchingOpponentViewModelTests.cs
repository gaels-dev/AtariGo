using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;

using Grpc.Core;

using AtariGo.Client.Features.Matchmaking.Models;
using AtariGo.Client.Features.Matchmaking.Services;
using AtariGo.Client.Features.Matchmaking.ViewModels;
using AtariGo.Client.Models;
using AtariGo.Client.Properties;
using AtariGo.Client.Services.Games;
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
    public async Task SearchTask_CancelledMatch_ContinuesReadingStreamImmediatelyAsync()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        CancelledMatchmakingClient matchmakingClient = new CancelledMatchmakingClient(
            testCountdownDuration);
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation,
            matchmakingClient,
            CreateSearchContext("Player"));

        // Act
        await matchmakingClient.Requeued.WaitAsync(
            TimeSpan.FromSeconds(TestTimeoutSeconds));

        // Assert
        Assert.AreEqual(0, viewModel.CountdownSeconds);
        Assert.AreEqual(
            Resources.ResourceManager.GetString(
                "SearchingOpponent_Msg_OpponentDisconnected",
                CultureInfo.CurrentUICulture),
            viewModel.StatusMessage);
        viewModel.Dispose();
        await viewModel.SearchTask;
    }

    [TestMethod]
    public async Task CancelCommand_WaitingForMatch_CancelsSearchAndReturnsToMenuAsync()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        CancelledMatchmakingClient matchmakingClient = new CancelledMatchmakingClient(
            testCountdownDuration);
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation, matchmakingClient,
            CreateSearchContext("Player"));
        await matchmakingClient.Requeued.WaitAsync(
            TimeSpan.FromSeconds(TestTimeoutSeconds));

        // Act
        viewModel.CancelCommand.Execute(null);
        await viewModel.SearchTask;

        // Assert
        CollectionAssert.AreEqual(new[] { nameof(INavigationService.NavigateToMainMenu) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
        Assert.AreEqual(0, viewModel.CountdownSeconds);
    }

    [TestMethod]
    public async Task SearchTask_PublicGameStarted_NavigatesWithPlayerIdentityAsync()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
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
            navigation, matchmaking,
            new PublicMatchSearchContext(
                new ClientSessionContext { PlayerName = "Guest-Player", IsGuest = true },
                () => prepared));

        // Act
        await matchmaking.PreparationDelivered.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        Assert.HasCount(0, recorder.Calls);
        matchmaking.CompleteStart();
        await viewModel.SearchTask;

        // Assert
        CollectionAssert.AreEqual(new[] { nameof(INavigationService.NavigateToPublicGame) },
            recorder.Calls.ToArray());
        PublicMatchNavigationContext context = Assert.IsInstanceOfType<
            PublicMatchNavigationContext>(recorder.LastNavigationArgument);
        Assert.AreSame(game, context.Game);
        Assert.AreSame(prepared, context.PreparedSession);
        Assert.IsTrue(context.IsGuest);
        Assert.AreEqual("Guest-Player", context.PlayerName);
    }

    [TestMethod]
    [DataRow(StatusCode.Unavailable, "Connection_Err_Unavailable")]
    [DataRow(StatusCode.DeadlineExceeded, "Connection_Err_Unavailable")]
    [DataRow(StatusCode.Cancelled, "SearchingOpponent_Err_ConnectionClosed")]
    [DataRow(StatusCode.Unknown, "SearchingOpponent_Err_ConnectionClosed")]
    [DataRow(StatusCode.OK, "SearchingOpponent_Err_ConnectionClosed")]
    public async Task SearchTask_CountdownStreamEnds_ReturnsToLobbyWithAlertAsync(
        StatusCode status, string messageKey)
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        using SearchingOpponentViewModel viewModel = new SearchingOpponentViewModel(
            navigation, new EndedMatchmakingClient(status),
            CreateSearchContext("Player"));

        // Act
        await viewModel.SearchTask.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));

        // Assert
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        Assert.AreEqual(0, viewModel.CountdownSeconds);
        CollectionAssert.AreEqual(new[] { nameof(INavigationService.NavigateToMainMenu),
            nameof(INavigationService.OpenDialog) }, recorder.Calls.ToArray());
        GameOverDialogViewModel dialog = Assert.IsInstanceOfType<GameOverDialogViewModel>(
            recorder.LastNavigationArgument);
        string? title = Resources.ResourceManager.GetString(
            "SearchingOpponent_Title_ConnectionClosed", CultureInfo.CurrentUICulture);
        Assert.AreEqual(title, dialog.Title);
        Assert.AreEqual(Resources.ResourceManager.GetString(messageKey,
            CultureInfo.CurrentUICulture), dialog.Message);
    }

    private static PublicMatchSearchContext CreateSearchContext(string playerName)
    {
        return new PublicMatchSearchContext(new ClientSessionContext { PlayerName = playerName },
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
                    CountdownEndsAtUnixMilliseconds = DateTimeOffset.UtcNow
                        .Add(testCountdownDuration)
                        .ToUnixTimeMilliseconds()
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
                PublicGamePrepared = new PublicGamePrepared { GameId = _game.GameId }
            };
            _prepared.TrySetResult();
            await _started.Task.WaitAsync(cancellationToken);
            yield return new MatchmakingEvent { PublicGameStarted = _game };
        }
    }

    private sealed class CancelledMatchmakingClient : IMatchmakingClient
    {
        private readonly TimeSpan _countdownDuration;
        private readonly TaskCompletionSource<bool> _requeued =
            new TaskCompletionSource<bool>(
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
                    CountdownEndsAtUnixMilliseconds = DateTimeOffset.UtcNow
                        .Add(_countdownDuration)
                        .ToUnixTimeMilliseconds()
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
