using AtariGo.Server.Infrastructure.Concurrency;
using AtariGo.Server.Features.Social.Application;

using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Social.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class FriendMutationCoordinatorTests
{
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    public async Task DisposeAsync_ActiveAndQueuedLeases_ThrowsObjectDisposedExceptionAsync()
    {
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        Task<AsyncOperationLease> queued = coordinator.EnterAsync(CancellationToken.None);
        coordinator.Dispose();
        Task closing = coordinator.DisposeAsync().AsTask();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => coordinator.EnterAsync(
            CancellationToken.None));
        held.Dispose();
        held.Dispose();
        using AsyncOperationLease next = await queued.WaitAsync(completionTimeout);
        next.Dispose();
        next.Dispose();
        await closing.WaitAsync(completionTimeout);
    }

    [TestMethod]
    public async Task DisposeAsync_ActiveAndQueuedLeases_RejectsClosingIsCompletedAsync()
    {
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        Task<AsyncOperationLease> queued = coordinator.EnterAsync(CancellationToken.None);
        coordinator.Dispose();
        Task closing = coordinator.DisposeAsync().AsTask();
        await TestExceptionCapture.CaptureAsync<ObjectDisposedException>(
            () => coordinator.EnterAsync(CancellationToken.None));

        Assert.IsFalse(closing.IsCompleted);
        held.Dispose();
        held.Dispose();
        using AsyncOperationLease next = await queued.WaitAsync(completionTimeout);
        next.Dispose();
        next.Dispose();
        await closing.WaitAsync(completionTimeout);
    }

    [TestMethod]
    public async Task Dispose_ActiveAndQueuedLeases_RejectsClosingIsCompletedAfterRetryAsync()
    {
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        Task<AsyncOperationLease> queued = coordinator.EnterAsync(CancellationToken.None);
        coordinator.Dispose();
        Task closing = coordinator.DisposeAsync().AsTask();
        await TestExceptionCapture.CaptureAsync<ObjectDisposedException>(
            () => coordinator.EnterAsync(CancellationToken.None));
        held.Dispose();
        held.Dispose();
        using AsyncOperationLease next = await queued.WaitAsync(completionTimeout);

        Assert.IsFalse(closing.IsCompleted);
        next.Dispose();
        next.Dispose();
        await closing.WaitAsync(completionTimeout);
    }

    [TestMethod]
    public async Task DisposeAsync_CancelledWaiter_ThrowsOperationCanceledExceptionAsync()
    {
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> queued = coordinator.EnterAsync(cancellation.Token);
        Task closing = coordinator.DisposeAsync().AsTask();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => queued.WaitAsync(
            completionTimeout));
        held.Dispose();
        await closing.WaitAsync(completionTimeout);
        await TestExceptionCapture.CaptureAsync<ObjectDisposedException>(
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
        await TestExceptionCapture.CaptureAsync<OperationCanceledException>(
            () => queued.WaitAsync(completionTimeout));

        Assert.IsFalse(closing.IsCompleted);
        held.Dispose();
        await closing.WaitAsync(completionTimeout);
        await TestExceptionCapture.CaptureAsync<ObjectDisposedException>(
            () => coordinator.EnterAsync(CancellationToken.None));
    }

    [TestMethod]
    public async Task DisposeAsync_CancelledWaiter_ThrowsObjectDisposedExceptionAsync()
    {
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> queued = coordinator.EnterAsync(cancellation.Token);
        Task closing = coordinator.DisposeAsync().AsTask();
        cancellation.Cancel();
        await TestExceptionCapture.CaptureAsync<OperationCanceledException>(
            () => queued.WaitAsync(completionTimeout));
        held.Dispose();
        await closing.WaitAsync(completionTimeout);

        await Assert.ThrowsAsync<ObjectDisposedException>(() => coordinator.EnterAsync(
            CancellationToken.None));
    }

    [TestMethod]
    public async Task EnterAsync_CancelledWaiter_ThrowsOperationCanceledExceptionAsync()
    {
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> cancelled = coordinator.EnterAsync(cancellation.Token);
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => cancelled.WaitAsync(
            completionTimeout));
        Task<AsyncOperationLease> next = coordinator.EnterAsync(CancellationToken.None);
        bool waitedForOwner = !next.IsCompleted;
        held.Dispose();
        using AsyncOperationLease acquired = await next.WaitAsync(completionTimeout);
    }

    [TestMethod]
    public async Task EnterAsync_CancelledWaiter_ConfirmsWaitedForOwnerAsync()
    {
        await using FriendMutationCoordinator coordinator = new FriendMutationCoordinator();
        using AsyncOperationLease held = await coordinator.EnterAsync(CancellationToken.None);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> cancelled = coordinator.EnterAsync(cancellation.Token);
        cancellation.Cancel();
        await TestExceptionCapture.CaptureAsync<OperationCanceledException>(
            () => cancelled.WaitAsync(completionTimeout));
        Task<AsyncOperationLease> next = coordinator.EnterAsync(CancellationToken.None);
        bool waitedForOwner = !next.IsCompleted;
        held.Dispose();
        using AsyncOperationLease acquired = await next.WaitAsync(completionTimeout);

        Assert.IsTrue(waitedForOwner);
    }
}
