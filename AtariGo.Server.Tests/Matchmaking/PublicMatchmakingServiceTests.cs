using AtariGo.Server.Application.Games;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Tests.RoomInvitations;

namespace AtariGo.Server.Tests.Matchmaking;

[TestClass]
[TestCategory("Unit")]
public sealed class PublicMatchmakingServiceTests
{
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
    public async Task ReadEventsAsync_TimerWakesBeforeDeadline_WaitsAgainAndStartsGameAsync()
    {
        // Arrange
        AdvancingMatchmakingTimeProvider time = new AdvancingMatchmakingTimeProvider(true);
        InMemoryPublicMatchmakingQueue queue = new InMemoryPublicMatchmakingQueue(time);
        PublicMatchmakingService service = new PublicMatchmakingService(queue, _lifecycle, time);
        MatchmakingTicket? blackTicket = service.Join(new MatchmakingPlayer
        {
            PlayerKey = "Black",
            DisplayName = "Black"
        });
        service.Join(new MatchmakingPlayer { PlayerKey = "White", DisplayName = "White" });
        Assert.IsNotNull(blackTicket);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<MatchmakingNotification> reader = service
            .ReadEventsAsync(blackTicket, timeout.Token).GetAsyncEnumerator();
        await ReadCountdownAsync(reader);
        _lifecycle.Completion.SetResult(42);
        // Act
        Assert.IsTrue(await reader.MoveNextAsync());
        Assert.IsInstanceOfType<PublicGamePreparedNotification>(reader.Current);
        ConfirmBothPlayers();
        bool receivedGame = await reader.MoveNextAsync();
        // Assert
        Assert.IsTrue(receivedGame);
        Assert.AreEqual(42, ((PublicGameStartedNotification)reader.Current).GameId);
        Assert.IsTrue(time.TimerCount >= 2);
        Assert.AreEqual(1, _lifecycle.CreationCount);
    }

    [TestMethod]
    public async Task ReadEventsAsync_TwoReadersAfterCountdown_CreatesOneGameForBothAsync()
    {
        // Arrange
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        await ReadCountdownAsync(black);
        await ReadCountdownAsync(white);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        // Act
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        bool waitedForCreation = !blackReading.IsCompleted && !whiteReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        bool[] received = await Task.WhenAll(blackReading, whiteReading)
            .WaitAsync(completionTimeout);
        Assert.IsInstanceOfType<PublicGamePreparedNotification>(black.Current);
        Assert.IsInstanceOfType<PublicGamePreparedNotification>(white.Current);
        ConfirmBothPlayers();
        Assert.IsTrue(await black.MoveNextAsync());
        Assert.IsTrue(await white.MoveNextAsync());
        // Assert
        Assert.IsTrue(waitedForCreation);
        Assert.IsTrue(received.All(hasEvent => hasEvent));
        Assert.AreEqual(1, _lifecycle.CreationCount);
        Assert.AreEqual(42, ((PublicGameStartedNotification)black.Current).GameId);
        Assert.AreEqual(42, ((PublicGameStartedNotification)white.Current).GameId);
        Assert.AreEqual("Black", ((PublicGameStartedNotification)black.Current).StoneColor);
        Assert.AreEqual("White", ((PublicGameStartedNotification)white.Current).StoneColor);
        Assert.AreEqual(1, _lifecycle.Request!.Configuration.CaptureGoal);
        Assert.AreEqual(PublicGameRules.GameTimeSeconds,
            _lifecycle.Request.Configuration.GameTimeSeconds);
        Assert.AreEqual(PublicGameRules.TurnTimeSeconds,
            _lifecycle.Request.Configuration.TurnTimeSeconds);
        Assert.IsFalse(await black.MoveNextAsync());
        Assert.IsFalse(await white.MoveNextAsync());
    }

