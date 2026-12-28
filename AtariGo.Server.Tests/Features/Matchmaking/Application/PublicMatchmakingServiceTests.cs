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
    [DataRow(1)]
    [DataRow(2)]
    public async Task ReadEventsAsync_SuspendedParticipant_KeepsEligibleStreamAsync(int suspendedId)
    {
        // Arrange
        MatchmakingTicket black = _service.Join(new MatchmakingPlayer
        {
            PlayerKey = "black", DisplayName = "Black", UserId = 1
        })!;
        MatchmakingTicket white = _service.Join(new MatchmakingPlayer
        {
            PlayerKey = "white", DisplayName = "White", UserId = 2
        })!;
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

        // Act
        _lifecycle.Completion.SetException(new AccountSuspendedException(new[] { suspendedId }));
        await eligibleReading.WaitAsync(completionTimeout);

        // Assert
        await Assert.ThrowsExactlyAsync<AccountSuspendedException>(
            () => suspendedReading.WaitAsync(completionTimeout));
        Assert.IsTrue(eligibleReader.Current is MatchCountdownCancelledNotification
            { ParticipantSuspended: true });
    }

    private const long PreparedGameId = 42;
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
        // Arrange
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

        // Act
        await ReadNextAsync<PublicGamePreparedNotification>(reader);

        // Assert
        Assert.IsTrue(time.TimerCount >= 2,
            "An early timer wake must schedule another wait before preparing the game.");
    }

    [TestMethod]
    public async Task ReadEventsAsync_CreationPending_BothReadersWaitAsync()
    {
        // Arrange
        await using MatchReaders readers = await PrepareCountdownAsync();
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));

        // Act
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        bool blackWaited = !blackReading.IsCompleted;
        bool whiteWaited = !whiteReading.IsCompleted;
        _lifecycle.Completion.SetResult(PreparedGameId);
        await Task.WhenAll(blackReading, whiteReading).WaitAsync(completionTimeout);

        // Assert
        Assert.IsTrue(blackWaited);
        Assert.IsTrue(whiteWaited);
    }

    [TestMethod]
    public async Task ReadEventsAsync_TwoReadersAfterCountdown_CreatesOneGameForBothAsync()
    {
        // Arrange
        await using MatchReaders readers = await PrepareCountdownAsync();

        // Act
        await PrepareGameAsync(readers);
        ConfirmBothPlayers();
        PublicGameStartedNotification blackStarted =
            await ReadNextAsync<PublicGameStartedNotification>(readers.Black);
        PublicGameStartedNotification whiteStarted =
            await ReadNextAsync<PublicGameStartedNotification>(readers.White);

        // Assert
        Assert.AreEqual(1, _lifecycle.CreationCount);
        Assert.AreEqual(PreparedGameId, blackStarted.GameId);
        Assert.AreEqual(blackStarted.GameId, whiteStarted.GameId);
    }

    [TestMethod]
    public async Task ReadEventsAsync_PreparingPublicGame_UsesPublicConfigurationAsync()
    {
        // Arrange
        await using MatchReaders readers = await PrepareCountdownAsync();
        LobbyConfiguration expected = new LobbyConfiguration(PublicGameRules.CaptureGoal,
            PublicGameRules.GameTimeSeconds, PublicGameRules.TurnTimeSeconds);

        // Act
        await PrepareGameAsync(readers);

        // Assert
        Assert.AreEqual(expected, _lifecycle.Request!.Configuration);
    }

    [TestMethod]
    [DataRow(true, "Black")]
    [DataRow(false, "White")]
    public async Task ReadEventsAsync_GameStarted_AssignsColorByQueuePositionAsync(
        bool firstPlayer, string expectedColor)
    {
        // Arrange
        await using MatchReaders readers = await PrepareCountdownAsync();
        await PrepareGameAsync(readers);
        IAsyncEnumerator<MatchmakingNotification> reader = readers.White;
        if (firstPlayer)
        {
            reader = readers.Black;
        }

        // Act
        ConfirmBothPlayers();
        PublicGameStartedNotification started =
            await ReadNextAsync<PublicGameStartedNotification>(reader);

        // Assert
        Assert.AreEqual(expectedColor, started.StoneColor);
    }

    [TestMethod]
    public async Task ReadEventsAsync_GameStarted_ClosesBothSearchesAsync()
    {
        // Arrange
        await using MatchReaders readers = await PrepareCountdownAsync();
        await PrepareGameAsync(readers);
        ConfirmBothPlayers();
        await ReadNextAsync<PublicGameStartedNotification>(readers.Black);
        await ReadNextAsync<PublicGameStartedNotification>(readers.White);

        // Act
        bool blackHasMore = await readers.Black.MoveNextAsync().AsTask()
            .WaitAsync(completionTimeout);
        bool whiteHasMore = await readers.White.MoveNextAsync().AsTask()
            .WaitAsync(completionTimeout);

        // Assert
        Assert.IsFalse(blackHasMore);
        Assert.IsFalse(whiteHasMore);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledDuringCountdown_RequeuesWithoutCreatingGameAsync()
    {
        // Arrange
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using MatchReaders readers = await PrepareCountdownAsync(cancellation.Token);
        Task<bool> leaving = readers.Black.MoveNextAsync().AsTask();

        // Act
        cancellation.Cancel();
        OperationCanceledException? failure = await ObserveCancellationAsync(leaving);
        await ReadNextAsync<MatchCountdownCancelledNotification>(readers.White);
        await ReadNextAsync<SearchQueuedNotification>(readers.White);

        // Assert
        Assert.IsNotNull(failure);
        Assert.AreEqual(0, _lifecycle.CreationCount);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledCountdown_RequeuedPlayerStartsNextMatchAsync()
    {
        // Arrange
        MatchmakingTicket remainingTicket = Join(_service, "Remaining");
        MatchmakingTicket leavingTicket = Join(_service, "Leaving");
        MatchmakingTicket waitingTicket = Join(_service, "Waiting");
        await using IAsyncEnumerator<MatchmakingNotification> remaining =
            CreateReader(remainingTicket);
        await using IAsyncEnumerator<MatchmakingNotification> leaving =
            CreateReader(leavingTicket);
        await using IAsyncEnumerator<MatchmakingNotification> waiting =
            CreateReader(waitingTicket);
        await ReadCountdownAsync(remaining);
        await ReadCountdownAsync(leaving);
        await ReadNextAsync<SearchQueuedNotification>(waiting);

        // Act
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

        // Assert
        Assert.AreEqual("Black", started.StoneColor);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CreationFails_ReportsSameFailureToBothPlayersAsync()
    {
        // Arrange
        await using MatchReaders readers = await PrepareCountdownAsync();
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        InvalidOperationException expected = new InvalidOperationException("Creation failed.");

        // Act
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(expected);

        // Assert
        InvalidOperationException blackFailure =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => blackReading.WaitAsync(completionTimeout));
        InvalidOperationException whiteFailure =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => whiteReading.WaitAsync(completionTimeout));
        Assert.AreSame(expected, blackFailure);
        Assert.AreSame(expected, whiteFailure);
        Assert.AreEqual(1, _lifecycle.CreationCount);
    }

    [TestMethod]
    [DataRow("Black")]
    [DataRow("White")]
    public async Task ReadEventsAsync_CreationFails_ReleasesPlayerForNewSearchAsync(
        string playerName)
    {
        // Arrange
        await using MatchReaders readers = await PrepareCountdownAsync();
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();
        _lifecycle.Completion.SetException(new InvalidOperationException("Creation failed."));
        await ObserveCreationFailureAsync(blackReading);
        await ObserveCreationFailureAsync(whiteReading);

        // Act
        MatchmakingTicket? replacement = _service.Join(CreatePlayer(playerName));

        // Assert
        Assert.IsNotNull(replacement);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledDuringPreparation_FinishesCreationAndRequeuesAsync()
    {
        // Arrange
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using MatchReaders readers = await PrepareCountdownAsync(cancellation.Token);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));
        Task<bool> blackReading = readers.Black.MoveNextAsync().AsTask();
        await _lifecycle.Started.Task.WaitAsync(completionTimeout);
        Task<bool> whiteReading = readers.White.MoveNextAsync().AsTask();

        // Act
        cancellation.Cancel();
        bool creationContinued = !blackReading.IsCompleted;
        _lifecycle.Completion.SetResult(PreparedGameId);
        OperationCanceledException? failure = await ObserveCancellationAsync(blackReading);
        await whiteReading.WaitAsync(completionTimeout);
        bool entryCancelled = _lifecycle.Request!.Entry!.IsCancelled;
        _lifecycle.Request.Entry.Complete(new PublicGameEntryResult(false, default));
        await ReadNextAsync<MatchCountdownCancelledNotification>(readers.White);
        await ReadNextAsync<SearchQueuedNotification>(readers.White);

        // Assert
        Assert.IsTrue(creationContinued);
        Assert.IsNotNull(failure);
        Assert.IsTrue(entryCancelled);
        Assert.IsFalse(_lifecycle.CreationCancellation.CanBeCanceled);
        Assert.AreEqual(1, _lifecycle.CreationCount);
    }

    [TestMethod]
    public async Task ReadEventsAsync_EntryTimeout_RequeuesOnlyConfirmedPlayerAsync()
    {
        // Arrange
        await using MatchReaders readers = await PrepareCountdownAsync();
        await PrepareGameAsync(readers);
        Join(_service, "Next");

        // Act
        _lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(false,
            new GameConnectionPresence(true, false)));
        await ReadNextAsync<MatchCountdownCancelledNotification>(readers.Black);
        await ReadNextAsync<SearchQueuedNotification>(readers.Black);
        MatchCountdownStartedNotification next =
            await ReadNextAsync<MatchCountdownStartedNotification>(readers.Black);
        bool whiteHasMore = await readers.White.MoveNextAsync().AsTask()
            .WaitAsync(completionTimeout);
        MatchmakingTicket? whiteReplacement = _service.Join(CreatePlayer("White"));

        // Assert
        Assert.AreEqual("Next", next.OpponentName);
        Assert.IsFalse(whiteHasMore);
        Assert.IsNotNull(whiteReplacement);
    }

    [TestMethod]
    public async Task ReadEventsAsync_CancelledBeforeClaim_DoesNotCreateGameAfterDeadlineAsync()
    {
        // Arrange
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        await using MatchReaders readers = await PrepareCountdownAsync(cancellation.Token);
        _time.Advance(TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds));

        // Act
        cancellation.Cancel();
        OperationCanceledException? failure = await ObserveCancellationAsync(
            readers.Black.MoveNextAsync().AsTask());
        MatchmakingTicket? replacement = _service.Join(CreatePlayer("Black"));

        // Assert
        Assert.IsNotNull(failure);
        Assert.AreEqual(0, _lifecycle.CreationCount);
        Assert.IsNotNull(replacement);
    }

    [TestMethod]
    public async Task ReadEventsAsync_ReaderDisposed_ReleasesQueuedPlayerAsync()
    {
        // Arrange
        MatchmakingTicket ticket = Join(_service, "Black");
        await using IAsyncEnumerator<MatchmakingNotification> reader = CreateReader(ticket);
        await ReadNextAsync<SearchQueuedNotification>(reader);

        // Act
        await reader.DisposeAsync();
        MatchmakingTicket? replacement = _service.Join(CreatePlayer("Black"));

        // Assert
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

    private static async Task<OperationCanceledException?> ObserveCancellationAsync(Task<bool> reading)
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
