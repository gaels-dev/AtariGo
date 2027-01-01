using AtariGo.Server.Tests.Features.Matchmaking.Support;
using AtariGo.Server.Tests.Support;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Tests.Features.Matchmaking.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class PublicMatchmakingServiceTests
{
    [TestMethod]
    public async Task ReadEventsAsync_CancelledBeforeReadingCountdown_DeliversCancellationAsync()
    {
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(_time);
        PublicMatchmakingService service = new PublicMatchmakingService(queue, _lifecycle, _time);
        MatchmakingTicket remaining = Join(service, "Remaining");
        MatchmakingTicket leaving = Join(service, "Leaving");
        queue.Disconnect(leaving);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<MatchmakingNotification> reader =
            service.ReadEventsAsync(remaining, timeout.Token).GetAsyncEnumerator();

        await ReadCountdownAsync(reader);
        await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout);

        Assert.IsInstanceOfType<MatchCountdownCancelledNotification>(reader.Current);
    }

    [TestMethod]
    public async Task ReadEventsAsync_GameStarted_CompletesCountdownSignalAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        _lifecycle.Completion.SetResult(PreparedGameId);
        PublicGamePreparedNotification preparation =
            await ReadNextAsync<PublicGamePreparedNotification>(readers.Black);
        await ReadNextAsync<PublicGamePreparedNotification>(readers.White);

        ConfirmBothPlayers();
        await ReadNextAsync<PublicGameStartedNotification>(readers.Black);

        Assert.IsTrue(preparation.Match.CountdownCompletion.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task ReadEventsAsync_EntryRejected_CompletesCountdownSignalAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        _lifecycle.Completion.SetResult(PreparedGameId);
        PublicGamePreparedNotification preparation =
            await ReadNextAsync<PublicGamePreparedNotification>(readers.Black);
        await ReadNextAsync<PublicGamePreparedNotification>(readers.White);

        preparation.Match.Entry.Complete(new PublicGameEntryResult(false,
            new GameConnectionPresence(true, false)));
        await ReadNextAsync<MatchCountdownCancelledNotification>(readers.Black);

        Assert.IsTrue(preparation.Match.CountdownCompletion.IsCompletedSuccessfully);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    public async Task
    ReadEventsAsync_SuspendedParticipant_ThrowsAccountSuspendedExceptionAsync(int suspendedId)
    {
        MatchmakingTicket black = _service.Join(
            new MatchmakingPlayer { PlayerKey = "black", DisplayName = "Black", UserId = 1 })!;
        MatchmakingTicket white = _service.Join(
            new MatchmakingPlayer { PlayerKey = "white", DisplayName = "White", UserId = 2 })!;
        await using var readers = new MatchReaders(CreateReader(black), CreateReader(white));
        await ReadCountdownAsync(readers.Black);
        await ReadCountdownAsync(readers.White);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        Task<bool> suspendedReading = blackReading;
        Task<bool> eligibleReading = whiteReading;
        IAsyncEnumerator<MatchmakingNotification> eligibleReader = readers.White;
        if (suspendedId == 2)
        {
            suspendedReading = whiteReading;
            eligibleReading = blackReading;
            eligibleReader = readers.Black;
        }

        _lifecycle.Completion.SetException(new AccountSuspendedException(new[] { suspendedId }));
        await eligibleReading.WaitAsync(completionTimeout);

        await Assert.ThrowsExactlyAsync<AccountSuspendedException>(
            () => suspendedReading.WaitAsync(completionTimeout));
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    public async Task ReadEventsAsync_SuspendedParticipant_ConfirmsOutcomeAsync(int suspendedId)
    {
        MatchmakingTicket black = _service.Join(
            new MatchmakingPlayer { PlayerKey = "black", DisplayName = "Black", UserId = 1 })!;
        MatchmakingTicket white = _service.Join(
            new MatchmakingPlayer { PlayerKey = "white", DisplayName = "White", UserId = 2 })!;
        await using var readers = new MatchReaders(CreateReader(black), CreateReader(white));
        await ReadCountdownAsync(readers.Black);
        await ReadCountdownAsync(readers.White);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        Task<bool> suspendedReading = blackReading;
        Task<bool> eligibleReading = whiteReading;
        IAsyncEnumerator<MatchmakingNotification> eligibleReader = readers.White;
        if (suspendedId == 2)
        {
            suspendedReading = whiteReading;
            eligibleReading = blackReading;
            eligibleReader = readers.Black;
        }

        _lifecycle.Completion.SetException(new AccountSuspendedException(new[] { suspendedId }));
        await eligibleReading.WaitAsync(completionTimeout);
        await TestExceptionCapture.CaptureAsync<AccountSuspendedException>(
            () => suspendedReading.WaitAsync(completionTimeout));

        Assert.IsTrue(
            eligibleReader
                .Current is MatchCountdownCancelledNotification { ParticipantSuspended: true });
    }

    private const long PreparedGameId = 42;
    private const int MinimumEarlyWakeTimers = 2;
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    private readonly ManualTimeProvider _time = new ManualTimeProvider();
    private readonly ControlledPublicGameLifecycleService _lifecycle =
        new ControlledPublicGameLifecycleService();
    private readonly PublicMatchmakingService _service;

    public PublicMatchmakingServiceTests()
    {
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(_time);
        _service = new PublicMatchmakingService(queue, _lifecycle, _time);
    }

    [TestMethod]
    public async Task ReadEventsAsync_TimerWakesBeforeDeadline_WaitsAgainAsync()
    {
        AdvancingMatchmakingTimeProvider time = new AdvancingMatchmakingTimeProvider(true);
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(time);
        PublicMatchmakingService service = new PublicMatchmakingService(queue, _lifecycle, time);
        MatchmakingTicket blackTicket = Join(service, "Black");
        Join(service, "White");
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<MatchmakingNotification> reader =
            service.ReadEventsAsync(blackTicket, timeout.Token).GetAsyncEnumerator();
        await ReadCountdownAsync(reader);
        _lifecycle.Completion.SetResult(PreparedGameId);
        await ReadNextAsync<PublicGamePreparedNotification>(reader);

        Assert.IsGreaterThanOrEqualTo(MinimumEarlyWakeTimers, time.TimerCount,
            "An early timer wake must schedule another wait before preparing the game.");
    }

    [TestMethod]
    public async Task ReadEventsAsync_CreationPending_ConfirmsBlackWaitedAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        bool blackWaited = !blackReading.IsCompleted;
        bool whiteWaited = !whiteReading.IsCompleted;
        _lifecycle.Completion.SetResult(PreparedGameId);
        await Task.WhenAll(blackReading, whiteReading).WaitAsync(completionTimeout);

        Assert.IsTrue(blackWaited);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CreationPending_ConfirmsWhiteWaitedAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        bool blackWaited = !blackReading.IsCompleted;
        bool whiteWaited = !whiteReading.IsCompleted;
        _lifecycle.Completion.SetResult(PreparedGameId);
        await Task.WhenAll(blackReading, whiteReading).WaitAsync(completionTimeout);

        Assert.IsTrue(whiteWaited);
    }

    [TestMethod]
    public async Task ReadEventsAsync_TwoReadersAfterCountdown_CreatesGameOnceAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        await PrepareGameAsync(readers);
        ConfirmBothPlayers();
        PublicGameStartedNotification blackStarted =
            await ReadNextAsync<PublicGameStartedNotification>(readers.Black);
        PublicGameStartedNotification whiteStarted =
            await ReadNextAsync<PublicGameStartedNotification>(readers.White);

        Assert.AreEqual(1, _lifecycle.CreationCount);
    }

    [TestMethod]
    public async Task
    ReadEventsAsync_TwoReadersAfterCountdown_PreservesExpectedBlackStartedGameIdAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        await PrepareGameAsync(readers);
        ConfirmBothPlayers();
        PublicGameStartedNotification blackStarted =
            await ReadNextAsync<PublicGameStartedNotification>(readers.Black);
        PublicGameStartedNotification whiteStarted =
            await ReadNextAsync<PublicGameStartedNotification>(readers.White);

        Assert.AreEqual(PreparedGameId, blackStarted.GameId);
    }

    [TestMethod]
    public async Task
    ReadEventsAsync_TwoReadersAfterCountdown_PreservesExpectedWhiteStartedGameIdAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        await PrepareGameAsync(readers);
        ConfirmBothPlayers();
        PublicGameStartedNotification blackStarted =
            await ReadNextAsync<PublicGameStartedNotification>(readers.Black);
        PublicGameStartedNotification whiteStarted =
            await ReadNextAsync<PublicGameStartedNotification>(readers.White);

        Assert.AreEqual(blackStarted.GameId, whiteStarted.GameId);
    }

    [TestMethod]
    public async Task ReadEventsAsync_PreparingPublicGame_UsesPublicConfigurationAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        LobbyConfiguration expected = new LobbyConfiguration(PublicGameRules.CaptureGoal,
            PublicGameRules.GameTimeSeconds, PublicGameRules.TurnTimeSeconds);
        await PrepareGameAsync(readers);

        Assert.AreEqual(expected, _lifecycle.Request!.Configuration);
    }

    [TestMethod]
    [DataRow(true, "Black")]
    [DataRow(false, "White")]
    public async Task ReadEventsAsync_GameStarted_AssignsColorByQueuePositionAsync(
        bool firstPlayer, string expectedColor)
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        await PrepareGameAsync(readers);
        IAsyncEnumerator<MatchmakingNotification> reader = readers.White;
        if (firstPlayer)
        {
            reader = readers.Black;
        }

        ConfirmBothPlayers();
        PublicGameStartedNotification started =
            await ReadNextAsync<PublicGameStartedNotification>(reader);

        Assert.AreEqual(expectedColor, started.StoneColor);
    }

    [TestMethod]
    public async Task ReadEventsAsync_GameStarted_RejectsBlackHasMoreAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        await PrepareGameAsync(readers);
        ConfirmBothPlayers();
        await ReadNextAsync<PublicGameStartedNotification>(readers.Black);
        await ReadNextAsync<PublicGameStartedNotification>(readers.White);
        bool blackHasMore = await readers.Black.MoveNextAsync().AsTask().WaitAsync(
            completionTimeout);
        bool whiteHasMore = await readers.White.MoveNextAsync().AsTask().WaitAsync(
            completionTimeout);

        Assert.IsFalse(blackHasMore);
    }

    [TestMethod]
    public async Task ReadEventsAsync_GameStarted_RejectsWhiteHasMoreAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        await PrepareGameAsync(readers);
        ConfirmBothPlayers();
        await ReadNextAsync<PublicGameStartedNotification>(readers.Black);
        await ReadNextAsync<PublicGameStartedNotification>(readers.White);
        bool blackHasMore = await readers.Black.MoveNextAsync().AsTask().WaitAsync(
            completionTimeout);
        bool whiteHasMore = await readers.White.MoveNextAsync().AsTask().WaitAsync(
            completionTimeout);

        Assert.IsFalse(whiteHasMore);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledDuringCountdown_ProvidesFailureAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using MatchReaders readers = await PrepareCountdownAsync(cancellation.Token);
        Task<bool> leaving = readers.Black.MoveNextAsync().AsTask();
        cancellation.Cancel();
        OperationCanceledException? failure = await ObserveCancellationAsync(leaving);
        await ReadNextAsync<MatchCountdownCancelledNotification>(readers.White);
        await ReadNextAsync<SearchQueuedNotification>(readers.White);

        Assert.IsNotNull(failure);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledDuringCountdown_DoesNotCreateGameAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using MatchReaders readers = await PrepareCountdownAsync(cancellation.Token);
        Task<bool> leaving = readers.Black.MoveNextAsync().AsTask();
        cancellation.Cancel();
        OperationCanceledException? failure = await ObserveCancellationAsync(leaving);
        await ReadNextAsync<MatchCountdownCancelledNotification>(readers.White);
        await ReadNextAsync<SearchQueuedNotification>(readers.White);

        Assert.AreEqual(0, _lifecycle.CreationCount);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledCountdown_RequeuedPlayerStartsNextMatchAsync()
    {
        MatchmakingTicket remainingTicket = Join(_service, "Remaining");
        MatchmakingTicket leavingTicket = Join(_service, "Leaving");
        MatchmakingTicket waitingTicket = Join(_service, "Waiting");
        await using IAsyncEnumerator<MatchmakingNotification> remaining = CreateReader(
            remainingTicket);
        await using IAsyncEnumerator<MatchmakingNotification> leaving = CreateReader(leavingTicket);
        await using IAsyncEnumerator<MatchmakingNotification> waiting = CreateReader(waitingTicket);
        await ReadCountdownAsync(remaining);
        await ReadCountdownAsync(leaving);
        await ReadNextAsync<SearchQueuedNotification>(waiting);
        await leaving.DisposeAsync();
        await ReadNextAsync<MatchCountdownCancelledNotification>(remaining);
        await ReadNextAsync<SearchQueuedNotification>(remaining);
        await ReadNextAsync<MatchCountdownStartedNotification>(remaining);
        await ReadNextAsync<MatchCountdownStartedNotification>(waiting);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        _lifecycle.Completion.SetResult(PreparedGameId);
        await ReadNextAsync<PublicGamePreparedNotification>(remaining);
        await ReadNextAsync<PublicGamePreparedNotification>(waiting);
        ConfirmBothPlayers();
        PublicGameStartedNotification started =
            await ReadNextAsync<PublicGameStartedNotification>(remaining);

        Assert.AreEqual("Black", started.StoneColor);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CreationFails_PreservesBlackFailureInstanceAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        InvalidOperationException expected = new InvalidOperationException("Creation failed.");
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(expected);
        InvalidOperationException? blackFailure =
            await TestExceptionCapture.CaptureAsync<InvalidOperationException>(
                () => blackReading.WaitAsync(completionTimeout));
        InvalidOperationException? whiteFailure =
            await TestExceptionCapture.CaptureAsync<InvalidOperationException>(
                () => whiteReading.WaitAsync(completionTimeout));

        Assert.AreSame(expected, blackFailure);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CreationFails_PreservesWhiteFailureInstanceAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        InvalidOperationException expected = new InvalidOperationException("Creation failed.");
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(expected);
        InvalidOperationException? blackFailure =
            await TestExceptionCapture.CaptureAsync<InvalidOperationException>(
                () => blackReading.WaitAsync(completionTimeout));
        InvalidOperationException? whiteFailure =
            await TestExceptionCapture.CaptureAsync<InvalidOperationException>(
                () => whiteReading.WaitAsync(completionTimeout));

        Assert.AreSame(expected, whiteFailure);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CreationFails_CreatesGameOnceAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        InvalidOperationException expected = new InvalidOperationException("Creation failed.");
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(expected);
        InvalidOperationException? blackFailure =
            await TestExceptionCapture.CaptureAsync<InvalidOperationException>(
                () => blackReading.WaitAsync(completionTimeout));
        InvalidOperationException? whiteFailure =
            await TestExceptionCapture.CaptureAsync<InvalidOperationException>(
                () => whiteReading.WaitAsync(completionTimeout));

        Assert.AreEqual(1, _lifecycle.CreationCount);
    }

    [TestMethod]
    [DataRow("Black")]
    [DataRow("White")]
    public async Task ReadEventsAsync_CreationFails_ReleasesPlayerForNewSearchAsync(
        string playerName)
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(new InvalidOperationException("Creation failed."));
        await ObserveCreationFailureAsync(blackReading);
        await ObserveCreationFailureAsync(whiteReading);
        MatchmakingTicket? replacement = _service.Join(CreatePlayer(playerName));

        Assert.IsNotNull(replacement);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledDuringPreparation_ConfirmsCreationContinuedAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using MatchReaders readers = await PrepareCountdownAsync(cancellation.Token);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        cancellation.Cancel();
        bool creationContinued = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(PreparedGameId);
        OperationCanceledException? failure = await ObserveCancellationAsync(blackReading);
        await whiteReading.WaitAsync(completionTimeout);
        bool entryCancelled = _lifecycle.Request!.Entry!.IsCancelled;
        _lifecycle.Request.Entry.Complete(new PublicGameEntryResult(false, default));
        await ReadNextAsync<MatchCountdownCancelledNotification>(readers.White);
        await ReadNextAsync<SearchQueuedNotification>(readers.White);

        Assert.IsTrue(creationContinued);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledDuringPreparation_ProvidesFailureAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using MatchReaders readers = await PrepareCountdownAsync(cancellation.Token);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        cancellation.Cancel();
        bool creationContinued = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(PreparedGameId);
        OperationCanceledException? failure = await ObserveCancellationAsync(blackReading);
        await whiteReading.WaitAsync(completionTimeout);
        bool entryCancelled = _lifecycle.Request!.Entry!.IsCancelled;
        _lifecycle.Request.Entry.Complete(new PublicGameEntryResult(false, default));
        await ReadNextAsync<MatchCountdownCancelledNotification>(readers.White);
        await ReadNextAsync<SearchQueuedNotification>(readers.White);

        Assert.IsNotNull(failure);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledDuringPreparation_ConfirmsEntryCancelledAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using MatchReaders readers = await PrepareCountdownAsync(cancellation.Token);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        cancellation.Cancel();
        bool creationContinued = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(PreparedGameId);
        OperationCanceledException? failure = await ObserveCancellationAsync(blackReading);
        await whiteReading.WaitAsync(completionTimeout);
        bool entryCancelled = _lifecycle.Request!.Entry!.IsCancelled;
        _lifecycle.Request.Entry.Complete(new PublicGameEntryResult(false, default));
        await ReadNextAsync<MatchCountdownCancelledNotification>(readers.White);
        await ReadNextAsync<SearchQueuedNotification>(readers.White);

        Assert.IsTrue(entryCancelled);
    }

    [TestMethod]
    public async Task
    ReadEventsAsync_CancelledDuringPreparation_KeepsCreationIndependentOfReaderCancellationAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using MatchReaders readers = await PrepareCountdownAsync(cancellation.Token);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        cancellation.Cancel();
        bool creationContinued = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(PreparedGameId);
        OperationCanceledException? failure = await ObserveCancellationAsync(blackReading);
        await whiteReading.WaitAsync(completionTimeout);
        bool entryCancelled = _lifecycle.Request!.Entry!.IsCancelled;
        _lifecycle.Request.Entry.Complete(new PublicGameEntryResult(false, default));
        await ReadNextAsync<MatchCountdownCancelledNotification>(readers.White);
        await ReadNextAsync<SearchQueuedNotification>(readers.White);

        Assert.IsFalse(_lifecycle.CreationCancellation.CanBeCanceled);
    }

    [TestMethod]
    public async Task
    ReadEventsAsync_CancelledDuringPreparation_CreatesGameOnceAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using MatchReaders readers = await PrepareCountdownAsync(cancellation.Token);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        cancellation.Cancel();
        bool creationContinued = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(PreparedGameId);
        OperationCanceledException? failure = await ObserveCancellationAsync(blackReading);
        await whiteReading.WaitAsync(completionTimeout);
        bool entryCancelled = _lifecycle.Request!.Entry!.IsCancelled;
        _lifecycle.Request.Entry.Complete(new PublicGameEntryResult(false, default));
        await ReadNextAsync<MatchCountdownCancelledNotification>(readers.White);
        await ReadNextAsync<SearchQueuedNotification>(readers.White);

        Assert.AreEqual(1, _lifecycle.CreationCount);
    }

    [TestMethod]
    public async Task ReadEventsAsync_EntryTimeout_PairsRemainingPlayerWithNextOpponentAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        await PrepareGameAsync(readers);
        Join(_service, "Next");
        _lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(false,
            new GameConnectionPresence(true, false)));
        await ReadNextAsync<MatchCountdownCancelledNotification>(readers.Black);
        await ReadNextAsync<SearchQueuedNotification>(readers.Black);
        MatchCountdownStartedNotification next =
            await ReadNextAsync<MatchCountdownStartedNotification>(readers.Black);
        bool whiteHasMore = await readers.White.MoveNextAsync().AsTask().WaitAsync(
            completionTimeout);
        MatchmakingTicket? whiteReplacement = _service.Join(CreatePlayer("White"));

        Assert.AreEqual("Next", next.OpponentName);
    }

    [TestMethod]
    public async Task ReadEventsAsync_EntryTimeout_RejectsWhiteHasMoreAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        await PrepareGameAsync(readers);
        Join(_service, "Next");
        _lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(false,
            new GameConnectionPresence(true, false)));
        await ReadNextAsync<MatchCountdownCancelledNotification>(readers.Black);
        await ReadNextAsync<SearchQueuedNotification>(readers.Black);
        MatchCountdownStartedNotification next =
            await ReadNextAsync<MatchCountdownStartedNotification>(readers.Black);
        bool whiteHasMore = await readers.White.MoveNextAsync().AsTask().WaitAsync(
            completionTimeout);
        MatchmakingTicket? whiteReplacement = _service.Join(CreatePlayer("White"));

        Assert.IsFalse(whiteHasMore);
    }

    [TestMethod]
    public async Task ReadEventsAsync_EntryTimeout_ProvidesWhiteReplacementAsync()
    {
        await using MatchReaders readers = await PrepareCountdownAsync();
        await PrepareGameAsync(readers);
        Join(_service, "Next");
        _lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(false,
            new GameConnectionPresence(true, false)));
        await ReadNextAsync<MatchCountdownCancelledNotification>(readers.Black);
        await ReadNextAsync<SearchQueuedNotification>(readers.Black);
        MatchCountdownStartedNotification next =
            await ReadNextAsync<MatchCountdownStartedNotification>(readers.Black);
        bool whiteHasMore = await readers.White.MoveNextAsync().AsTask().WaitAsync(
            completionTimeout);
        MatchmakingTicket? whiteReplacement = _service.Join(CreatePlayer("White"));

        Assert.IsNotNull(whiteReplacement);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledBeforeClaim_ProvidesFailureAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using MatchReaders readers = await PrepareCountdownAsync(cancellation.Token);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        cancellation.Cancel();
        OperationCanceledException? failure = await ObserveCancellationAsync(
            readers.Black.MoveNextAsync().AsTask());

        Assert.IsNotNull(failure);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledBeforeClaim_DoesNotCreateGameAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using MatchReaders readers = await PrepareCountdownAsync(cancellation.Token);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        cancellation.Cancel();
        OperationCanceledException? failure = await ObserveCancellationAsync(
            readers.Black.MoveNextAsync().AsTask());

        Assert.AreEqual(0, _lifecycle.CreationCount);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledBeforeClaim_ProvidesReplacementAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using MatchReaders readers = await PrepareCountdownAsync(cancellation.Token);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        cancellation.Cancel();
        OperationCanceledException? failure = await ObserveCancellationAsync(
            readers.Black.MoveNextAsync().AsTask());
        MatchmakingTicket? replacement = _service.Join(CreatePlayer("Black"));

        Assert.IsNotNull(replacement);
    }

    [TestMethod]
    public async Task ReadEventsAsync_ReaderDisposed_ReleasesQueuedPlayerAsync()
    {
        MatchmakingTicket ticket = Join(_service, "Black");
        await using IAsyncEnumerator<MatchmakingNotification> reader = CreateReader(ticket);
        await ReadNextAsync<SearchQueuedNotification>(reader);
        await reader.DisposeAsync();
        MatchmakingTicket? replacement = _service.Join(CreatePlayer("Black"));

        Assert.IsNotNull(replacement);
    }

    private async Task<MatchReaders> PrepareCountdownAsync(
        CancellationToken blackCancellation = default)
    {
        MatchmakingTicket blackTicket = Join(_service, "Black");
        MatchmakingTicket whiteTicket = Join(_service, "White");
        MatchReaders readers = new MatchReaders(CreateReader(blackTicket, blackCancellation),
            CreateReader(whiteTicket));
        bool prepared = false;
        try
        {
            await ReadCountdownAsync(readers.Black);
            await ReadCountdownAsync(readers.White);
            prepared = true;
            return readers;
        }
        finally
        {
            if (!prepared)
            {
                await readers.DisposeAsync();
            }
        }
    }

    private async Task PrepareGameAsync(MatchReaders readers)
    {
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        _lifecycle.Completion.SetResult(PreparedGameId);
        await ReadNextAsync<PublicGamePreparedNotification>(readers.Black);
        await ReadNextAsync<PublicGamePreparedNotification>(readers.White);
    }

    private static MatchmakingPlayer CreatePlayer(string name)
    {
        return new MatchmakingPlayer
        {
            PlayerKey = name,
            DisplayName = name,
            GuestName = name
        };
    }

    private static MatchmakingTicket Join(PublicMatchmakingService service, string name)
    {
        MatchmakingTicket? ticket = service.Join(CreatePlayer(name));
        if (ticket is null)
        {
            throw new InvalidOperationException("The test player was not queued.");
        }
        return ticket;
    }

    private void ConfirmBothPlayers()
    {
        _lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(true,
            new GameConnectionPresence(true, true)));
    }

    private IAsyncEnumerator<MatchmakingNotification> CreateReader(MatchmakingTicket ticket,
        CancellationToken cancellationToken = default)
    {
        return _service.ReadEventsAsync(ticket, cancellationToken).GetAsyncEnumerator();
    }

    private static async Task ReadCountdownAsync(IAsyncEnumerator<MatchmakingNotification> reader)
    {
        await ReadNextAsync<SearchQueuedNotification>(reader);
        await ReadNextAsync<MatchCountdownStartedNotification>(reader);
    }

    private static async Task<TNotification> ReadNextAsync<TNotification>(
        IAsyncEnumerator<MatchmakingNotification> reader)
        where TNotification : MatchmakingNotification
    {
        bool hasEvent = await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        if (hasEvent && reader.Current is TNotification notification)
        {
            return notification;
        }
        string received = "end of stream";
        if (hasEvent)
        {
            received = reader.Current.GetType().Name;
        }
        throw new InvalidOperationException(
            $"Expected {typeof(TNotification).Name}; received {received}.");
    }

    private static async Task<OperationCanceledException?> ObserveCancellationAsync(
        Task<bool> reading)
    {
        OperationCanceledException? cancellation = null;
        try
        {
            await reading.WaitAsync(completionTimeout);
        }
        catch (OperationCanceledException exception)
        {
            cancellation = exception;
        }
        return cancellation;
    }

    private static async Task ObserveCreationFailureAsync(Task<bool> reading)
    {
        try
        {
            await reading.WaitAsync(completionTimeout);
        }
        catch (InvalidOperationException)
        {
            return;
        }
        throw new InvalidOperationException("The test creation was expected to fail.");
    }

    private sealed class MatchReaders : IAsyncDisposable
    {
        public MatchReaders(IAsyncEnumerator<MatchmakingNotification> black,
            IAsyncEnumerator<MatchmakingNotification> white)
        {
            Black = black;
            White = white;
        }

        public IAsyncEnumerator<MatchmakingNotification> Black { get; }

        public IAsyncEnumerator<MatchmakingNotification> White { get; }

        public async ValueTask DisposeAsync()
        {
            await using IAsyncEnumerator<MatchmakingNotification> white = White;
            await Black.DisposeAsync();
        }
    }
}