    [TestMethod]
    public async Task
        ReadEventsAsync_CancelledDuringCountdown_RequeuesOpponentWithoutCreatingGameAsync()
    {
        // Arrange
        MatchmakingTicket leavingTicket = Join("Leaving");
        MatchmakingTicket remainingTicket = Join("Remaining");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> leaving = CreateReader(
            leavingTicket, cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> remaining =
            CreateReader(remainingTicket);
        await ReadCountdownAsync(leaving);
        await ReadCountdownAsync(remaining);
        // Act
        Task<bool> waiting = leaving.MoveNextAsync().AsTask();
        bool waitedForCountdown = !waiting.IsCompleted;
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => waiting.WaitAsync(
            completionTimeout));
        bool cancelled = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        MatchmakingNotification cancellationEvent = remaining.Current;
        bool requeued = await remaining.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        // Assert
        Assert.IsTrue(waitedForCountdown);
        Assert.IsTrue(cancelled && requeued);
        Assert.IsInstanceOfType<MatchCountdownCancelledNotification>(cancellationEvent);
        Assert.IsInstanceOfType<SearchQueuedNotification>(remaining.Current);
        Assert.AreEqual(0, _lifecycle.CreationCount);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledCountdown_RequeuedPlayerStartsNextMatchAsync()
    {
        // Arrange
        MatchmakingTicket remainingTicket = Join("Remaining");
        MatchmakingTicket leavingTicket = Join("Leaving");
        MatchmakingTicket waitingTicket = Join("Waiting");
        await using IAsyncEnumerator<MatchmakingNotification> remaining =
            CreateReader(remainingTicket);
        await using IAsyncEnumerator<MatchmakingNotification> leaving =
            CreateReader(leavingTicket);
        await using IAsyncEnumerator<MatchmakingNotification> waiting =
            CreateReader(waitingTicket);
        await ReadUntilAsync<MatchCountdownStartedNotification>(remaining);
        await ReadUntilAsync<MatchCountdownStartedNotification>(leaving);

        // Act
        await leaving.DisposeAsync();
        await ReadUntilAsync<MatchCountdownStartedNotification>(remaining);
        await ReadUntilAsync<MatchCountdownStartedNotification>(waiting);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        _lifecycle.Completion.SetResult(42);
        await ReadUntilAsync<PublicGamePreparedNotification>(remaining);
        await ReadUntilAsync<PublicGamePreparedNotification>(waiting);
        ConfirmBothPlayers();
        PublicGameStartedNotification started =
            await ReadUntilAsync<PublicGameStartedNotification>(remaining);

        // Assert
        Assert.AreEqual("Black", started.StoneColor);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CreationFails_ClosesBothSearchesAndReleasesPlayersAsync()
    {
        // Arrange
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        await ReadCountdownAsync(black);
        await ReadCountdownAsync(white);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        // Act
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(new InvalidOperationException("Creation failed."));
        InvalidOperationException failure = await Assert.ThrowsAsync<InvalidOperationException>(
            () => blackReading.WaitAsync(completionTimeout));
        InvalidOperationException opponentFailure =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => whiteReading.WaitAsync(completionTimeout));
        // Assert
        Assert.AreEqual("Creation failed.", failure.Message);
        Assert.AreSame(failure, opponentFailure);
        Assert.AreEqual(1, _lifecycle.CreationCount);
        Assert.IsNotNull(Join("Black"));
        Assert.IsNotNull(Join("White"));
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledDuringPreparation_RequeuesOpponentAsync()
    {
        // Arrange
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket, cancellation.Token);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        await ReadCountdownAsync(black);
        await ReadCountdownAsync(white);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        // Act
        Task<bool> blackReading = black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = white.MoveNextAsync().AsTask();
        cancellation.Cancel();
        bool continuedCreation = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(42);
        await Assert.ThrowsAsync<OperationCanceledException>(() => blackReading.WaitAsync(
            completionTimeout));
        Assert.IsTrue(await whiteReading.WaitAsync(completionTimeout));
        Assert.IsInstanceOfType<PublicGamePreparedNotification>(white.Current);
        Assert.IsTrue(_lifecycle.Request!.Entry!.IsCancelled);
        _lifecycle.Request.Entry.Complete(new PublicGameEntryResult(false, default));
        bool requeued = await white.MoveNextAsync().AsTask().WaitAsync(completionTimeout);
        // Assert
        Assert.IsTrue(continuedCreation);
        Assert.IsTrue(requeued);
        Assert.IsInstanceOfType<MatchCountdownCancelledNotification>(white.Current);
        Assert.IsFalse(_lifecycle.CreationCancellation.CanBeCanceled);
        Assert.AreEqual(1, _lifecycle.CreationCount);
    }

    [TestMethod]
    public async Task ReadEventsAsync_EntryTimeout_RequeuesOnlyConfirmedPlayerAsync()
    {
        // Arrange
        MatchmakingTicket blackTicket = Join("Black");
        MatchmakingTicket whiteTicket = Join("White");
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(blackTicket);
        await using IAsyncEnumerator<MatchmakingNotification> white = CreateReader(whiteTicket);
        await ReadCountdownAsync(black);
        await ReadCountdownAsync(white);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        _lifecycle.Completion.SetResult(42);
        Assert.IsTrue(await black.MoveNextAsync());
        Assert.IsTrue(await white.MoveNextAsync());
        Join("Next");

        // Act
        _lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(false,
            new GameConnectionPresence(true, false)));

        // Assert
        Assert.IsTrue(await black.MoveNextAsync().AsTask().WaitAsync(completionTimeout));
        Assert.IsInstanceOfType<MatchCountdownCancelledNotification>(black.Current);
        Assert.IsTrue(await black.MoveNextAsync());
        Assert.IsInstanceOfType<SearchQueuedNotification>(black.Current);
        Assert.IsTrue(await black.MoveNextAsync());
        var next = (MatchCountdownStartedNotification)black.Current;
        Assert.AreEqual("Next", next.OpponentName);
        Assert.IsFalse(await white.MoveNextAsync());
        Assert.IsNotNull(Join("White"));
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledBeforeClaim_DoesNotCreateGameAfterDeadlineAsync()
    {
        // Arrange
        MatchmakingTicket blackTicket = Join("Black");
        Join("White");
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using IAsyncEnumerator<MatchmakingNotification> black = CreateReader(
            blackTicket, cancellation.Token);
        await ReadCountdownAsync(black);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        // Act
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => black.MoveNextAsync().AsTask());
        // Assert
        Assert.AreEqual(0, _lifecycle.CreationCount);
        Assert.IsNotNull(Join("Black"));
    }

