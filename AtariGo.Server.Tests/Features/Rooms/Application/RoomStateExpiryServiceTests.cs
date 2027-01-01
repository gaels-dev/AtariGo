using System.Data.Common;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Tests.Features.Rooms.Support;
using AtariGo.Server.Tests.Support;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Tests.Features.Rooms.Application;

[TestClass]
[TestCategory("Integration")]
public sealed class RoomStateExpiryServiceTests
{
    private const int SqliteError = 1;
    private static readonly TimeSpan beforeExpiryMargin = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan savedStartLifetime = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    public async Task WorkerTick_ExpiredSavedStart_WaitsForPersistenceBeforeClosureAsync()
    {
        GameCancellationWriteInterceptor interceptor = new GameCancellationWriteInterceptor();
        await using PrivateGameStartTestContext scenario =
            await PrivateGameStartTestContext.CreateAsync(interceptor);
        await scenario.SaveUnconfirmedGameAsync();
        scenario.Database.Time.Advance(savedStartLifetime);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> observer = WatchRoom(scenario,
            timeout.Token);
        Task<bool> closure = observer.MoveNextAsync().AsTask();
        TaskCompletionSource entered = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        interceptor.BeforeWriteAsync = async () =>
        {
            entered.TrySetResult();
            await release.Task.WaitAsync(completionTimeout);
        };
        await using ExpiryWorker worker = await ExpiryWorker.StartAsync(scenario);
        worker.Time.Tick();
        bool closedBeforeCancellation;
        try
        {
            await entered.Task.WaitAsync(completionTimeout);
            closedBeforeCancellation = closure.IsCompleted;
        }
        finally
        {
            release.TrySetResult();
        }

        PrivateRoom closed = await ReadClosedRoomAsync(observer, closure);

        Assert.IsFalse(closedBeforeCancellation);
    }

    [TestMethod]
    public async Task WorkerTick_ExpiredSavedStart_CancelsSavedGameAsync()
    {
        await using PrivateGameStartTestContext scenario =
            await PrivateGameStartTestContext.CreateAsync();
        await scenario.SaveUnconfirmedGameAsync();
        scenario.Database.Time.Advance(savedStartLifetime);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> observer = WatchRoom(scenario,
            timeout.Token);
        Task<bool> closure = observer.MoveNextAsync().AsTask();
        await using ExpiryWorker worker = await ExpiryWorker.StartAsync(scenario);

        worker.Time.Tick();
        PrivateRoom closed = await ReadClosedRoomAsync(observer, closure);
        Game cancelled = await scenario.ReadSavedGameAsync();

        Assert.AreEqual(GameRuntimeState.Cancelled, cancelled.State);
    }

    [TestMethod]
    public async Task WorkerTick_ExpiredSavedStart_PublishesExpiryNoticeAsync()
    {
        await using PrivateGameStartTestContext scenario =
            await PrivateGameStartTestContext.CreateAsync();
        await scenario.SaveUnconfirmedGameAsync();
        scenario.Database.Time.Advance(savedStartLifetime);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> observer = WatchRoom(scenario,
            timeout.Token);
        Task<bool> closure = observer.MoveNextAsync().AsTask();
        await using ExpiryWorker worker = await ExpiryWorker.StartAsync(scenario);

        worker.Time.Tick();
        PrivateRoom closed = await ReadClosedRoomAsync(observer, closure);

        Assert.AreEqual(PrivateRoomNotice.StartExpired, closed.Notice);
    }

    [TestMethod]
    public async Task WorkerTick_DisconnectedSavedStart_CancelsSavedGameAsync()
    {
        await using PrivateGameStartTestContext scenario =
            await PrivateGameStartTestContext.CreateAsync();
        await scenario.SaveUnconfirmedGameAsync();
        scenario.Database.Time.Advance(savedStartLifetime - beforeExpiryMargin);
        scenario.Rooms.PlayerDisconnected(scenario.Room.Opponent!.UserId);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> observer = WatchRoom(scenario,
            timeout.Token);
        Task<bool> closure = observer.MoveNextAsync().AsTask();
        await using ExpiryWorker worker = await ExpiryWorker.StartAsync(scenario);
        worker.Time.Tick();
        PrivateRoom closed = await ReadClosedRoomAsync(observer, closure);
        Game cancelled = await scenario.ReadSavedGameAsync();

        Assert.AreEqual(GameRuntimeState.Cancelled, cancelled.State);
    }

