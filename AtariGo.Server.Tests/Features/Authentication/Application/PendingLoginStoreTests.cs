using Microsoft.Extensions.Options;

using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Infrastructure.Concurrency;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Authentication.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class PendingLoginStoreTests
{
    private const int MaximumPendingLogins = 1;
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    public void TryAdd_AtCapacity_RejectsAnotherAttempt()
    {
        var clock = new ManualTimeProvider();
        using PendingLoginStore store = CreateStore(clock);
        store.TryAdd(CreatePending(clock, "first"));

        bool added = store.TryAdd(CreatePending(clock, "second"));

        Assert.IsFalse(added);
    }

    [TestMethod]
    public void TryAdd_ExpiredAttemptAtCapacity_ReusesSpace()
    {
        var clock = new ManualTimeProvider();
        using PendingLoginStore store = CreateStore(clock);
        store.TryAdd(CreatePending(clock, "first"));
        clock.Advance(LoginVerificationOptions.IssuanceLifetime
            + LoginVerificationOptions.CodeLifetime);

        bool added = store.TryAdd(CreatePending(clock, "second"));

        Assert.IsTrue(added);
    }

    [TestMethod]
    public void Find_StoredAttempt_ReturnsPendingLogin()
    {
        var clock = new ManualTimeProvider();
        using PendingLoginStore store = CreateStore(clock);
        PendingLogin pending = CreatePending(clock, "first");
        store.TryAdd(pending);

        PendingLogin? found = store.Find("first");

        Assert.AreEqual(pending, found);
    }

    [TestMethod]
    public void Find_ExpiredAttempt_ReturnsNull()
    {
        var clock = new ManualTimeProvider();
        using PendingLoginStore store = CreateStore(clock);
        store.TryAdd(CreatePending(clock, "first"));
        clock.Advance(LoginVerificationOptions.IssuanceLifetime
            + LoginVerificationOptions.CodeLifetime);

        PendingLogin? found = store.Find("first");

        Assert.IsNull(found);
    }

    [TestMethod]
    public void Publish_ClosedAttempt_DoesNotRestoreOldState()
    {
        var clock = new ManualTimeProvider();
        using PendingLoginStore store = CreateStore(clock);
        PendingLogin pending = CreatePending(clock, "first");
        store.TryAdd(pending);

        store.Publish(pending with { IsClosed = true });
        store.Publish(pending with { DeliveryStatus = LoginDeliveryStatus.Sent });

        Assert.IsNull(store.Find("first"));
    }

    [TestMethod]
    public async Task EnterAsync_CancelledWaiter_ThrowsOperationCanceledExceptionAsync()
    {
        await using PendingLoginStore store = CreateStore(TimeProvider.System);
        using AsyncOperationLease held = await store.EnterAsync("first", CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        Task<AsyncOperationLease> waiter = store.EnterAsync("first", cancellation.Token);

        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => waiter.WaitAsync(
            completionTimeout));
    }

    [TestMethod]
    public async Task DisposeAsync_AfterClosing_RejectsNewOperationsAsync()
    {
        await using PendingLoginStore store = CreateStore(TimeProvider.System);
        using AsyncOperationLease held = await store.EnterAsync("first", CancellationToken.None);

        Task closing = store.DisposeAsync().AsTask();
        held.Dispose();
        await closing.WaitAsync(completionTimeout);

        await Assert.ThrowsAsync<ObjectDisposedException>(() => store.EnterAsync("first",
            CancellationToken.None));
    }

    private static PendingLoginStore CreateStore(TimeProvider clock)
    {
        return new PendingLoginStore(clock, Options.Create(new LoginVerificationOptions
        {
            MaximumPendingLogins = MaximumPendingLogins
        }));
    }

    private static PendingLogin CreatePending(TimeProvider clock, string tokenHash)
    {
        return new PendingLogin
        {
            UserId = 1,
            TokenHash = tokenHash,
            CodeId = 1,
            IssueUntil = clock.GetUtcNow().UtcDateTime
                .Add(LoginVerificationOptions.IssuanceLifetime)
        };
    }
}
