using System.IO;

using AtariGo.Client.Features.Games.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GrpcGameSessionStreamTests
{
    private const int ZeroCount = 0;
    private const int SingleCount = 1;
    private const int TwoCount = 2;
    private const int CompletionTimeoutSeconds = 5;
    private const string ClosedConnectionDetail = "The connection was closed.";

    private static readonly TimeSpan completionTimeout =
        TimeSpan.FromSeconds(CompletionTimeoutSeconds);

    [TestMethod]
    public async Task CompleteAsync_ActiveAndQueuedWrites_WaitsUntilWritesFinishAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        (bool waited, _, _) = await RunCompleteWithQueuedWritesAsync(transport, stream);

        Assert.IsTrue(waited);
    }

    [TestMethod]
    public async Task CompleteAsync_RepeatedCall_ReturnsSameTaskAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        (_, Task completing, Task repeated) =
            await RunCompleteWithQueuedWritesAsync(transport, stream);

        Assert.AreSame(completing, repeated);
    }

    [TestMethod]
    public async Task CompleteAsync_AfterCalling_RejectsNewWritesAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = await StartActiveWriteAsync(transport, stream);
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        Task completing = stream.CompleteAsync(CancellationToken.None);
        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => stream.SendEventAsync(
                new GameSessionClientEvent(),
                CancellationToken.None));
        }
        finally
        {
            transport.CompleteFirstWrite();
            await Task.WhenAll(active, queued, completing).WaitAsync(completionTimeout);
        }
    }

    [TestMethod]
    public async Task CompleteAsync_ActiveAndQueuedWrites_WritesBothMessagesAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        await RunCompleteWithQueuedWritesAsync(transport, stream);

        Assert.AreEqual(TwoCount, transport.WriteCount);
    }

    [TestMethod]
    public async Task CompleteAsync_ActiveAndQueuedWrites_CompletesTransportOnceAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        await RunCompleteWithQueuedWritesAsync(transport, stream);

        Assert.AreEqual(SingleCount, transport.CompleteCount);
    }

    [TestMethod]
    public async Task CompleteAsync_ActiveAndQueuedWrites_DoesNotDisposeTransportAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        await RunCompleteWithQueuedWritesAsync(transport, stream);

        Assert.AreEqual(ZeroCount, transport.DisposeCount);
    }

    [TestMethod]
    public async Task CompleteAsync_CancelledWithPendingWrite_ThrowsOperationCanceledAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = await StartActiveWriteAsync(transport, stream);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task completing = stream.CompleteAsync(cancellation.Token);
        cancellation.Cancel();
        try
        {
            await Assert.ThrowsAsync<OperationCanceledException>(() => completing);
        }
        finally
        {
            Task disposal = stream.DisposeAsync().AsTask();
            transport.CompleteFirstWrite();
            await Task.WhenAll(active, disposal).WaitAsync(completionTimeout);
        }
    }

    [TestMethod]
    public async Task CompleteAsync_CancelledWithPendingWrite_DoesNotCompleteTransportAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        await RunCancelledCompleteAsync(transport, stream);

        Assert.AreEqual(ZeroCount, transport.CompleteCount);
    }

    [TestMethod]
    public async Task CompleteAsync_CancelledWithPendingWrite_AllowsForcedDisposalAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        await RunCancelledCompleteAsync(transport, stream);

        Assert.AreEqual(SingleCount, transport.DisposeCount);
    }

    [TestMethod]
    public async Task DisposeAsync_ActiveWrite_WaitsBeforeCompletingAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        (bool completedWhileActive, _) = await RunDisposeWithActiveAndQueuedAsync(
            transport,
            stream);

        Assert.IsFalse(completedWhileActive);
    }

    [TestMethod]
    public async Task DisposeAsync_ActiveWrite_RejectsFurtherWritesAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = await StartActiveWriteAsync(transport, stream);
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        Task closing = stream.DisposeAsync().AsTask();
        try
        {
            await Assert.ThrowsAsync<ObjectDisposedException>(() => stream.SendEventAsync(
                new GameSessionClientEvent(),
                CancellationToken.None));
        }
        finally
        {
            transport.CompleteFirstWrite();
            await active.WaitAsync(completionTimeout);
            await IgnoreExceptionAsync<ObjectDisposedException>(
                () => queued.WaitAsync(completionTimeout));
            await closing.WaitAsync(completionTimeout);
        }
    }

    [TestMethod]
    public async Task DisposeAsync_QueuedWrite_ThrowsObjectDisposedAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = await StartActiveWriteAsync(transport, stream);
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        Task closing = stream.DisposeAsync().AsTask();
        transport.CompleteFirstWrite();
        await active.WaitAsync(completionTimeout);

        try
        {
            await Assert.ThrowsAsync<ObjectDisposedException>(
                () => queued.WaitAsync(completionTimeout));
        }
        finally
        {
            await closing.WaitAsync(completionTimeout);
        }
    }

    [TestMethod]
    public async Task DisposeAsync_ActiveAndQueuedSends_WritesOnlyActiveMessageAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        await RunDisposeWithActiveAndQueuedAsync(transport, stream);

        Assert.AreEqual(SingleCount, transport.WriteCount);
    }

    [TestMethod]
    public async Task DisposeAsync_RepeatedDispose_DisposesTransportOnceAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        await RunDisposeWithActiveAndQueuedAsync(transport, stream);

        Assert.AreEqual(SingleCount, transport.DisposeCount);
    }

    [TestMethod]
    public async Task DisposeAsync_CancelledWaiter_ThrowsOperationCanceledAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = await StartActiveWriteAsync(transport, stream);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), cancellation.Token);
        cancellation.Cancel();
        try
        {
            await Assert.ThrowsAsync<OperationCanceledException>(
                () => queued.WaitAsync(completionTimeout));
        }
        finally
        {
            Task closing = stream.DisposeAsync().AsTask();
            transport.CompleteFirstWrite();
            await Task.WhenAll(active, closing).WaitAsync(completionTimeout);
        }
    }

    [TestMethod]
    public async Task DisposeAsync_CancelledWaiter_WritesOnlyActiveMessageAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        await RunDisposeWithCancelledWaiterAsync(transport, stream);

        Assert.AreEqual(SingleCount, transport.WriteCount);
    }

    [TestMethod]
    public async Task DisposeAsync_CancelledWaiter_DisposesTransportOnceAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        await RunDisposeWithCancelledWaiterAsync(transport, stream);

        Assert.AreEqual(SingleCount, transport.DisposeCount);
    }

    [TestMethod]
    public async Task DisposeAsync_FailingActiveWrite_PreservesTransportFailureAsync()
    {
        ControlledGameSessionTransport transport = CreateFailingTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        IOException? failure = await RunDisposeWithFailingWriteAsync(transport, stream);

        Assert.AreSame(transport.FirstWriteFailure, failure);
    }

    [TestMethod]
    public async Task DisposeAsync_FailingActiveWrite_DisposesTransportOnceAsync()
    {
        ControlledGameSessionTransport transport = CreateFailingTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        await RunDisposeWithFailingWriteAsync(transport, stream);

        Assert.AreEqual(SingleCount, transport.DisposeCount);
    }

    [TestMethod]
    public async Task SendEventAsync_ConcurrentWrites_KeepsSingleActiveWriteAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task first = await StartActiveWriteAsync(transport, stream);
        Task second = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        int writesWhileActive = transport.WriteCount;
        transport.CompleteFirstWrite();
        await Task.WhenAll(first, second).WaitAsync(completionTimeout);

        Assert.AreEqual(SingleCount, writesWhileActive);
    }

    [TestMethod]
    public async Task SendEventAsync_ConcurrentWrites_DefersSecondWriteAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task first = await StartActiveWriteAsync(transport, stream);
        Task second = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        bool secondCompletedWhileActive = second.IsCompleted;
        transport.CompleteFirstWrite();
        await Task.WhenAll(first, second).WaitAsync(completionTimeout);

        Assert.IsFalse(secondCompletedWhileActive);
    }

    [TestMethod]
    public async Task SendEventAsync_ConcurrentWrites_CompletesBothMessagesAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task first = await StartActiveWriteAsync(transport, stream);
        Task second = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        transport.CompleteFirstWrite();
        await Task.WhenAll(first, second).WaitAsync(completionTimeout);

        Assert.AreEqual(TwoCount, transport.WriteCount);
    }

    private static ControlledGameSessionTransport CreateFailingTransport()
    {
        return new ControlledGameSessionTransport
        {
            FirstWriteFailure = new IOException(ClosedConnectionDetail)
        };
    }

    private static async Task<Task> StartActiveWriteAsync(
        ControlledGameSessionTransport transport,
        GrpcGameSessionStream stream)
    {
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        return active;
    }

    private static async Task<(bool Waited, Task Completing, Task Repeated)>
        RunCompleteWithQueuedWritesAsync(
            ControlledGameSessionTransport transport,
            GrpcGameSessionStream stream)
    {
        Task active = await StartActiveWriteAsync(transport, stream);
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        Task completing = stream.CompleteAsync(CancellationToken.None);
        Task repeated = stream.CompleteAsync(CancellationToken.None);
        bool waited = !completing.IsCompleted && transport.CompleteCount == ZeroCount;
        transport.CompleteFirstWrite();
        await Task.WhenAll(active, queued, completing).WaitAsync(completionTimeout);
        return (waited, completing, repeated);
    }

    private static async Task RunCancelledCompleteAsync(
        ControlledGameSessionTransport transport,
        GrpcGameSessionStream stream)
    {
        Task active = await StartActiveWriteAsync(transport, stream);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task completing = stream.CompleteAsync(cancellation.Token);
        cancellation.Cancel();
        await IgnoreExceptionAsync<OperationCanceledException>(() => completing);
        Task disposal = stream.DisposeAsync().AsTask();
        transport.CompleteFirstWrite();
        await Task.WhenAll(active, disposal).WaitAsync(completionTimeout);
    }

    private static async Task<(bool CompletedWhileActive, int WriteCount)>
        RunDisposeWithActiveAndQueuedAsync(
            ControlledGameSessionTransport transport,
            GrpcGameSessionStream stream)
    {
        Task active = await StartActiveWriteAsync(transport, stream);
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        Task closing = stream.DisposeAsync().AsTask();
        bool completedWhileActive = closing.IsCompleted;
        transport.CompleteFirstWrite();
        await active.WaitAsync(completionTimeout);
        await IgnoreExceptionAsync<ObjectDisposedException>(
            () => queued.WaitAsync(completionTimeout));
        await closing.WaitAsync(completionTimeout);
        await stream.DisposeAsync();
        return (completedWhileActive, transport.WriteCount);
    }

    private static async Task RunDisposeWithCancelledWaiterAsync(
        ControlledGameSessionTransport transport,
        GrpcGameSessionStream stream)
    {
        Task active = await StartActiveWriteAsync(transport, stream);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), cancellation.Token);
        cancellation.Cancel();
        await IgnoreExceptionAsync<OperationCanceledException>(
            () => queued.WaitAsync(completionTimeout));
        Task closing = stream.DisposeAsync().AsTask();
        transport.CompleteFirstWrite();
        await Task.WhenAll(active, closing).WaitAsync(completionTimeout);
    }

    private static async Task<IOException?> RunDisposeWithFailingWriteAsync(
        ControlledGameSessionTransport transport,
        GrpcGameSessionStream stream)
    {
        Task active = await StartActiveWriteAsync(transport, stream);
        Task closing = stream.DisposeAsync().AsTask();
        transport.CompleteFirstWrite();
        IOException? captured = await CaptureExceptionAsync<IOException>(
            () => active.WaitAsync(completionTimeout));
        await closing.WaitAsync(completionTimeout);
        return captured;
    }

    private static async Task IgnoreExceptionAsync<TException>(Func<Task> action)
        where TException : Exception
    {
        try
        {
            await action();
        }
        catch (TException)
        {
        }
    }

    private static async Task<TException?> CaptureExceptionAsync<TException>(Func<Task> action)
        where TException : Exception
    {
        try
        {
            await action();
        }
        catch (TException exception)
        {
            return exception;
        }
        return null;
    }
}
