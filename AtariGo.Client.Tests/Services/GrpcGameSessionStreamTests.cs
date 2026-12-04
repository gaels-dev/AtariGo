using System.IO;
using AtariGo.Client.Services.Games;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class GrpcGameSessionStreamTests
{
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    public async Task
        CompleteAsync_ActiveAndQueuedWrites_ThrowsAsyncNewGameSessionClientEventCancellationTokenNoneAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(
            transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        Task completing = stream.CompleteAsync(CancellationToken.None);
        Task repeated = stream.CompleteAsync(CancellationToken.None);
        bool waited = !completing.IsCompleted && transport.CompleteCount == 0;
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None));
        transport.CompleteFirstWrite();
        await Task.WhenAll(active, queued, completing).WaitAsync(completionTimeout);
    }


    [TestMethod]
    public async Task CompleteAsync_ActiveAndQueuedWrites_AcceptsWaitedAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(
            transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        Task completing = stream.CompleteAsync(CancellationToken.None);
        Task repeated = stream.CompleteAsync(CancellationToken.None);
        bool waited = !completing.IsCompleted && transport.CompleteCount == 0;
        await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None));
        transport.CompleteFirstWrite();
        await Task.WhenAll(active, queued, completing).WaitAsync(completionTimeout);
        Assert.IsTrue(waited);
    }


    [TestMethod]
    public async Task CompleteAsync_ActiveAndQueuedWrites_KeepsRepeatedAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(
            transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        Task completing = stream.CompleteAsync(CancellationToken.None);
        Task repeated = stream.CompleteAsync(CancellationToken.None);
        bool waited = !completing.IsCompleted && transport.CompleteCount == 0;
        await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None));
        transport.CompleteFirstWrite();
        await Task.WhenAll(active, queued, completing).WaitAsync(completionTimeout);
        Assert.AreSame(completing, repeated);
    }


    [TestMethod]
    [DataRow("MatchesTransportWriteCount")]
    [DataRow("MatchesTransportCompleteCount")]
    [DataRow("MatchesTransportDisposeCount")]
    public async Task CompleteAsync_ActiveAndQueuedWrites_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(
            transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        Task completing = stream.CompleteAsync(CancellationToken.None);
        Task repeated = stream.CompleteAsync(CancellationToken.None);
        bool waited = !completing.IsCompleted && transport.CompleteCount == 0;
        await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None));
        transport.CompleteFirstWrite();
        await Task.WhenAll(active, queued, completing).WaitAsync(completionTimeout);
        observations["MatchesTransportWriteCount"] = (
            (object? )(2),
            (object? )(transport.WriteCount));
        observations["MatchesTransportCompleteCount"] = (
            (object? )(1),
            (object? )(transport.CompleteCount));
        observations["MatchesTransportDisposeCount"] = (
            (object? )(0),
            (object? )(transport.DisposeCount));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task CompleteAsync_CancelledWithPendingWrite_ThrowsAsyncCompletingAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task completing = stream.CompleteAsync(cancellation.Token);
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => completing);
        Task disposal = stream.DisposeAsync().AsTask();
        transport.CompleteFirstWrite();
        await Task.WhenAll(active, disposal).WaitAsync(completionTimeout);
    }


    [TestMethod]
    [DataRow("MatchesTransportCompleteCount")]
    [DataRow("MatchesTransportDisposeCount")]
    public async Task CompleteAsync_CancelledWithPendingWrite_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task completing = stream.CompleteAsync(cancellation.Token);
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(() => completing);
        Task disposal = stream.DisposeAsync().AsTask();
        transport.CompleteFirstWrite();
        await Task.WhenAll(active, disposal).WaitAsync(completionTimeout);
        observations["MatchesTransportCompleteCount"] = (
            (object? )(0),
            (object? )(transport.CompleteCount));
        observations["MatchesTransportDisposeCount"] = (
            (object? )(1),
            (object? )(transport.DisposeCount));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task DisposeAsync_ActiveAndQueuedSends_RejectsClosingIsCompletedAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        Task closing = stream.DisposeAsync().AsTask();
        try
        {
            Assert.IsFalse(closing.IsCompleted);
            await ExceptionRecorder.RecordAsync<ObjectDisposedException>(
                () => stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None));
        }
        finally
        {
            transport.CompleteFirstWrite();
        }

        await active.WaitAsync(completionTimeout);
        await ExceptionRecorder.RecordAsync<ObjectDisposedException>(
            () => queued.WaitAsync(completionTimeout));
        await closing.WaitAsync(completionTimeout);
        await stream.DisposeAsync();
    }


    [TestMethod]
    public async Task
        DisposeAsync_ActiveAndQueuedSends_ThrowsAsyncNewGameSessionClientEventCancellationTokenNoneAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        Task closing = stream.DisposeAsync().AsTask();
        try
        {
            await Assert.ThrowsAsync<ObjectDisposedException>(
                () => stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None));
        }
        finally
        {
            transport.CompleteFirstWrite();
        }

        await active.WaitAsync(completionTimeout);
        await ExceptionRecorder.RecordAsync<ObjectDisposedException>(
            () => queued.WaitAsync(completionTimeout));
        await closing.WaitAsync(completionTimeout);
        await stream.DisposeAsync();
    }


    [TestMethod]
    public async Task
        DisposeAsync_ActiveAndQueuedSends_ThrowsAsyncQueuedWaitAsyncCompletionTimeout3Async()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        Task closing = stream.DisposeAsync().AsTask();
        try
        {
            await ExceptionRecorder.RecordAsync<ObjectDisposedException>(
                () => stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None));
        }
        finally
        {
            transport.CompleteFirstWrite();
        }

        await active.WaitAsync(completionTimeout);
        await Assert.ThrowsAsync<ObjectDisposedException>(
            () => queued.WaitAsync(completionTimeout));
        await closing.WaitAsync(completionTimeout);
        await stream.DisposeAsync();
    }


    [TestMethod]
    [DataRow("MatchesTransportWriteCount")]
    [DataRow("MatchesTransportDisposeCount")]
    public async Task DisposeAsync_ActiveAndQueuedSends_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        Task closing = stream.DisposeAsync().AsTask();
        try
        {
            await ExceptionRecorder.RecordAsync<ObjectDisposedException>(
                () => stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None));
        }
        finally
        {
            transport.CompleteFirstWrite();
        }

        await active.WaitAsync(completionTimeout);
        await ExceptionRecorder.RecordAsync<ObjectDisposedException>(
            () => queued.WaitAsync(completionTimeout));
        await closing.WaitAsync(completionTimeout);
        await stream.DisposeAsync();
        observations["MatchesTransportWriteCount"] = (
            (object? )(1),
            (object? )(transport.WriteCount));
        observations["MatchesTransportDisposeCount"] = (
            (object? )(1),
            (object? )(transport.DisposeCount));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        DisposeAsync_CancelledWaiter_ThrowsAsyncQueuedWaitAsyncCompletionTimeoutAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), cancellation.Token);
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => queued.WaitAsync(completionTimeout));
        Task closing = stream.DisposeAsync().AsTask();
        transport.CompleteFirstWrite();
        await Task.WhenAll(active, closing).WaitAsync(completionTimeout);
    }


    [TestMethod]
    [DataRow("MatchesTransportWriteCount")]
    [DataRow("MatchesTransportDisposeCount")]
    public async Task DisposeAsync_CancelledWaiter_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task queued = stream.SendEventAsync(new GameSessionClientEvent(), cancellation.Token);
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => queued.WaitAsync(completionTimeout));
        Task closing = stream.DisposeAsync().AsTask();
        transport.CompleteFirstWrite();
        await Task.WhenAll(active, closing).WaitAsync(completionTimeout);
        observations["MatchesTransportWriteCount"] = (
            (object? )(1),
            (object? )(transport.WriteCount));
        observations["MatchesTransportDisposeCount"] = (
            (object? )(1),
            (object? )(transport.DisposeCount));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        DisposeAsync_FailingActiveWrite_ThrowsAsyncActiveWaitAsyncCompletionTimeoutAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport
        {
            FirstWriteFailure = new IOException("The connection was closed.")
        };
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        Task closing = stream.DisposeAsync().AsTask();
        transport.CompleteFirstWrite();
        IOException failure = await Assert.ThrowsAsync<IOException>(
            () => active.WaitAsync(completionTimeout));
        await closing.WaitAsync(completionTimeout);
    }


    [TestMethod]
    public async Task DisposeAsync_FailingActiveWrite_KeepsFailureAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport
        {
            FirstWriteFailure = new IOException("The connection was closed.")
        };
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        Task closing = stream.DisposeAsync().AsTask();
        transport.CompleteFirstWrite();
        IOException failure = await ExceptionRecorder.RecordAsync<IOException>(
            () => active.WaitAsync(completionTimeout));
        await closing.WaitAsync(completionTimeout);
        Assert.AreSame(transport.FirstWriteFailure, failure);
    }


    [TestMethod]
    public async Task DisposeAsync_FailingActiveWrite_MatchesTransportDisposeCountAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport
        {
            FirstWriteFailure = new IOException("The connection was closed.")
        };
        GrpcGameSessionStream stream = new GrpcGameSessionStream(transport.CreateCall());
        Task active = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        Task closing = stream.DisposeAsync().AsTask();
        transport.CompleteFirstWrite();
        IOException failure = await ExceptionRecorder.RecordAsync<IOException>(
            () => active.WaitAsync(completionTimeout));
        await closing.WaitAsync(completionTimeout);
        Assert.AreEqual(1, transport.DisposeCount);
    }


    [TestMethod]
    [DataRow("MatchesTransportWriteCount")]
    [DataRow("MatchesTransportWriteCount2")]
    public async Task SendEventAsync_ConcurrentWrites_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(
            transport.CreateCall());
        Task first = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        Task second = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        try
        {
            observations["MatchesTransportWriteCount"] = (
                (object? )(1),
                (object? )(transport.WriteCount));
        }
        finally
        {
            transport.CompleteFirstWrite();
        }

        await Task.WhenAll(first, second).WaitAsync(completionTimeout);
        observations["MatchesTransportWriteCount2"] = (
            (object? )(2),
            (object? )(transport.WriteCount));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SendEventAsync_ConcurrentWrites_RejectsSecondIsCompletedAsync()
    {
        ControlledGameSessionTransport transport = new ControlledGameSessionTransport();
        await using GrpcGameSessionStream stream = new GrpcGameSessionStream(
            transport.CreateCall());
        Task first = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        await transport.FirstWriteStarted.WaitAsync(completionTimeout);
        Task second = stream.SendEventAsync(new GameSessionClientEvent(), CancellationToken.None);
        try
        {
            Assert.IsFalse(second.IsCompleted);
        }
        finally
        {
            transport.CompleteFirstWrite();
        }

        await Task.WhenAll(first, second).WaitAsync(completionTimeout);
    }
}