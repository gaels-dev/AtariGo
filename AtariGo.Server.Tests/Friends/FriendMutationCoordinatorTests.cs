using AtariGo.Server.Concurrency;
using AtariGo.Server.Application.Social;

namespace AtariGo.Server.Tests.Friends;
[TestClass]
[TestCategory("Unit")]
public sealed class FriendMutationCoordinatorTests
{
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    public async Task
        DisposeAsync_ActiveAndQueuedLeases_ThrowsAsyncCoordinatorEnterAsyncCancellationTokenNoneAsync()
    {
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        Task<AsyncOperationLease> queued = coordinator.EnterAsync(CancellationToken.None);
        coordinator.Dispose();
        Task closing = coordinator.DisposeAsync().AsTask();
        await Assert.ThrowsAsync<ObjectDisposedException>(
            () => coordinator.EnterAsync(CancellationToken.None));
        held.Dispose();
        held.Dispose();
        using AsyncOperationLease next = await queued.WaitAsync(completionTimeout);
        next.Dispose();
        next.Dispose();
        await closing.WaitAsync(completionTimeout);
    }


    [TestMethod]
    [DataRow("RejectsClosingIsCompleted")]
    [DataRow("RejectsClosingIsCompleted2")]
    public async Task DisposeAsync_ActiveAndQueuedLeases_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        Task<AsyncOperationLease> queued = coordinator.EnterAsync(CancellationToken.None);
        coordinator.Dispose();
        Task closing = coordinator.DisposeAsync().AsTask();
        await ExceptionRecorder.RecordAsync<ObjectDisposedException>(
            () => coordinator.EnterAsync(CancellationToken.None));
        observations["RejectsClosingIsCompleted"] = closing.IsCompleted;
        held.Dispose();
        held.Dispose();
        using AsyncOperationLease next = await queued.WaitAsync(completionTimeout);
        observations["RejectsClosingIsCompleted2"] = closing.IsCompleted;
        next.Dispose();
        next.Dispose();
        await closing.WaitAsync(completionTimeout);
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public async Task
        DisposeAsync_ActiveAndQueuedLeases_AcceptsClosingIsCompletedSuccessfullyAsync()
    {
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        Task<AsyncOperationLease> queued = coordinator.EnterAsync(CancellationToken.None);
        coordinator.Dispose();
        Task closing = coordinator.DisposeAsync().AsTask();
        await ExceptionRecorder.RecordAsync<ObjectDisposedException>(
            () => coordinator.EnterAsync(CancellationToken.None));
        held.Dispose();
        held.Dispose();
        using AsyncOperationLease next = await queued.WaitAsync(completionTimeout);
        next.Dispose();
        next.Dispose();
        await closing.WaitAsync(completionTimeout);
        Assert.IsTrue(closing.IsCompletedSuccessfully);
    }


    [TestMethod]
    public async Task
        DisposeAsync_CancelledWaiter_ThrowsAsyncQueuedWaitAsyncCompletionTimeoutAsync()
    {
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> queued = coordinator.EnterAsync(cancellation.Token);
        Task closing = coordinator.DisposeAsync().AsTask();
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => queued.WaitAsync(completionTimeout));
        held.Dispose();
        await closing.WaitAsync(completionTimeout);
        await ExceptionRecorder.RecordAsync<ObjectDisposedException>(
            () => coordinator.EnterAsync(CancellationToken.None));
    }


    [TestMethod]
    public async Task DisposeAsync_CancelledWaiter_RejectsClosingIsCompletedAsync()
    {
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> queued = coordinator.EnterAsync(cancellation.Token);
        Task closing = coordinator.DisposeAsync().AsTask();
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => queued.WaitAsync(completionTimeout));
        Assert.IsFalse(closing.IsCompleted);
        held.Dispose();
        await closing.WaitAsync(completionTimeout);
        await ExceptionRecorder.RecordAsync<ObjectDisposedException>(
            () => coordinator.EnterAsync(CancellationToken.None));
    }


    [TestMethod]
    public async Task
        DisposeAsync_CancelledWaiter_ThrowsAsyncCoordinatorEnterAsyncCancellationTokenNone3Async()
    {
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> queued = coordinator.EnterAsync(cancellation.Token);
        Task closing = coordinator.DisposeAsync().AsTask();
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => queued.WaitAsync(completionTimeout));
        held.Dispose();
        await closing.WaitAsync(completionTimeout);
        await Assert.ThrowsAsync<ObjectDisposedException>(
            () => coordinator.EnterAsync(CancellationToken.None));
    }


    [TestMethod]
    public async Task
        EnterAsync_CancelledWaiter_ThrowsAsyncCancelledWaitAsyncCompletionTimeoutAsync()
    {
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> cancelled = coordinator.EnterAsync(cancellation.Token);
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => cancelled.WaitAsync(completionTimeout));
        Task<AsyncOperationLease> next = coordinator.EnterAsync(CancellationToken.None);
        bool waitedForOwner = !next.IsCompleted;
        held.Dispose();
        using AsyncOperationLease acquired = await next.WaitAsync(completionTimeout);
    }


    [TestMethod]
    public async Task EnterAsync_CancelledWaiter_AcceptsWaitedForOwnerAsync()
    {
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> cancelled = coordinator.EnterAsync(cancellation.Token);
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => cancelled.WaitAsync(completionTimeout));
        Task<AsyncOperationLease> next = coordinator.EnterAsync(CancellationToken.None);
        bool waitedForOwner = !next.IsCompleted;
        held.Dispose();
        using AsyncOperationLease acquired = await next.WaitAsync(completionTimeout);
        Assert.IsTrue(waitedForOwner);
    }
}