    [TestMethod]
    public async Task
    WorkerTick_DisconnectedSavedStart_PublishesDisconnectionNoticeAsync()
    {
        await using PrivateGameStartTestContext scenario =
            await PrivateGameStartTestContext.CreateAsync();
        await scenario.SaveUnconfirmedGameAsync();
        scenario.Database.Time.Advance(savedStartLifetime - beforeExpiryMargin);
        scenario.Rooms.PlayerDisconnected(scenario.Room.Opponent!.UserId);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> observer = WatchRoom(scenario,
            timeout.Token);
        Task<bool> closure = observer.MoveNextAsync().AsTask();
        await using ExpiryWorker worker = await ExpiryWorker.StartAsync(scenario);
        worker.Time.Tick();
        PrivateRoom closed = await ReadClosedRoomAsync(observer, closure);

        Assert.AreEqual(PrivateRoomNotice.SavedStartDisconnected, closed.Notice);
    }

    [TestMethod]
    public async Task WorkerTick_CancellationFails_KeepsSavedGameWaitingAsync()
    {
        GameCancellationWriteInterceptor interceptor = new GameCancellationWriteInterceptor();
        await using PrivateGameStartTestContext scenario =
            await PrivateGameStartTestContext.CreateAsync(interceptor);
        await scenario.SaveUnconfirmedGameAsync();
        scenario.Database.Time.Advance(savedStartLifetime);
        interceptor.BeforeWriteAsync = () => Task.FromException(new SqliteException(
            "Simulated cancellation write failure.", SqliteError));
        ExpiryFailureLogger logger = new ExpiryFailureLogger();
        await using ExpiryWorker worker = await ExpiryWorker.StartAsync(scenario, logger);
        worker.Time.Tick();
        await logger.FailureRecorded.WaitAsync(completionTimeout);
        Game afterFailure = await scenario.ReadSavedGameAsync();

        Assert.AreEqual(GameRuntimeState.Waiting, afterFailure.State);
    }

    [TestMethod]
    public async Task WorkerTick_CancellationFails_KeepsRoomOpenAsync()
    {
        GameCancellationWriteInterceptor interceptor = new GameCancellationWriteInterceptor();
        await using PrivateGameStartTestContext scenario =
            await PrivateGameStartTestContext.CreateAsync(interceptor);
        await scenario.SaveUnconfirmedGameAsync();
        scenario.Database.Time.Advance(savedStartLifetime);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> observer = WatchRoom(scenario,
            timeout.Token);
        Task<bool> closure = observer.MoveNextAsync().AsTask();
        interceptor.BeforeWriteAsync = () => Task.FromException(new SqliteException(
            "Simulated cancellation write failure.", SqliteError));
        ExpiryFailureLogger logger = new ExpiryFailureLogger();
        await using ExpiryWorker worker = await ExpiryWorker.StartAsync(scenario, logger);
        worker.Time.Tick();
        await logger.FailureRecorded.WaitAsync(completionTimeout);
        bool closedAfterFailure = closure.IsCompleted;
        worker.Time.Tick();
        PrivateRoom closed = await ReadClosedRoomAsync(observer, closure);

        Assert.IsFalse(closedAfterFailure);
    }

    [TestMethod]
    public async Task WorkerTick_CancellationFails_CancelsSavedGameOnRetryAsync()
    {
        GameCancellationWriteInterceptor interceptor = new GameCancellationWriteInterceptor();
        await using PrivateGameStartTestContext scenario =
            await PrivateGameStartTestContext.CreateAsync(interceptor);
        await scenario.SaveUnconfirmedGameAsync();
        scenario.Database.Time.Advance(savedStartLifetime);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> observer = WatchRoom(scenario,
            timeout.Token);
        Task<bool> closure = observer.MoveNextAsync().AsTask();
        interceptor.BeforeWriteAsync = () => Task.FromException(new SqliteException(
            "Simulated cancellation write failure.", SqliteError));
        ExpiryFailureLogger logger = new ExpiryFailureLogger();
        await using ExpiryWorker worker = await ExpiryWorker.StartAsync(scenario, logger);
        worker.Time.Tick();
        await logger.FailureRecorded.WaitAsync(completionTimeout);
        worker.Time.Tick();
        PrivateRoom closed = await ReadClosedRoomAsync(observer, closure);
        Game afterRetry = await scenario.ReadSavedGameAsync();

        Assert.AreEqual(GameRuntimeState.Cancelled, afterRetry.State);
    }