    [TestMethod]
    public async Task ReadEventsAsync_ReaderDisposed_ReleasesQueuedPlayerAsync()
    {
        // Arrange
        MatchmakingTicket ticket = Join("Black");
        await using IAsyncEnumerator<MatchmakingNotification> reader = CreateReader(ticket);
        Assert.IsTrue(await reader.MoveNextAsync());
        // Act
        await reader.DisposeAsync();
        // Assert
        Assert.IsNotNull(Join("Black"));
        Assert.AreEqual(0, _lifecycle.CreationCount);
    }

    private MatchmakingTicket Join(string name)
    {
        MatchmakingTicket? ticket = _service.Join(new MatchmakingPlayer
        {
            PlayerKey = name,
            DisplayName = name,
            GuestName = name
        });
        return ticket ?? throw new InvalidOperationException("The test player was not queued.");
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
        Assert.IsTrue(await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout));
        Assert.IsInstanceOfType<SearchQueuedNotification>(reader.Current);
        Assert.IsTrue(await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout));
        Assert.IsInstanceOfType<MatchCountdownStartedNotification>(reader.Current);
    }

    private static async Task<TNotification> ReadUntilAsync<TNotification>(
        IAsyncEnumerator<MatchmakingNotification> reader)
        where TNotification : MatchmakingNotification
    {
        while (await reader.MoveNextAsync().AsTask().WaitAsync(completionTimeout))
        {
            if (reader.Current is TNotification notification)
            {
                return notification;
            }
        }

        throw new InvalidOperationException(
            $"The stream ended before {typeof(TNotification).Name} arrived.");
    }
}
