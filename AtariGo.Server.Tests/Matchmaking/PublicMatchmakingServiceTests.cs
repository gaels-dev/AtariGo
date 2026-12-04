using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Matchmaking;
using AtariGo.Server.Tests.RoomInvitations;

namespace AtariGo.Server.Tests.Matchmaking;
[TestClass]
[TestCategory("Unit")]
public sealed class PublicMatchmakingServiceTests
{
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    private readonly ManualTimeProvider _time = new ManualTimeProvider();

    private readonly ControlledPublicGameLifecycleService _lifecycle = new ControlledPublicGameLifecycleService(
        );

    private readonly PublicMatchmakingService _service;

    public PublicMatchmakingServiceTests()
    {
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(_time);
        _service = new PublicMatchmakingService(queue, _lifecycle, _time);
    }


    [TestMethod]
    public async Task ReadEventsAsync_TimerWakesBeforeDeadline_HasBlackTicketAsync()
    {
        AdvancingMatchmakingTimeProvider time = new AdvancingMatchmakingTimeProvider(true);
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(time);
        PublicMatchmakingService service = new PublicMatchmakingService(queue, _lifecycle, time);
        MatchmakingTicket? blackTicket = service.Join(
            new MatchmakingPlayer { PlayerKey = "Black", DisplayName = "Black" });
        service.Join(new MatchmakingPlayer { PlayerKey = "White", DisplayName = "White" });
        Assert.IsNotNull(blackTicket);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<MatchmakingNotification> reader = service.ReadEventsAsync(
            blackTicket,
            timeout.Token).GetAsyncEnumerator();
        {
            _ = await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _lifecycle.Completion.SetResult(42);
        _ = await reader.MoveNextAsync();
        ConfirmBothPlayers();
        bool receivedGame = await reader.MoveNextAsync();
    }


    [TestMethod]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout2")]
    [DataRow("AcceptsReaderMoveNextAsync")]
    [DataRow("AcceptsReceivedGame")]
    [DataRow("AcceptsTimeTimerCount")]
    public async Task ReadEventsAsync_TimerWakesBeforeDeadline_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        AdvancingMatchmakingTimeProvider time = new AdvancingMatchmakingTimeProvider(true);
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(time);
        PublicMatchmakingService service = new PublicMatchmakingService(queue, _lifecycle, time);
        MatchmakingTicket? blackTicket = service.Join(
            new MatchmakingPlayer { PlayerKey = "Black", DisplayName = "Black" });
        service.Join(new MatchmakingPlayer { PlayerKey = "White", DisplayName = "White" });
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<MatchmakingNotification> reader = service.ReadEventsAsync(
            blackTicket!,
            timeout.Token).GetAsyncEnumerator();
        {
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout"] = await reader.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout2"] = await reader.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
        }