    private static RoomOperationResult ReadCurrentRoom(PrivateGameStartTestContext scenario)
    {
        return scenario.Rooms.JoinRoom(scenario.Room.Host,
            new RoomLocator(scenario.Room.RoomId, string.Empty));
    }

    private static IAsyncEnumerator<RoomOperationResult> WatchRoom(
        PrivateGameStartTestContext scenario, CancellationToken cancellationToken)
    {
        PrivateRoom current = ReadCurrentRoom(scenario).Room
            ?? throw new InvalidOperationException("The pending private room was not found.");
        RoomObservation observation = new RoomObservation(
            current.Host.UserId, current.RoomId, current.Version);
        return scenario.Rooms.WatchRoomAsync(observation, cancellationToken).GetAsyncEnumerator();
    }

    private static async Task<PrivateRoom> ReadClosedRoomAsync(
        IAsyncEnumerator<RoomOperationResult> observer, Task<bool> pending)
    {
        bool received = await pending.WaitAsync(completionTimeout);
        if (!received)
        {
            throw new InvalidOperationException("The room stream ended before its closure.");
        }
        return observer.Current.Room
            ?? throw new InvalidOperationException("The room stream returned no snapshot.");
    }

    private sealed class ExpiryWorker : IAsyncDisposable
    {
        private readonly RoomStateExpiryService _service;

        private ExpiryWorker(PrivateGameStartTestContext scenario,
            ILogger<RoomStateExpiryService> logger)
        {
            Time = new WorkerTimeProvider(scenario.Database.Time);
            _service = new RoomStateExpiryService(scenario.Rooms, Time, logger,
                scenario.Database.Coordinator, scenario.Connections);
        }

        public WorkerTimeProvider Time { get; }

        public static async Task<ExpiryWorker> StartAsync(PrivateGameStartTestContext scenario,
            ILogger<RoomStateExpiryService>? logger = null)
        {
            ExpiryWorker worker = new ExpiryWorker(scenario,
                logger ?? NullLogger<RoomStateExpiryService>.Instance);
            bool started = false;
            try
            {
                await worker._service.StartAsync(CancellationToken.None);
                await worker.Time.Ready.WaitAsync(completionTimeout);
                started = true;
                return worker;
            }
            finally
            {
                if (!started)
                {
                    await worker.DisposeAsync();
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            using RoomStateExpiryService service = _service;
            await service.StopAsync(CancellationToken.None).WaitAsync(completionTimeout);
        }
    }

    private sealed class WorkerTimeProvider : TimeProvider
    {
        private readonly ManualTimeProvider _currentTime;
        private readonly TaskCompletionSource _ready =
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        private WorkerTimer? _timer;

        public WorkerTimeProvider(ManualTimeProvider currentTime)
        {
            _currentTime = currentTime;
        }

        public Task Ready
        {
            get
            {
                return _ready.Task;
            }
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _currentTime.GetUtcNow();
        }

        public override ITimer CreateTimer(TimerCallback callback, object? state,
            TimeSpan dueTime, TimeSpan period)
        {
            _timer = new WorkerTimer(callback, state);
            _ready.TrySetResult();
            return _timer;
        }

        public void Tick()
        {
            WorkerTimer timer = _timer
                ?? throw new InvalidOperationException("The expiry timer has not started.");
            timer.Tick();
        }
    }

    private sealed class WorkerTimer : ITimer
    {
        private readonly TimerCallback _callback;
        private readonly object? _state;
        private int _disposed;

        public WorkerTimer(TimerCallback callback, object? state)
        {
            _callback = callback;
            _state = state;
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            return Volatile.Read(ref _disposed) == 0;
        }

        public void Tick()
        {
            if (Volatile.Read(ref _disposed) == 0)
            {
                _callback(_state);
            }
        }

        public void Dispose()
        {
            Interlocked.Exchange(ref _disposed, 1);
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class ExpiryFailureLogger : ILogger<RoomStateExpiryService>
    {
        private readonly TaskCompletionSource _failure =
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task FailureRecorded
        {
            get
            {
                return _failure.Task;
            }
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Error)
            {
                _failure.TrySetResult();
            }
        }
    }

    private sealed class GameCancellationWriteInterceptor : DbCommandInterceptor
    {
        public Func<Task>? BeforeWriteAsync { get; set; }

        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData,
            InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("UPDATE \"Games\"", StringComparison.Ordinal))
            {
                Func<Task>? beforeWrite = BeforeWriteAsync;
                BeforeWriteAsync = null;
                if (beforeWrite is not null)
                {
                    await beforeWrite();
                }
            }
            return result;
        }
    }
}
