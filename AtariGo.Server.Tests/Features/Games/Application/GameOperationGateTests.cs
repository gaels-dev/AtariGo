using AtariGo.Server.Infrastructure.Concurrency;
using AtariGo.Server.Features.Games.Application;

namespace AtariGo.Server.Tests.Features.Games.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class GameOperationGateTests
{
    private const int CompletionTimeoutSeconds = 5;
    private static readonly TimeSpan completionTimeout =
        TimeSpan.FromSeconds(CompletionTimeoutSeconds);

    [TestMethod]
    public async Task EnterAsync_SameGame_WaitsUntilLeaseIsReleasedAsync()
    {
        await using GameOperationGate gate = new GameOperationGate();
        using AsyncOperationLease active = await gate.EnterAsync(1, CancellationToken.None);
        Task<AsyncOperationLease> pending = gate.EnterAsync(1, CancellationToken.None);
        bool wasWaiting = !pending.IsCompleted;
        active.Dispose();
        using AsyncOperationLease next = await pending.WaitAsync(completionTimeout);

        Assert.IsTrue(wasWaiting);
    }

    [TestMethod]
    public async Task EnterAsync_IndependentGames_AcquiresBothLeasesAsync()
    {
        await using GameOperationGate gate = new GameOperationGate();
        using AsyncOperationLease first = await gate.EnterAsync(1, CancellationToken.None);
        using AsyncOperationLease second = await gate.EnterAsync(2,
            CancellationToken.None).WaitAsync(completionTimeout);

        Assert.IsNotNull(second);
    }

    [TestMethod]
    public async Task EnterAsync_CancelledWait_ThrowsOperationCanceledExceptionAsync()
    {
        await using GameOperationGate gate = new GameOperationGate();
        using AsyncOperationLease active = await gate.EnterAsync(1, CancellationToken.None);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> cancelled = gate.EnterAsync(1, cancellation.Token);
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => cancelled);
    }

    [TestMethod]
    public async Task Dispose_RepeatedLeaseDisposal_ReleasesOnlyOnceAsync()
    {
        await using GameOperationGate gate = new GameOperationGate();
        AsyncOperationLease first = await gate.EnterAsync(1, CancellationToken.None);
        first.Dispose();
        using AsyncOperationLease second = await gate.EnterAsync(1, CancellationToken.None);
        Parallel.Invoke(first.Dispose, first.Dispose);
        Task<AsyncOperationLease> pending = gate.EnterAsync(1, CancellationToken.None);
        bool wasWaiting = !pending.IsCompleted;
        second.Dispose();
        using AsyncOperationLease third = await pending.WaitAsync(completionTimeout);

        Assert.IsTrue(wasWaiting);
    }

    [TestMethod]
    public async Task DisposeAsync_AdmittedWaiter_ThrowsObjectDisposedExceptionAsync()
    {
        await using GameOperationGate gate = new GameOperationGate();
        using AsyncOperationLease active = await gate.EnterAsync(1, CancellationToken.None);
        Task<AsyncOperationLease> pending = gate.EnterAsync(1, CancellationToken.None);
        Task closing = gate.DisposeAsync().AsTask();
        active.Dispose();
        using AsyncOperationLease next = await pending.WaitAsync(completionTimeout);
        next.Dispose();
        await closing.WaitAsync(completionTimeout);

        await Assert.ThrowsAsync<ObjectDisposedException>(() => gate.EnterAsync(1,
            CancellationToken.None));
        await gate.DisposeAsync();
    }
}
