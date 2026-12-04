using AtariGo.Server.Concurrency;
using AtariGo.Server.Application.Games;

namespace AtariGo.Server.Tests.Games;
[TestClass]
[TestCategory("Unit")]
public sealed class GameOperationGateTests
{
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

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
        using AsyncOperationLease second = await gate.EnterAsync(
            2,
            CancellationToken.None).WaitAsync(completionTimeout);
        Assert.IsNotNull(second);
    }


    [TestMethod]
    public async Task EnterAsync_CollidingGames_SharesTheSameGateAsync()
    {
        await using GameOperationGate gate = new GameOperationGate();
        using AsyncOperationLease active = await gate.EnterAsync(1, CancellationToken.None);
        Task<AsyncOperationLease> pending = gate.EnterAsync(129, CancellationToken.None);
        bool wasWaiting = !pending.IsCompleted;
        active.Dispose();
        using AsyncOperationLease next = await pending.WaitAsync(completionTimeout);
        Assert.IsTrue(wasWaiting);
    }


    [TestMethod]
    public async Task EnterAsync_CancelledWait_ThrowsAsyncCancelledAsync()
    {
        await using GameOperationGate gate = new GameOperationGate();
        using AsyncOperationLease active = await gate.EnterAsync(1, CancellationToken.None);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> cancelled = gate.EnterAsync(1, cancellation.Token);
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => cancelled);
        Task<AsyncOperationLease> pending = gate.EnterAsync(1, CancellationToken.None);
        bool wasWaiting = !pending.IsCompleted;
        active.Dispose();
        using AsyncOperationLease next = await pending.WaitAsync(completionTimeout);
    }


    [TestMethod]
    public async Task EnterAsync_CancelledWait_AcceptsWasWaitingAsync()
    {
        await using GameOperationGate gate = new GameOperationGate();
        using AsyncOperationLease active = await gate.EnterAsync(1, CancellationToken.None);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> cancelled = gate.EnterAsync(1, cancellation.Token);
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(() => cancelled);
        Task<AsyncOperationLease> pending = gate.EnterAsync(1, CancellationToken.None);
        bool wasWaiting = !pending.IsCompleted;
        active.Dispose();
        using AsyncOperationLease next = await pending.WaitAsync(completionTimeout);
        Assert.IsTrue(wasWaiting);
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
    [DataRow("AcceptsWaitedForActive")]
    [DataRow("AcceptsWaitedForPending")]
    public async Task DisposeAsync_AdmittedWaiter_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using GameOperationGate gate = new GameOperationGate();
        using AsyncOperationLease active = await gate.EnterAsync(1, CancellationToken.None);
        Task<AsyncOperationLease> pending = gate.EnterAsync(1, CancellationToken.None);
        Task closing = gate.DisposeAsync().AsTask();
        bool waitedForActive = !closing.IsCompleted;
        active.Dispose();
        using AsyncOperationLease next = await pending.WaitAsync(completionTimeout);
        bool waitedForPending = !closing.IsCompleted;
        next.Dispose();
        await closing.WaitAsync(completionTimeout);
        observations["AcceptsWaitedForActive"] = waitedForActive;
        observations["AcceptsWaitedForPending"] = waitedForPending;
        await ExceptionRecorder.RecordAsync<ObjectDisposedException>(
            () => gate.EnterAsync(1, CancellationToken.None));
        await gate.DisposeAsync();
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task
        DisposeAsync_AdmittedWaiter_ThrowsAsyncGateEnterAsyncCancellationTokenNoneAsync()
    {
        await using GameOperationGate gate = new GameOperationGate();
        using AsyncOperationLease active = await gate.EnterAsync(1, CancellationToken.None);
        Task<AsyncOperationLease> pending = gate.EnterAsync(1, CancellationToken.None);
        Task closing = gate.DisposeAsync().AsTask();
        bool waitedForActive = !closing.IsCompleted;
        active.Dispose();
        using AsyncOperationLease next = await pending.WaitAsync(completionTimeout);
        bool waitedForPending = !closing.IsCompleted;
        next.Dispose();
        await closing.WaitAsync(completionTimeout);
        await Assert.ThrowsAsync<ObjectDisposedException>(
            () => gate.EnterAsync(1, CancellationToken.None));
        await gate.DisposeAsync();
    }


    [TestMethod]
    public async Task DisposeAsync_CancelledWaiter_ThrowsAsyncPendingAsync()
    {
        await using GameOperationGate gate = new GameOperationGate();
        using AsyncOperationLease active = await gate.EnterAsync(1, CancellationToken.None);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> pending = gate.EnterAsync(1, cancellation.Token);
        Task closing = gate.DisposeAsync().AsTask();
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => pending);
        bool waitedForActive = !closing.IsCompleted;
        active.Dispose();
        await closing.WaitAsync(completionTimeout);
    }


    [TestMethod]
    public async Task DisposeAsync_CancelledWaiter_AcceptsWaitedForActiveAsync()
    {
        await using GameOperationGate gate = new GameOperationGate();
        using AsyncOperationLease active = await gate.EnterAsync(1, CancellationToken.None);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> pending = gate.EnterAsync(1, cancellation.Token);
        Task closing = gate.DisposeAsync().AsTask();
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(() => pending);
        bool waitedForActive = !closing.IsCompleted;
        active.Dispose();
        await closing.WaitAsync(completionTimeout);
        Assert.IsTrue(waitedForActive);
    }
}