        _lifecycle.Completion.SetResult(42);
        observations["AcceptsReaderMoveNextAsync"] = await reader.MoveNextAsync();
        ConfirmBothPlayers();
        bool receivedGame = await reader.MoveNextAsync();
        observations["AcceptsReceivedGame"] = receivedGame;
        observations["AcceptsTimeTimerCount"] = time.TimerCount >= 2;
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task ReadEventsAsync_TimerWakesBeforeDeadline_HasTypeReaderCurrentAsync()
    {
        AdvancingMatchmakingTimeProvider time = new AdvancingMatchmakingTimeProvider(true);
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(time);
        PublicMatchmakingService service = new PublicMatchmakingService(queue, _lifecycle, time);
        MatchmakingTicket? blackTicket = service.Join(
            new MatchmakingPlayer { PlayerKey = "Black", DisplayName = "Black" });
        service.Join(new MatchmakingPlayer { PlayerKey = "White", DisplayName = "White" });
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<MatchmakingNotification> reader = service.ReadEventsAsync(
            blackTicket!,
            timeout.Token).GetAsyncEnumerator();
        {
            _ = await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            Assert.IsInstanceOfType<SearchQueuedNotification>(reader.Current);
            _ = await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _lifecycle.Completion.SetResult(42);
        _ = await reader.MoveNextAsync();
        ConfirmBothPlayers();
        bool receivedGame = await reader.MoveNextAsync();
    }


    [TestMethod]
    public async Task ReadEventsAsync_TimerWakesBeforeDeadline_HasTypeReaderCurrent4Async()
    {
        AdvancingMatchmakingTimeProvider time = new AdvancingMatchmakingTimeProvider(true);
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(time);
        PublicMatchmakingService service = new PublicMatchmakingService(queue, _lifecycle, time);
        MatchmakingTicket? blackTicket = service.Join(
            new MatchmakingPlayer { PlayerKey = "Black", DisplayName = "Black" });
        service.Join(new MatchmakingPlayer { PlayerKey = "White", DisplayName = "White" });
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<MatchmakingNotification> reader = service.ReadEventsAsync(
            blackTicket!,
            timeout.Token).GetAsyncEnumerator();
        {
            _ = await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            Assert.IsInstanceOfType<MatchCountdownStartedNotification>(reader.Current);
        }

        _lifecycle.Completion.SetResult(42);
        _ = await reader.MoveNextAsync();
        ConfirmBothPlayers();
        bool receivedGame = await reader.MoveNextAsync();
    }


    [TestMethod]
    public async Task ReadEventsAsync_TimerWakesBeforeDeadline_HasTypeReaderCurrent5Async()
    {
        AdvancingMatchmakingTimeProvider time = new AdvancingMatchmakingTimeProvider(true);
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(time);
        PublicMatchmakingService service = new PublicMatchmakingService(queue, _lifecycle, time);
        MatchmakingTicket? blackTicket = service.Join(
            new MatchmakingPlayer { PlayerKey = "Black", DisplayName = "Black" });
        service.Join(new MatchmakingPlayer { PlayerKey = "White", DisplayName = "White" });
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<MatchmakingNotification> reader = service.ReadEventsAsync(
            blackTicket!,
            timeout.Token).GetAsyncEnumerator();
        {
            _ = await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _lifecycle.Completion.SetResult(42);
        _ = await reader.MoveNextAsync();
        Assert.IsInstanceOfType<PublicGamePreparedNotification>(reader.Current);
        ConfirmBothPlayers();
        bool receivedGame = await reader.MoveNextAsync();
    }


    [TestMethod]
    [DataRow("MatchesPublicGameStartedNotificationReaderCurrentGameId")]
    [DataRow("MatchesLifecycleCreationCount")]
    public async Task ReadEventsAsync_TimerWakesBeforeDeadline_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        AdvancingMatchmakingTimeProvider time = new AdvancingMatchmakingTimeProvider(true);
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(time);
        PublicMatchmakingService service = new PublicMatchmakingService(queue, _lifecycle, time);
        MatchmakingTicket? blackTicket = service.Join(
            new MatchmakingPlayer { PlayerKey = "Black", DisplayName = "Black" });
        service.Join(new MatchmakingPlayer { PlayerKey = "White", DisplayName = "White" });
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<MatchmakingNotification> reader = service.ReadEventsAsync(
            blackTicket!,
            timeout.Token).GetAsyncEnumerator();
        {
            _ = await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _lifecycle.Completion.SetResult(42);
        _ = await reader.MoveNextAsync();
        ConfirmBothPlayers();
        bool receivedGame = await reader.MoveNextAsync();
        observations["MatchesPublicGameStartedNotificationReaderCurrentGameId"] = (
            (object? )(long)(42),
            (object? )(((PublicGameStartedNotification)reader.Current).GameId));
        observations["MatchesLifecycleCreationCount"] = (
            (object? )(1),
            (object? )(_lifecycle.CreationCount));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout2")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout3")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout4")]
    [DataRow("AcceptsBlackMoveNextAsync")]
    [DataRow("AcceptsWhiteMoveNextAsync")]
    [DataRow("AcceptsWaitedForCreation")]
    [DataRow("AcceptsReceivedAllHasEventHasEvent")]
    public async Task ReadEventsAsync_TwoReadersAfterCountdown_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout"] = await black.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout2"] = await black.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
        }

