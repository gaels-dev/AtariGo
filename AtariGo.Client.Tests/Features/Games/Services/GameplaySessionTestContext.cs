using System.Collections.Concurrent;

using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Games.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.Services;

internal sealed class GameplaySessionTestContext : IAsyncDisposable
{
    private const long DefaultGameId = 1;
    private const long DefaultSnapshotVersion = 1;
    private const int WaitTimeoutSeconds = 5;
    private const int PollIntervalMs = 10;

    private readonly StubGameSessionStream _first;
    private Task _runTask = Task.CompletedTask;

    public GameplaySessionTestContext(
        StubGameSessionStream first,
        StubGameSessionStream? second = null,
        TimeProvider? timeProvider = null)
    {
        _first = first;
        Client.Streams.Enqueue(first);
        if (second is not null)
        {
            Client.Streams.Enqueue(second);
        }
        Session = new GameplaySession(Client, timeProvider: timeProvider);
        Session.Updated += Updates.Enqueue;
    }

    public StubGameSessionClient Client { get; } = new StubGameSessionClient();

    public Task Completion => _runTask;

    public GameplaySession Session { get; }

    public ConcurrentQueue<GameplaySessionUpdate> Updates { get; } =
        new ConcurrentQueue<GameplaySessionUpdate>();

    public async Task StartAsync(long version = DefaultSnapshotVersion)
    {
        _runTask = Session.RunAsync(DefaultGameId, CancellationToken.None);
        _first.Publish(new GameSessionServerEvent
        {
            Snapshot = GameSessionTestData.Snapshot(version)
        });
        await WaitUntilAsync(() => Updates.Any(update => update.ServerEvent?.Snapshot is not null));
    }

    public static async Task WaitUntilAsync(Func<bool> condition)
    {
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(WaitTimeoutSeconds));
        while (!condition())
        {
            await Task.Delay(PollIntervalMs, timeout.Token);
        }
    }

    public async ValueTask DisposeAsync()
    {
        Session.Dispose();
        await _runTask.WaitAsync(TimeSpan.FromSeconds(WaitTimeoutSeconds));
    }
}