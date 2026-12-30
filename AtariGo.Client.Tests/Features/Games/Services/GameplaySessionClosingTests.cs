using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GameplaySessionClosingTests
{
    private const int SingleConnection = 1;
    private const int FinishedSnapshotVersion = 2;
    private const int CloseTimeoutSeconds = 5;
    private const int DeadlineTimeoutSeconds = 10;
    private const string CompletedStatus = "Completed";
    private const string SurrenderReason = "Surrender";

    [TestMethod]
    public async Task CloseAsync_FinishedGame_ReturnsSameTaskForRepeatedCallAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        (Task closing, Task repeated) = await RunFinishedGameCloseAsync(context, stream);

        Assert.AreSame(closing, repeated);
    }

    [TestMethod]
    public async Task CloseAsync_FinishedGame_CompletesStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunFinishedGameCloseAsync(context, stream);

        Assert.IsTrue(stream.IsCompleting);
    }

    [TestMethod]
    public async Task CloseAsync_FinishedGame_DoesNotCancelBeforeCompletionAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunFinishedGameCloseAsync(context, stream);

        Assert.IsFalse(stream.WasCancelledBeforeCompletion);
    }

    [TestMethod]
    public async Task CloseAsync_FinishedGame_DoesNotCancelReadStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunFinishedGameCloseAsync(context, stream);

        Assert.IsFalse(stream.ReadCancellation.IsCancellationRequested);
    }

    [TestMethod]
    public async Task CloseAsync_FinishedGame_DisposesStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunFinishedGameCloseAsync(context, stream);

        Assert.IsTrue(stream.IsDisposed);
    }

    [TestMethod]
    public async Task CloseAsync_FinishedGame_DoesNotReconnectAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunFinishedGameCloseAsync(context, stream);

        Assert.AreEqual(SingleConnection, context.Client.ConnectCount);
    }

    [TestMethod]
    public async Task CloseAsync_ResponseStillOpen_WaitsForServerBeforeDisposingAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream { KeepResponseOpen = true };
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        bool pending = await RunOpenResponseCloseAsync(context, stream);

        Assert.IsTrue(pending);
    }

    [TestMethod]
    public async Task CloseAsync_ResponseStillOpen_DisposesAfterServerFinishesAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream { KeepResponseOpen = true };
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunOpenResponseCloseAsync(context, stream);

        Assert.IsTrue(stream.IsDisposed);
    }

    [TestMethod]
    public async Task CloseAsync_ResponseStillOpen_DoesNotCancelReadStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream { KeepResponseOpen = true };
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunOpenResponseCloseAsync(context, stream);

        Assert.IsFalse(stream.ReadCancellation.IsCancellationRequested);
    }

    [TestMethod]
    public async Task CloseAsync_CancelledWhileServerDoesNotRespond_CancelsReadStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream { KeepResponseOpen = true };
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunCancelledCloseAsync(context, stream);

        Assert.IsTrue(stream.ReadCancellation.IsCancellationRequested);
    }

    [TestMethod]
    public async Task CloseAsync_CancelledWhileServerDoesNotRespond_DoesNotRetryAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream { KeepResponseOpen = true };
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunCancelledCloseAsync(context, stream);

        Assert.AreEqual(SingleConnection, context.Client.ConnectCount);
    }

    [TestMethod]
    public async Task CloseAsync_ServerDoesNotFinish_StartsCompletingStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream { KeepResponseOpen = true };
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunServerTimeoutCloseAsync(context, stream);

        Assert.IsTrue(stream.IsCompleting);
    }

    [TestMethod]
    public async Task CloseAsync_ServerDoesNotFinish_AbortsWhenDeadlineExpiresAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream { KeepResponseOpen = true };
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunServerTimeoutCloseAsync(context, stream);

        Assert.IsTrue(stream.ReadCancellation.IsCancellationRequested);
    }

    [TestMethod]
    public async Task CloseAsync_ServerDoesNotFinish_DoesNotReconnectAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream { KeepResponseOpen = true };
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunServerTimeoutCloseAsync(context, stream);

        Assert.AreEqual(SingleConnection, context.Client.ConnectCount);
    }

    private static async Task<(Task Closing, Task Repeated)> RunFinishedGameCloseAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream stream)
    {
        await context.StartAsync();
        GameSessionSnapshot finished = GameSessionTestData.Snapshot(FinishedSnapshotVersion);
        finished.Status = CompletedStatus;
        finished.EndReason = SurrenderReason;
        finished.Winner = GameStoneState.White;
        stream.Publish(new GameSessionServerEvent { Snapshot = finished });
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Last().ServerEvent?.Snapshot?.Status == CompletedStatus);

        Task closing = context.Session.CloseAsync(CancellationToken.None);
        Task repeated = context.Session.CloseAsync(CancellationToken.None);
        await closing.WaitAsync(TimeSpan.FromSeconds(CloseTimeoutSeconds));
        return (closing, repeated);
    }

    private static async Task<bool> RunOpenResponseCloseAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream stream)
    {
        await context.StartAsync();
        Task closing = context.Session.CloseAsync(CancellationToken.None);
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsCompleting);
        bool pending = !closing.IsCompleted && !stream.IsDisposed;
        stream.FinishResponse();
        await closing.WaitAsync(TimeSpan.FromSeconds(CloseTimeoutSeconds));
        return pending;
    }

    private static async Task RunCancelledCloseAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream stream)
    {
        await context.StartAsync();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task closing = context.Session.CloseAsync(cancellation.Token);
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsCompleting);
        cancellation.Cancel();
        await closing.WaitAsync(TimeSpan.FromSeconds(CloseTimeoutSeconds));
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsDisposed);
    }

    private static async Task RunServerTimeoutCloseAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream stream)
    {
        await context.StartAsync();
        await context.Session.CloseAsync(CancellationToken.None)
            .WaitAsync(TimeSpan.FromSeconds(DeadlineTimeoutSeconds));
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsDisposed);
    }
}