        {
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout3"] = await white.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout4"] = await white.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        bool waitedForCreation = !blackReading.IsCompleted && !whiteReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        bool[] received = await Task.WhenAll(
            blackReading,
            whiteReading).WaitAsync(completionTimeout);
        ConfirmBothPlayers();
        observations["AcceptsBlackMoveNextAsync"] = await black.MoveNextAsync();
        observations["AcceptsWhiteMoveNextAsync"] = await white.MoveNextAsync();
        observations["AcceptsWaitedForCreation"] = waitedForCreation;
        observations["AcceptsReceivedAllHasEventHasEvent"] = received.All(hasEvent => hasEvent);
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("HasTypeBlackCurrent")]
    [DataRow("HasTypeWhiteCurrent")]
    public async Task ReadEventsAsync_TwoReadersAfterCountdown_IsInstanceOfTypeExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeBlackCurrent"] = black.Current;
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeWhiteCurrent"] = white.Current;
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        bool waitedForCreation = !blackReading.IsCompleted && !whiteReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        bool[] received = await Task.WhenAll(
            blackReading,
            whiteReading).WaitAsync(completionTimeout);
        ConfirmBothPlayers();
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        _ = received.All(hasEvent => hasEvent);
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        object? actualObservation = observations[observationName];
        Assert.IsInstanceOfType<SearchQueuedNotification>(actualObservation);
    }


    [TestMethod]
    [DataRow("HasTypeBlackCurrent")]
    [DataRow("HasTypeWhiteCurrent")]
    public async Task ReadEventsAsync_TwoReadersAfterCountdown_IsInstanceOfTypeExpectedValues3Async(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeBlackCurrent"] = black.Current;
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeWhiteCurrent"] = white.Current;
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        bool waitedForCreation = !blackReading.IsCompleted && !whiteReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        bool[] received = await Task.WhenAll(
            blackReading,
            whiteReading).WaitAsync(completionTimeout);
        ConfirmBothPlayers();
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        _ = received.All(hasEvent => hasEvent);
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        object? actualObservation = observations[observationName];
        Assert.IsInstanceOfType<MatchCountdownStartedNotification>(actualObservation);
    }


    [TestMethod]
    [DataRow("HasTypeBlackCurrent")]
    [DataRow("HasTypeWhiteCurrent")]
    public async Task ReadEventsAsync_TwoReadersAfterCountdown_IsInstanceOfTypeExpectedValues4Async(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        bool waitedForCreation = !blackReading.IsCompleted && !whiteReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        bool[] received = await Task.WhenAll(
            blackReading,
            whiteReading).WaitAsync(completionTimeout);
        observations["HasTypeBlackCurrent"] = black.Current;
        observations["HasTypeWhiteCurrent"] = white.Current;
        ConfirmBothPlayers();
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        _ = received.All(hasEvent => hasEvent);
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        object? actualObservation = observations[observationName];
        Assert.IsInstanceOfType<PublicGamePreparedNotification>(actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesLifecycleCreationCount")]
    [DataRow("MatchesPublicGameStartedNotificationBlackCurrentGameId")]
    [DataRow("MatchesPublicGameStartedNotificationWhiteCurrentGameId")]
    [DataRow("MatchesPublicGameStartedNotificationBlackCurrentStoneColor")]
    [DataRow("MatchesPublicGameStartedNotificationWhiteCurrentStoneColor")]
    [DataRow("MatchesLifecycleRequestConfigurationCaptureGoal")]
    [DataRow("MatchesLifecycleRequestConfigurationGameTimeSeconds")]
    [DataRow("MatchesLifecycleRequestConfigurationTurnTimeSeconds")]
    public async Task ReadEventsAsync_TwoReadersAfterCountdown_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        bool waitedForCreation = !blackReading.IsCompleted && !whiteReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        bool[] received = await Task.WhenAll(
            blackReading,
            whiteReading).WaitAsync(completionTimeout);
        ConfirmBothPlayers();
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        _ = received.All(hasEvent => hasEvent);
        observations["MatchesLifecycleCreationCount"] = (
            (object? )(1),
            (object? )(_lifecycle.CreationCount));
        observations["MatchesPublicGameStartedNotificationBlackCurrentGameId"] = (
            (object? )(long)(42),
            (object? )(((PublicGameStartedNotification)black.Current).GameId));
        observations["MatchesPublicGameStartedNotificationWhiteCurrentGameId"] = (
            (object? )(long)(42),
            (object? )(((PublicGameStartedNotification)white.Current).GameId));
        observations["MatchesPublicGameStartedNotificationBlackCurrentStoneColor"] = (
            (object? )("Black"),
            (object? )(((PublicGameStartedNotification)black.Current).StoneColor));
        observations["MatchesPublicGameStartedNotificationWhiteCurrentStoneColor"] = (
            (object? )("White"),
            (object? )(((PublicGameStartedNotification)white.Current).StoneColor));
        observations["MatchesLifecycleRequestConfigurationCaptureGoal"] = (
            (object? )(1),
            (object? )(_lifecycle.Request!.Configuration.CaptureGoal));
        observations["MatchesLifecycleRequestConfigurationGameTimeSeconds"] = (
            (object? )(PublicGameRules.GameTimeSeconds),
            (object? )(_lifecycle.Request!.Configuration.GameTimeSeconds));
        observations["MatchesLifecycleRequestConfigurationTurnTimeSeconds"] = (
            (object? )(PublicGameRules.TurnTimeSeconds),
            (object? )(_lifecycle.Request!.Configuration.TurnTimeSeconds));
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("RejectsBlackMoveNextAsync")]
    [DataRow("RejectsWhiteMoveNextAsync")]
    public async Task ReadEventsAsync_TwoReadersAfterCountdown_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        bool waitedForCreation = !blackReading.IsCompleted && !whiteReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        bool[] received = await Task.WhenAll(
            blackReading,
            whiteReading).WaitAsync(completionTimeout);
        ConfirmBothPlayers();
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        _ = received.All(hasEvent => hasEvent);
        observations["RejectsBlackMoveNextAsync"] = await black.MoveNextAsync();
        observations["RejectsWhiteMoveNextAsync"] = await white.MoveNextAsync();
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout2")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout3")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout4")]
    [DataRow("AcceptsWaitedForCountdown")]
    [DataRow("AcceptsCancelledRequeued")]
    public async Task ReadEventsAsync_CancelledDuringCountdown_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        MatchmakingTicket leavingTicket = Join("Leaving");
        MatchmakingTicket remainingTicket = Join("Remaining");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> leaving = CreateReader(
            leavingTicket,
            cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> remaining = CreateReader(
            remainingTicket);
        {
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout"] = await leaving.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout2"] = await leaving.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
        }

        {
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout3"] = await remaining.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout4"] = await remaining.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
        }

        Task<bool> waiting = leaving.MoveNextAsync().AsTask();
        bool waitedForCountdown = !waiting.IsCompleted;
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => waiting.WaitAsync(completionTimeout));
        bool cancelled = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        MatchmakingNotification cancellationEvent = remaining.Current;
        bool requeued = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        observations["AcceptsWaitedForCountdown"] = waitedForCountdown;
        observations["AcceptsCancelledRequeued"] = cancelled && requeued;
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("HasTypeLeavingCurrent")]
    [DataRow("HasTypeRemainingCurrent")]
    [DataRow("HasTypeRemainingCurrent2")]
    public async Task ReadEventsAsync_CancelledDuringCountdown_IsInstanceOfTypeExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        MatchmakingTicket leavingTicket = Join("Leaving");
        MatchmakingTicket remainingTicket = Join("Remaining");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> leaving = CreateReader(
            leavingTicket,
            cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> remaining = CreateReader(
            remainingTicket);
        {
            _ = await leaving.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeLeavingCurrent"] = leaving.Current;
            _ = await leaving.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeRemainingCurrent"] = remaining.Current;
            _ = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        Task<bool> waiting = leaving.MoveNextAsync().AsTask();
        bool waitedForCountdown = !waiting.IsCompleted;
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => waiting.WaitAsync(completionTimeout));
        bool cancelled = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        MatchmakingNotification cancellationEvent = remaining.Current;
        bool requeued = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        observations["HasTypeRemainingCurrent2"] = remaining.Current;
        object? actualObservation = observations[observationName];
        Assert.IsInstanceOfType<SearchQueuedNotification>(actualObservation);
    }


    [TestMethod]
    [DataRow("HasTypeLeavingCurrent")]
    [DataRow("HasTypeRemainingCurrent")]
    public async Task ReadEventsAsync_CancelledDuringCountdown_IsInstanceOfTypeExpectedValues3Async(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        MatchmakingTicket leavingTicket = Join("Leaving");
        MatchmakingTicket remainingTicket = Join("Remaining");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> leaving = CreateReader(
            leavingTicket,
            cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> remaining = CreateReader(
            remainingTicket);
        {
            _ = await leaving.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await leaving.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeLeavingCurrent"] = leaving.Current;
        }

        {
            _ = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeRemainingCurrent"] = remaining.Current;
        }

        Task<bool> waiting = leaving.MoveNextAsync().AsTask();
        bool waitedForCountdown = !waiting.IsCompleted;
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => waiting.WaitAsync(completionTimeout));
        bool cancelled = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        MatchmakingNotification cancellationEvent = remaining.Current;
        bool requeued = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        object? actualObservation = observations[observationName];
        Assert.IsInstanceOfType<MatchCountdownStartedNotification>(actualObservation);
    }


    [TestMethod]
    public async Task
        ReadEventsAsync_CancelledDuringCountdown_ThrowsAsyncWaitingWaitAsyncCompletionTimeoutAsync()
    {
        MatchmakingTicket leavingTicket = Join("Leaving");
        MatchmakingTicket remainingTicket = Join("Remaining");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> leaving = CreateReader(
            leavingTicket,
            cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> remaining = CreateReader(
            remainingTicket);
        {
            _ = await leaving.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await leaving.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        Task<bool> waiting = leaving.MoveNextAsync().AsTask();
        bool waitedForCountdown = !waiting.IsCompleted;
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => waiting.WaitAsync(completionTimeout));
        bool cancelled = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        MatchmakingNotification cancellationEvent = remaining.Current;
        bool requeued = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
    }


    [TestMethod]
    public async Task ReadEventsAsync_CancelledDuringCountdown_HasTypeCancellationEvent5Async()
    {
        MatchmakingTicket leavingTicket = Join("Leaving");
        MatchmakingTicket remainingTicket = Join("Remaining");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> leaving = CreateReader(
            leavingTicket,
            cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> remaining = CreateReader(
            remainingTicket);
        {
            _ = await leaving.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await leaving.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        Task<bool> waiting = leaving.MoveNextAsync().AsTask();
        bool waitedForCountdown = !waiting.IsCompleted;
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => waiting.WaitAsync(completionTimeout));
        bool cancelled = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        MatchmakingNotification cancellationEvent = remaining.Current;
        bool requeued = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        Assert.IsInstanceOfType<MatchCountdownCancelledNotification>(cancellationEvent);
    }


    [TestMethod]
    public async Task ReadEventsAsync_CancelledDuringCountdown_MatchesLifecycleCreationCountAsync()
    {
        MatchmakingTicket leavingTicket = Join("Leaving");
        MatchmakingTicket remainingTicket = Join("Remaining");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> leaving = CreateReader(
            leavingTicket,
            cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> remaining = CreateReader(
            remainingTicket);
        {
            _ = await leaving.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await leaving.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        Task<bool> waiting = leaving.MoveNextAsync().AsTask();
        bool waitedForCountdown = !waiting.IsCompleted;
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => waiting.WaitAsync(completionTimeout));
        bool cancelled = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        MatchmakingNotification cancellationEvent = remaining.Current;
        bool requeued = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        Assert.AreEqual(0, _lifecycle.CreationCount);
    }


    [TestMethod]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout2")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout3")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout4")]
    public async Task ReadEventsAsync_CreationFails_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout"] = await black.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout2"] = await black.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
        }

        {
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout3"] = await white.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout4"] = await white.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(new InvalidOperationException("Creation failed."));
        InvalidOperationException failure = await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => blackReading.WaitAsync(completionTimeout));
        InvalidOperationException opponentFailure = await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => whiteReading.WaitAsync(completionTimeout));
        _ = Join("Black");
        _ = Join("White");
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("HasTypeBlackCurrent")]
    [DataRow("HasTypeWhiteCurrent")]
    public async Task ReadEventsAsync_CreationFails_IsInstanceOfTypeExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeBlackCurrent"] = black.Current;
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeWhiteCurrent"] = white.Current;
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(new InvalidOperationException("Creation failed."));
        InvalidOperationException failure = await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => blackReading.WaitAsync(completionTimeout));
        InvalidOperationException opponentFailure = await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => whiteReading.WaitAsync(completionTimeout));
        _ = Join("Black");
        _ = Join("White");
        object? actualObservation = observations[observationName];
        Assert.IsInstanceOfType<SearchQueuedNotification>(actualObservation);
    }


    [TestMethod]
    [DataRow("HasTypeBlackCurrent")]
    [DataRow("HasTypeWhiteCurrent")]
    public async Task ReadEventsAsync_CreationFails_IsInstanceOfTypeExpectedValues3Async(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeBlackCurrent"] = black.Current;
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeWhiteCurrent"] = white.Current;
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(new InvalidOperationException("Creation failed."));
        InvalidOperationException failure = await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => blackReading.WaitAsync(completionTimeout));
        InvalidOperationException opponentFailure = await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => whiteReading.WaitAsync(completionTimeout));
        _ = Join("Black");
        _ = Join("White");
        object? actualObservation = observations[observationName];
        Assert.IsInstanceOfType<MatchCountdownStartedNotification>(actualObservation);
    }


    [TestMethod]
    public async Task
        ReadEventsAsync_CreationFails_ThrowsAsyncBlackReadingWaitAsyncCompletionTimeoutAsync()
    {
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(new InvalidOperationException("Creation failed."));
        InvalidOperationException failure = await Assert.ThrowsAsync<InvalidOperationException>(
            () => blackReading.WaitAsync(completionTimeout));
        InvalidOperationException opponentFailure = await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => whiteReading.WaitAsync(completionTimeout));
        _ = Join("Black");
        _ = Join("White");
    }


    [TestMethod]
    public async Task
        ReadEventsAsync_CreationFails_ThrowsAsyncWhiteReadingWaitAsyncCompletionTimeout5Async()
    {
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(new InvalidOperationException("Creation failed."));
        InvalidOperationException failure = await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => blackReading.WaitAsync(completionTimeout));
        InvalidOperationException opponentFailure = await Assert.ThrowsAsync<InvalidOperationException>(
            () => whiteReading.WaitAsync(completionTimeout));
        _ = Join("Black");
        _ = Join("White");
    }


    [TestMethod]
    [DataRow("MatchesFailureMessage")]
    [DataRow("MatchesLifecycleCreationCount")]
    public async Task ReadEventsAsync_CreationFails_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(new InvalidOperationException("Creation failed."));
        InvalidOperationException failure = await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => blackReading.WaitAsync(completionTimeout));
        InvalidOperationException opponentFailure = await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => whiteReading.WaitAsync(completionTimeout));
        observations["MatchesFailureMessage"] = (
            (object? )("Creation failed."),
            (object? )(failure.Message));
        observations["MatchesLifecycleCreationCount"] = (
            (object? )(1),
            (object? )(_lifecycle.CreationCount));
        _ = Join("Black");
        _ = Join("White");
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ReadEventsAsync_CreationFails_KeepsOpponentFailureAsync()
    {
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(new InvalidOperationException("Creation failed."));
        InvalidOperationException failure = await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => blackReading.WaitAsync(completionTimeout));
        InvalidOperationException opponentFailure = await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => whiteReading.WaitAsync(completionTimeout));
        Assert.AreSame(failure, opponentFailure);
        _ = Join("Black");
        _ = Join("White");
    }


    [TestMethod]
    [DataRow("HasJoinBlack")]
    [DataRow("HasJoinWhite")]
    public async Task ReadEventsAsync_CreationFails_ProvidesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(new InvalidOperationException("Creation failed."));
        InvalidOperationException failure = await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => blackReading.WaitAsync(completionTimeout));
        InvalidOperationException opponentFailure = await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => whiteReading.WaitAsync(completionTimeout));
        observations["HasJoinBlack"] = Join("Black");
        observations["HasJoinWhite"] = Join("White");
        object? actualObservation = observations[observationName];
        Assert.IsNotNull(actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout2")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout3")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout4")]
    [DataRow("AcceptsWhiteReadingWaitAsyncCompletionTimeout")]
    [DataRow("AcceptsLifecycleRequestEntryIsCancelled")]
    [DataRow("AcceptsContinuedCreation")]
    [DataRow("AcceptsRequeued")]
    public async Task ReadEventsAsync_CancelledDuringPreparation_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket,
            cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout"] = await black.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout2"] = await black.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
        }

        {
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout3"] = await white.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout4"] = await white.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        cancellation.Cancel();
        bool continuedCreation = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => blackReading.WaitAsync(completionTimeout));
        observations["AcceptsWhiteReadingWaitAsyncCompletionTimeout"] = await whiteReading.WaitAsync(
            completionTimeout);
        observations["AcceptsLifecycleRequestEntryIsCancelled"] = _lifecycle.Request!.Entry!.IsCancelled;
        _lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(false, default));
        bool requeued = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        observations["AcceptsContinuedCreation"] = continuedCreation;
        observations["AcceptsRequeued"] = requeued;
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("HasTypeBlackCurrent")]
    [DataRow("HasTypeWhiteCurrent")]
    public async Task
        ReadEventsAsync_CancelledDuringPreparation_IsInstanceOfTypeExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket,
            cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeBlackCurrent"] = black.Current;
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeWhiteCurrent"] = white.Current;
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        cancellation.Cancel();
        bool continuedCreation = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => blackReading.WaitAsync(completionTimeout));
        _ = await whiteReading.WaitAsync(completionTimeout);
        _lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(false, default));
        bool requeued = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        object? actualObservation = observations[observationName];
        Assert.IsInstanceOfType<SearchQueuedNotification>(actualObservation);
    }


    [TestMethod]
    [DataRow("HasTypeBlackCurrent")]
    [DataRow("HasTypeWhiteCurrent")]
    public async Task
        ReadEventsAsync_CancelledDuringPreparation_IsInstanceOfTypeExpectedValues3Async(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket,
            cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeBlackCurrent"] = black.Current;
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeWhiteCurrent"] = white.Current;
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        cancellation.Cancel();
        bool continuedCreation = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => blackReading.WaitAsync(completionTimeout));
        _ = await whiteReading.WaitAsync(completionTimeout);
        _lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(false, default));
        bool requeued = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        object? actualObservation = observations[observationName];
        Assert.IsInstanceOfType<MatchCountdownStartedNotification>(actualObservation);
    }


    [TestMethod]
    public async Task
        ReadEventsAsync_CancelledDuringPreparation_ThrowsAsyncBlackReadingWaitAsyncCompletionTimeoutAsync()
    {
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket,
            cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        cancellation.Cancel();
        bool continuedCreation = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => blackReading.WaitAsync(completionTimeout));
        _ = await whiteReading.WaitAsync(completionTimeout);
        _lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(false, default));
        bool requeued = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
    }


    [TestMethod]
    public async Task ReadEventsAsync_CancelledDuringPreparation_HasTypeWhiteCurrent5Async()
    {
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket,
            cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        cancellation.Cancel();
        bool continuedCreation = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => blackReading.WaitAsync(completionTimeout));
        _ = await whiteReading.WaitAsync(completionTimeout);
        Assert.IsInstanceOfType<PublicGamePreparedNotification>(white.Current);
        _lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(false, default));
        bool requeued = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
    }


    [TestMethod]
    public async Task ReadEventsAsync_CancelledDuringPreparation_HasTypeWhiteCurrent6Async()
    {
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket,
            cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        cancellation.Cancel();
        bool continuedCreation = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => blackReading.WaitAsync(completionTimeout));
        _ = await whiteReading.WaitAsync(completionTimeout);
        _lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(false, default));
        bool requeued = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        Assert.IsInstanceOfType<MatchCountdownCancelledNotification>(white.Current);
    }


    [TestMethod]
    public async Task
        ReadEventsAsync_CancelledDuringPreparation_RejectsLifecycleCreationCancellationCanBeCanceledAsync()
    {
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket,
            cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        cancellation.Cancel();
        bool continuedCreation = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => blackReading.WaitAsync(completionTimeout));
        _ = await whiteReading.WaitAsync(completionTimeout);
        _lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(false, default));
        bool requeued = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        Assert.IsFalse(_lifecycle.CreationCancellation.CanBeCanceled);
    }


    [TestMethod]
    public async Task
        ReadEventsAsync_CancelledDuringPreparation_MatchesLifecycleCreationCountAsync()
    {
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket,
            cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        cancellation.Cancel();
        bool continuedCreation = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => blackReading.WaitAsync(completionTimeout));
        _ = await whiteReading.WaitAsync(completionTimeout);
        _lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(false, default));
        bool requeued = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        Assert.AreEqual(1, _lifecycle.CreationCount);
    }


    [TestMethod]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout2")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout3")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout4")]
    [DataRow("AcceptsBlackMoveNextAsync")]
    [DataRow("AcceptsWhiteMoveNextAsync")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout5")]
    [DataRow("AcceptsBlackMoveNextAsync2")]
    [DataRow("AcceptsBlackMoveNextAsync3")]
    public async Task ReadEventsAsync_EntryTimeout_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout"] = await black.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout2"] = await black.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
        }

        {
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout3"] = await white.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout4"] = await white.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        _lifecycle.Completion.SetResult(42);
        observations["AcceptsBlackMoveNextAsync"] = await black.MoveNextAsync();
        observations["AcceptsWhiteMoveNextAsync"] = await white.MoveNextAsync();
        Join("Next");
        _lifecycle.Request!.Entry!.Complete(
            new PublicGameEntryResult(false, new GameConnectionPresence(true, false)));
        observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout5"] = await black.MoveNextAsync(
            ).AsTask().WaitAsync(
            completionTimeout);
        observations["AcceptsBlackMoveNextAsync2"] = await black.MoveNextAsync();
        observations["AcceptsBlackMoveNextAsync3"] = await black.MoveNextAsync();
        var next = (MatchCountdownStartedNotification)black.Current;
        _ = await white.MoveNextAsync();
        _ = Join("White");
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("HasTypeBlackCurrent")]
    [DataRow("HasTypeWhiteCurrent")]
    [DataRow("HasTypeBlackCurrent2")]
    public async Task ReadEventsAsync_EntryTimeout_IsInstanceOfTypeExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeBlackCurrent"] = black.Current;
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeWhiteCurrent"] = white.Current;
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        _lifecycle.Completion.SetResult(42);
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        Join("Next");
        _lifecycle.Request!.Entry!.Complete(
            new PublicGameEntryResult(false, new GameConnectionPresence(true, false)));
        _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        _ = await black.MoveNextAsync();
        observations["HasTypeBlackCurrent2"] = black.Current;
        _ = await black.MoveNextAsync();
        var next = (MatchCountdownStartedNotification)black.Current;
        _ = await white.MoveNextAsync();
        _ = Join("White");
        object? actualObservation = observations[observationName];
        Assert.IsInstanceOfType<SearchQueuedNotification>(actualObservation);
    }


    [TestMethod]
    [DataRow("HasTypeBlackCurrent")]
    [DataRow("HasTypeWhiteCurrent")]
    public async Task ReadEventsAsync_EntryTimeout_IsInstanceOfTypeExpectedValues3Async(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeBlackCurrent"] = black.Current;
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            observations["HasTypeWhiteCurrent"] = white.Current;
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        _lifecycle.Completion.SetResult(42);
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        Join("Next");
        _lifecycle.Request!.Entry!.Complete(
            new PublicGameEntryResult(false, new GameConnectionPresence(true, false)));
        _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        _ = await black.MoveNextAsync();
        _ = await black.MoveNextAsync();
        var next = (MatchCountdownStartedNotification)black.Current;
        _ = await white.MoveNextAsync();
        _ = Join("White");
        object? actualObservation = observations[observationName];
        Assert.IsInstanceOfType<MatchCountdownStartedNotification>(actualObservation);
    }


    [TestMethod]
    public async Task ReadEventsAsync_EntryTimeout_HasTypeBlackCurrent4Async()
    {
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        _lifecycle.Completion.SetResult(42);
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        Join("Next");
        _lifecycle.Request!.Entry!.Complete(
            new PublicGameEntryResult(false, new GameConnectionPresence(true, false)));
        _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        Assert.IsInstanceOfType<MatchCountdownCancelledNotification>(black.Current);
        _ = await black.MoveNextAsync();
        _ = await black.MoveNextAsync();
        var next = (MatchCountdownStartedNotification)black.Current;
        _ = await white.MoveNextAsync();
        _ = Join("White");
    }


    [TestMethod]
    public async Task ReadEventsAsync_EntryTimeout_MatchesNextOpponentNameAsync()
    {
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        _lifecycle.Completion.SetResult(42);
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        Join("Next");
        _lifecycle.Request!.Entry!.Complete(
            new PublicGameEntryResult(false, new GameConnectionPresence(true, false)));
        _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        _ = await black.MoveNextAsync();
        _ = await black.MoveNextAsync();
        var next = (MatchCountdownStartedNotification)black.Current;
        Assert.AreEqual("Next", next.OpponentName);
        _ = await white.MoveNextAsync();
        _ = Join("White");
    }


    [TestMethod]
    public async Task ReadEventsAsync_EntryTimeout_RejectsWhiteMoveNextAsyncAsync()
    {
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        _lifecycle.Completion.SetResult(42);
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        Join("Next");
        _lifecycle.Request!.Entry!.Complete(
            new PublicGameEntryResult(false, new GameConnectionPresence(true, false)));
        _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        _ = await black.MoveNextAsync();
        _ = await black.MoveNextAsync();
        var next = (MatchCountdownStartedNotification)black.Current;
        Assert.IsFalse(await white.MoveNextAsync());
        _ = Join("White");
    }


    [TestMethod]
    public async Task ReadEventsAsync_EntryTimeout_HasJoinWhiteAsync()
    {
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        {
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        _lifecycle.Completion.SetResult(42);
        _ = await black.MoveNextAsync();
        _ = await white.MoveNextAsync();
        Join("Next");
        _lifecycle.Request!.Entry!.Complete(
            new PublicGameEntryResult(false, new GameConnectionPresence(true, false)));
        _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        _ = await black.MoveNextAsync();
        _ = await black.MoveNextAsync();
        var next = (MatchCountdownStartedNotification)black.Current;
        _ = await white.MoveNextAsync();
        Assert.IsNotNull(Join("White"));
    }


    [TestMethod]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout")]
    [DataRow("AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout2")]
    public async Task ReadEventsAsync_CancelledBeforeClaim_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        MatchmakingTicket blackTicket = Join("Black");
        Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket,
            cancellation.Token);
        {
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout"] = await black.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
            observations["AcceptsMoveNextAsyncAsTaskWaitAsyncCompletionTimeout2"] = await black.MoveNextAsync(
                ).AsTask().WaitAsync(
                completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => black.MoveNextAsync().AsTask());
        _ = Join("Black");
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task ReadEventsAsync_CancelledBeforeClaim_HasTypeBlackCurrentAsync()
    {
        MatchmakingTicket blackTicket = Join("Black");
        Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket,
            cancellation.Token);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            Assert.IsInstanceOfType<SearchQueuedNotification>(black.Current);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => black.MoveNextAsync().AsTask());
        _ = Join("Black");
    }


    [TestMethod]
    public async Task ReadEventsAsync_CancelledBeforeClaim_HasTypeBlackCurrent3Async()
    {
        MatchmakingTicket blackTicket = Join("Black");
        Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket,
            cancellation.Token);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            Assert.IsInstanceOfType<MatchCountdownStartedNotification>(black.Current);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => black.MoveNextAsync().AsTask());
        _ = Join("Black");
    }


    [TestMethod]
    public async Task
        ReadEventsAsync_CancelledBeforeClaim_ThrowsAsyncBlackMoveNextAsyncAsTaskAsync()
    {
        MatchmakingTicket blackTicket = Join("Black");
        Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket,
            cancellation.Token);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => black.MoveNextAsync().AsTask());
        _ = Join("Black");
    }


    [TestMethod]
    public async Task ReadEventsAsync_CancelledBeforeClaim_MatchesLifecycleCreationCountAsync()
    {
        MatchmakingTicket blackTicket = Join("Black");
        Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket,
            cancellation.Token);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => black.MoveNextAsync().AsTask());
        Assert.AreEqual(0, _lifecycle.CreationCount);
        _ = Join("Black");
    }


    [TestMethod]
    public async Task ReadEventsAsync_CancelledBeforeClaim_HasJoinBlackAsync()
    {
        MatchmakingTicket blackTicket = Join("Black");
        Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket,
            cancellation.Token);
        {
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
            _ = await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        }

        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => black.MoveNextAsync().AsTask());
        Assert.IsNotNull(Join("Black"));
    }


    [TestMethod]
    public async Task ReadEventsAsync_ReaderDisposed_AcceptsReaderMoveNextAsyncAsync()
    {
        MatchmakingTicket ticket = Join("Black");
        await using IAsyncEnumerator<MatchmakingNotification> reader = CreateReader(ticket);
        Assert.IsTrue(await reader.MoveNextAsync());
        await reader.DisposeAsync();
        _ = Join("Black");
    }


    [TestMethod]
    public async Task ReadEventsAsync_ReaderDisposed_HasJoinBlackAsync()
    {
        MatchmakingTicket ticket = Join("Black");
        await using IAsyncEnumerator<MatchmakingNotification> reader = CreateReader(ticket);
        _ = await reader.MoveNextAsync();
        await reader.DisposeAsync();
        Assert.IsNotNull(Join("Black"));
    }


    [TestMethod]
    public async Task ReadEventsAsync_ReaderDisposed_MatchesLifecycleCreationCountAsync()
    {
        MatchmakingTicket ticket = Join("Black");
        await using IAsyncEnumerator<MatchmakingNotification> reader = CreateReader(ticket);
        _ = await reader.MoveNextAsync();
        await reader.DisposeAsync();
        _ = Join("Black");
        Assert.AreEqual(0, _lifecycle.CreationCount);
    }


    private MatchmakingTicket Join(string name)
    {
        MatchmakingTicket? ticket = _service.Join(
            new MatchmakingPlayer { PlayerKey = name, DisplayName = name, GuestName = name });
        return ticket ?? throw new InvalidOperationException("The test player was not queued.");
    }


    private void ConfirmBothPlayers()
    {
        _lifecycle.Request!.Entry!.Complete(
            new PublicGameEntryResult(true, new GameConnectionPresence(true, true)));
    }


    private IAsyncEnumerator<MatchmakingNotification> CreateReader(
        MatchmakingTicket ticket,
        CancellationToken cancellationToken = default)
    {
        return _service.ReadEventsAsync(ticket, cancellationToken).GetAsyncEnumerator();
    }
}