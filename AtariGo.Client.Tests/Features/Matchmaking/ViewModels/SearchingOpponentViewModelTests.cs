using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

using Grpc.Core;

using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Games.Services;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Features.Matchmaking.Models;
using AtariGo.Client.Features.Matchmaking.Services;
using AtariGo.Client.Features.Matchmaking.ViewModels;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Client.Tests.Features.Games.Services;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Matchmaking.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class SearchingOpponentViewModelTests
{
    private const int MaximumCountdownSeconds = 10;
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan testCountdownDuration = TimeSpan.FromHours(1);

    [TestMethod]
    [DataRow(11, MaximumCountdownSeconds)]
    [DataRow(3600, MaximumCountdownSeconds)]
    [DataRow(-1, 0)]
    public async Task SearchTask_CountdownOutsideDisplayRange_ClampsSecondsAsync(
        int remainingSeconds, int expectedSeconds)
    {
        await using SearchScenario scenario = new SearchScenario();
        MatchmakingEvent countdown = CreateCountdown();
        countdown.MatchCountdownStarted.CountdownEndsAtUnixMilliseconds = DateTimeOffset.UtcNow
            .AddSeconds(remainingSeconds).ToUnixTimeMilliseconds();

        await scenario.Matchmaking.PublishAsync(countdown);

        Assert.AreEqual(expectedSeconds, scenario.ViewModel.CountdownSeconds);
    }

    [TestMethod]
    public async Task SearchTask_RequeuedAfterSuspension_PreservesReasonAsync()
    {
        await using SearchScenario scenario = new SearchScenario();
        await scenario.Matchmaking.PublishAsync(CreateCountdown());
        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent
        {
            MatchCountdownCancelled = new MatchCountdownCancelled { ParticipantSuspended = true }
        });

        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent
        {
            SearchQueued = new SearchQueued()
        });

        Assert.AreEqual(GetLocalizedMessage("SearchingOpponent_Msg_ParticipantSuspended"),
            scenario.ViewModel.StatusMessage);
    }

    [TestMethod]
    public async Task SearchTask_SuspendedAccount_ShowsNoticeWithAcceptButtonAsync()
    {
        await using SearchScenario scenario = new SearchScenario();
        var failure = new RpcException(new Status(StatusCode.PermissionDenied, "Suspended"),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.AccountSuspended } });

        scenario.Matchmaking.Fail(failure);
        await scenario.ViewModel.SearchTask.WaitAsync(completionTimeout);
        GameOverDialogViewModel? dialog =
            scenario.Navigation.OpenedDialog as GameOverDialogViewModel;

        Assert.AreEqual(Resources.Lang_Btn_Accept, dialog?.ActionButtonText);
    }

    [TestMethod]
    [DataRow(false, 7)]
    [DataRow(true, 0)]
    public async Task SearchTask_CountdownStarts_StartsSearchingAsync(
        bool isGuest, int opponentAvatarId)
    {
        using GameplaySession prepared = CreateGameplaySession();
        var player = new ClientSessionContext
        {
            PlayerAvatarId = 3,
            IsGuest = isGuest
        };
        await using SearchScenario scenario = new SearchScenario(
            new PublicMatchSearchContext(player, () => prepared));
        bool wasSearching = scenario.ViewModel.IsSearching;

        await scenario.Matchmaking.PublishAsync(CreateCountdown(opponentAvatarId));

        Assert.IsTrue(wasSearching);
    }

    [TestMethod]
    [DataRow(false, 7)]
    [DataRow(true, 0)]
    public async Task SearchTask_CountdownStarts_StopsSearchingAsync(
        bool isGuest, int opponentAvatarId)
    {
        using GameplaySession prepared = CreateGameplaySession();
        var player = new ClientSessionContext
        {
            PlayerAvatarId = 3,
            IsGuest = isGuest
        };
        await using SearchScenario scenario = new SearchScenario(
            new PublicMatchSearchContext(player, () => prepared));

        await scenario.Matchmaking.PublishAsync(CreateCountdown(opponentAvatarId));

        Assert.IsFalse(scenario.ViewModel.IsSearching);
    }

    [TestMethod]
    [DataRow(false, 7)]
    [DataRow(true, 0)]
    public async Task SearchTask_CountdownStarts_PreservesPlayerAvatarAsync(
        bool isGuest, int opponentAvatarId)
    {
        using GameplaySession prepared = CreateGameplaySession();
        var player = new ClientSessionContext
        {
            PlayerAvatarId = 3,
            IsGuest = isGuest
        };
        await using SearchScenario scenario = new SearchScenario(
            new PublicMatchSearchContext(player, () => prepared));

        await scenario.Matchmaking.PublishAsync(CreateCountdown(opponentAvatarId));

        Assert.AreEqual(isGuest ? null : player.PlayerAvatarId, scenario.ViewModel.PlayerAvatarId);
    }

    [TestMethod]
    [DataRow(false, 7)]
    [DataRow(true, 0)]
    public async Task SearchTask_CountdownStarts_ShowsOpponentAvatarAsync(
        bool isGuest, int opponentAvatarId)
    {
        using GameplaySession prepared = CreateGameplaySession();
        var player = new ClientSessionContext
        {
            PlayerAvatarId = 3,
            IsGuest = isGuest
        };
        await using SearchScenario scenario = new SearchScenario(
            new PublicMatchSearchContext(player, () => prepared));

        await scenario.Matchmaking.PublishAsync(CreateCountdown(opponentAvatarId));

        int? expectedOpponentAvatarId = opponentAvatarId == 0 ? null : opponentAvatarId;
        Assert.AreEqual(expectedOpponentAvatarId, scenario.ViewModel.OpponentAvatarId);
    }

    [TestMethod]
    public async Task SearchTask_MatchCancelled_StartsWithActiveCountdownAsync()
    {
        await using SearchScenario scenario = new SearchScenario();
        await scenario.Matchmaking.PublishAsync(CreateCountdown(7));
        int previousSeconds = scenario.ViewModel.CountdownSeconds;

        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent
        {
            MatchCountdownCancelled = new MatchCountdownCancelled()
        });

        Assert.IsGreaterThan(0, previousSeconds);
    }

    [TestMethod]
    public async Task SearchTask_MatchCancelled_ClearsCountdownAsync()
    {
        await using SearchScenario scenario = new SearchScenario();
        await scenario.Matchmaking.PublishAsync(CreateCountdown(7));

        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent
        {
            MatchCountdownCancelled = new MatchCountdownCancelled()
        });

        Assert.AreEqual(0, scenario.ViewModel.CountdownSeconds);
    }

    [TestMethod]
    public async Task SearchTask_MatchCancelled_ResumesSearchAsync()
    {
        await using SearchScenario scenario = new SearchScenario();
        await scenario.Matchmaking.PublishAsync(CreateCountdown(7));

        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent
        {
            MatchCountdownCancelled = new MatchCountdownCancelled()
        });

        Assert.IsTrue(scenario.ViewModel.IsSearching);
    }

    [TestMethod]
    public async Task SearchTask_MatchCancelled_ClearsOpponentAvatarAsync()
    {
        await using SearchScenario scenario = new SearchScenario();
        await scenario.Matchmaking.PublishAsync(CreateCountdown(7));

        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent
        {
            MatchCountdownCancelled = new MatchCountdownCancelled()
        });

        Assert.IsNull(scenario.ViewModel.OpponentAvatarId);
    }

    [TestMethod]
    public async Task
        SearchTask_RequeuedAfterCancellation_PreservesOpponentDisconnectedNoticeAsync()
    {
        await using SearchScenario scenario = new SearchScenario();
        await scenario.Matchmaking.PublishAsync(CreateCountdown());
        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent
        {
            MatchCountdownCancelled = new MatchCountdownCancelled()
        });

        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent
        {
            SearchQueued = new SearchQueued()
        });

        Assert.AreEqual(GetLocalizedMessage("SearchingOpponent_Msg_OpponentDisconnected"),
            scenario.ViewModel.StatusMessage);
    }

    [TestMethod]
    public async Task CancelCommand_WaitingForMatch_CancelsSearchAsync()
    {
        await using SearchScenario scenario = new SearchScenario();
        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent
        {
            SearchQueued = new SearchQueued()
        });

        scenario.ViewModel.CancelCommand.Execute(null);
        await scenario.ViewModel.SearchTask.WaitAsync(completionTimeout);

        Assert.IsTrue(scenario.Matchmaking.ReadCancellation.IsCancellationRequested);
    }

    [TestMethod]
    public async Task CancelCommand_WaitingForMatch_ReturnsToMenuAsync()
    {
        await using SearchScenario scenario = new SearchScenario();
        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent
        {
            SearchQueued = new SearchQueued()
        });

        scenario.ViewModel.CancelCommand.Execute(null);
        await scenario.ViewModel.SearchTask.WaitAsync(completionTimeout);

        Assert.AreSequenceEqual(
            new[] { nameof(INavigationService.NavigateToMainMenu) },
            scenario.Navigation.Calls.ToArray());
    }

    [TestMethod]
    public async Task SearchTask_GamePrepared_WaitsForStartBeforeNavigatingAsync()
    {
        using GameplaySession prepared = CreateGameplaySession();
        PublicMatchSearchContext searchContext = CreateGuestSearchContext(prepared);
        await using SearchScenario scenario = new SearchScenario(searchContext);

        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent
        {
            PublicGamePrepared = new PublicGamePrepared { GameId = 42 }
        });

        Assert.IsEmpty(scenario.Navigation.Calls);
    }

    [TestMethod]
    public async Task SearchTask_PublicGameStarted_NavigatesOnceAsync()
    {
        PublicGameStarted game = new PublicGameStarted
        {
            GameId = 42,
            OpponentName = "Opponent",
            StoneColor = "Black"
        };
        using GameplaySession prepared = CreateGameplaySession();
        await using SearchScenario scenario =
            new SearchScenario(CreateGuestSearchContext(prepared));
        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent
        {
            PublicGamePrepared = new PublicGamePrepared { GameId = game.GameId }
        });
        PublicMatchNavigationContext expected = new PublicMatchNavigationContext(
            game, true, "Guest-Player")
        {
            PreparedSession = prepared
        };

        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent { PublicGameStarted = game });
        await scenario.ViewModel.SearchTask.WaitAsync(completionTimeout);

        Assert.AreSequenceEqual(
            new[] { nameof(INavigationService.NavigateToPublicGame) },
            scenario.Navigation.Calls.ToArray());
    }

    [TestMethod]
    public async Task SearchTask_PublicGameStarted_PreservesIdentityAndPreparedSessionAsync()
    {
        PublicGameStarted game = new PublicGameStarted
        {
            GameId = 42,
            OpponentName = "Opponent",
            StoneColor = "Black"
        };
        using GameplaySession prepared = CreateGameplaySession();
        await using SearchScenario scenario =
            new SearchScenario(CreateGuestSearchContext(prepared));
        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent
        {
            PublicGamePrepared = new PublicGamePrepared { GameId = game.GameId }
        });
        PublicMatchNavigationContext expected = new PublicMatchNavigationContext(
            game, true, "Guest-Player")
        {
            PreparedSession = prepared
        };

        await scenario.Matchmaking.PublishAsync(new MatchmakingEvent { PublicGameStarted = game });
        await scenario.ViewModel.SearchTask.WaitAsync(completionTimeout);

        Assert.AreEqual(expected, scenario.Navigation.LastNavigationArgument);
    }

    [TestMethod]
    [DataRow(StatusCode.Unavailable, "Connection_Err_Unavailable")]
    [DataRow(StatusCode.DeadlineExceeded, "Connection_Err_Unavailable")]
    [DataRow(StatusCode.Cancelled, "SearchingOpponent_Err_ConnectionClosed")]
    [DataRow(StatusCode.Unknown, "SearchingOpponent_Err_ConnectionClosed")]
    public async Task SearchTask_StreamFails_ShowsLocalizedFailureMessageAsync(
        StatusCode status, string messageKey)
    {
        await using SearchScenario scenario = new SearchScenario();
        await scenario.Matchmaking.PublishAsync(CreateCountdown());

        scenario.Matchmaking.Fail(status);
        await scenario.ViewModel.SearchTask.WaitAsync(completionTimeout);
        GameOverDialogViewModel? dialog =
            scenario.Navigation.OpenedDialog as GameOverDialogViewModel;

        Assert.AreEqual(GetLocalizedMessage(messageKey), dialog?.Message);
    }

    [TestMethod]
    public async Task SearchTask_StreamFails_ReturnsToLobbyBeforeShowingAlertAsync()
    {
        await using SearchScenario scenario = new SearchScenario();
        await scenario.Matchmaking.PublishAsync(CreateCountdown());

        scenario.Matchmaking.Fail(StatusCode.Unavailable);
        await scenario.ViewModel.SearchTask.WaitAsync(completionTimeout);

        Assert.AreSequenceEqual(
            new[]
            {
                nameof(INavigationService.NavigateToMainMenu),
                nameof(INavigationService.OpenDialog)
            },
            scenario.Navigation.Calls.ToArray());
    }

    [TestMethod]
    public async Task SearchTask_StreamFails_ShowsConnectionClosedTitleAsync()
    {
        await using SearchScenario scenario = new SearchScenario();
        await scenario.Matchmaking.PublishAsync(CreateCountdown());

        scenario.Matchmaking.Fail(StatusCode.Unavailable);
        await scenario.ViewModel.SearchTask.WaitAsync(completionTimeout);
        GameOverDialogViewModel? dialog =
            scenario.Navigation.OpenedDialog as GameOverDialogViewModel;

        Assert.AreEqual(GetLocalizedMessage("SearchingOpponent_Title_ConnectionClosed"),
            dialog?.Title);
    }

    [TestMethod]
    public async Task SearchTask_StreamFails_StartsWithActiveCountdownAsync()
    {
        await using SearchScenario scenario = new SearchScenario();
        await scenario.Matchmaking.PublishAsync(CreateCountdown());
        int previousSeconds = scenario.ViewModel.CountdownSeconds;

        scenario.Matchmaking.Fail(StatusCode.Unavailable);
        await scenario.ViewModel.SearchTask.WaitAsync(completionTimeout);

        Assert.IsGreaterThan(0, previousSeconds);
    }

    [TestMethod]
    public async Task SearchTask_StreamFails_ClearsCountdownAsync()
    {
        await using SearchScenario scenario = new SearchScenario();
        await scenario.Matchmaking.PublishAsync(CreateCountdown());

        scenario.Matchmaking.Fail(StatusCode.Unavailable);
        await scenario.ViewModel.SearchTask.WaitAsync(completionTimeout);

        Assert.AreEqual(0, scenario.ViewModel.CountdownSeconds);
    }

    [TestMethod]
    public async Task SearchTask_StreamEndsNormally_ShowsConnectionClosedMessageAsync()
    {
        await using SearchScenario scenario = new SearchScenario();
        await scenario.Matchmaking.PublishAsync(CreateCountdown());

        scenario.Matchmaking.Complete();
        await scenario.ViewModel.SearchTask.WaitAsync(completionTimeout);
        GameOverDialogViewModel? dialog =
            scenario.Navigation.OpenedDialog as GameOverDialogViewModel;

        Assert.AreEqual(GetLocalizedMessage("SearchingOpponent_Err_ConnectionClosed"),
            dialog?.Message);
    }

    [TestMethod]
    public async Task SearchTask_InvalidGuestIdentity_ReturnsToLoginAsync()
    {
        using GameplaySession prepared = CreateGameplaySession();
        await using SearchScenario scenario = new SearchScenario(
            CreateGuestSearchContext(prepared));

        scenario.Matchmaking.Fail(StatusCode.Unauthenticated);
        await scenario.ViewModel.SearchTask.WaitAsync(completionTimeout);

        Assert.AreSequenceEqual(
            new[] { nameof(INavigationService.SignOutAfterSessionExpired) },
            scenario.Navigation.Calls.ToArray());
    }

    [TestMethod]
    public async Task SearchTask_InvalidGuestIdentity_CancelsSearchAsync()
    {
        using GameplaySession prepared = CreateGameplaySession();
        await using SearchScenario scenario = new SearchScenario(
            CreateGuestSearchContext(prepared));
        await scenario.Matchmaking.PublishAsync(CreateCountdown());

        scenario.Matchmaking.Fail(StatusCode.Unauthenticated);
        await scenario.ViewModel.SearchTask.WaitAsync(completionTimeout);

        Assert.IsTrue(scenario.Matchmaking.ReadCancellation.IsCancellationRequested);
    }

    private static MatchmakingEvent CreateCountdown(int opponentAvatarId = 0)
    {
        return new MatchmakingEvent
        {
            MatchCountdownStarted = new MatchCountdownStarted
            {
                OpponentName = "Opponent",
                OpponentAvatarId = opponentAvatarId,
                CountdownEndsAtUnixMilliseconds = DateTimeOffset.UtcNow
                    .Add(testCountdownDuration).ToUnixTimeMilliseconds()
            }
        };
    }

    private static string? GetLocalizedMessage(string resourceKey)
    {
        return Resources.ResourceManager.GetString(resourceKey, CultureInfo.CurrentUICulture);
    }

    private static GameplaySession CreateGameplaySession()
    {
        StubGameSessionClient gameClient = new StubGameSessionClient();
        gameClient.Streams.Enqueue(new StubGameSessionStream());
        return new GameplaySession(gameClient);
    }

    private static PublicMatchSearchContext CreateGuestSearchContext(GameplaySession prepared)
    {
        return new PublicMatchSearchContext(
            new ClientSessionContext { PlayerName = "Guest-Player", IsGuest = true },
            () => prepared);
    }

    private sealed class SearchScenario : IAsyncDisposable
    {
        public SearchScenario(PublicMatchSearchContext? searchContext = null)
        {
            INavigationService navigation =
                DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
            Navigation = (RecordingNavigationProxy)navigation;
            Matchmaking = new ControlledMatchmakingClient();
            PublicMatchSearchContext effectiveContext = searchContext
                ?? new PublicMatchSearchContext(
                new ClientSessionContext { PlayerName = "Player" },
                () => throw new InvalidOperationException("Game preparation is not expected."));
            ViewModel = new SearchingOpponentViewModel(navigation, Matchmaking, effectiveContext);
        }

        public RecordingNavigationProxy Navigation
        {
            get;
        }

        public ControlledMatchmakingClient Matchmaking
        {
            get;
        }

        public SearchingOpponentViewModel ViewModel
        {
            get;
        }

        public async ValueTask DisposeAsync()
        {
            ViewModel.Dispose();
            Matchmaking.Complete();
            await ViewModel.SearchTask.WaitAsync(completionTimeout);
        }
    }

    private sealed class ControlledMatchmakingClient : IMatchmakingClient
    {
        private readonly Channel<(MatchmakingEvent Notification, TaskCompletionSource Processed)>
            _events = Channel.CreateUnbounded<
                (MatchmakingEvent Notification, TaskCompletionSource Processed)>();

        public CancellationToken ReadCancellation
        {
            get; private set;
        }

        public async Task PublishAsync(MatchmakingEvent notification)
        {
            TaskCompletionSource processed = new TaskCompletionSource(
                TaskCreationOptions.RunContinuationsAsynchronously);
            await _events.Writer.WriteAsync((notification, processed));
            await processed.Task.WaitAsync(completionTimeout);
        }

        public void Fail(StatusCode status)
        {
            _events.Writer.TryComplete(new RpcException(
                new Status(status, "PRIVATE_MATCHMAKING_DETAIL")));
        }

        public void Fail(RpcException failure)
        {
            _events.Writer.TryComplete(failure);
        }

        public void Complete()
        {
            _events.Writer.TryComplete();
        }

        public async IAsyncEnumerable<MatchmakingEvent> SearchPublicMatchAsync(
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            ReadCancellation = cancellationToken;
            await foreach ((MatchmakingEvent notification, TaskCompletionSource processed) in
                _events.Reader.ReadAllAsync(cancellationToken))
            {
                try
                {
                    yield return notification;
                }
                finally
                {
                    processed.TrySetResult();
                }
            }
        }
    }
}
