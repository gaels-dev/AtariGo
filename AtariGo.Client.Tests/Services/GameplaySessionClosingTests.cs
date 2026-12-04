using AtariGo.Client.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class GameplaySessionClosingTests
{
    [TestMethod]
    public async Task CloseAsync_FinishedGame_KeepsRepeatedAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        GameSessionSnapshot finished = GameSessionTestData.Snapshot(2);
        finished.Status = "Completed";
        finished.EndReason = "Surrender";
        finished.Winner = GameStoneState.White;
        stream.Publish(new GameSessionServerEvent { Snapshot = finished });
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Last().ServerEvent?.Snapshot?.Status == "Completed");
        Task closing = context.Session.CloseAsync(CancellationToken.None);
        Task repeated = context.Session.CloseAsync(CancellationToken.None);
        await closing.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreSame(closing, repeated);
    }


    [TestMethod]
    [DataRow("AcceptsStreamIsCompleting")]
    [DataRow("AcceptsStreamIsDisposed")]
    public async Task CloseAsync_FinishedGame_AcceptsExpectedConditionsAsync(string observationName)
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        GameSessionSnapshot finished = GameSessionTestData.Snapshot(2);
        finished.Status = "Completed";
        finished.EndReason = "Surrender";
        finished.Winner = GameStoneState.White;
        stream.Publish(new GameSessionServerEvent { Snapshot = finished });
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Last().ServerEvent?.Snapshot?.Status == "Completed");
        Task closing = context.Session.CloseAsync(CancellationToken.None);
        Task repeated = context.Session.CloseAsync(CancellationToken.None);
        await closing.WaitAsync(TimeSpan.FromSeconds(5));
        bool? actualObservation = observationName switch
        {
            "AcceptsStreamIsCompleting" => stream.IsCompleting,
            "AcceptsStreamIsDisposed" => stream.IsDisposed,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("RejectsStreamWasCancelledBeforeCompletion")]
    [DataRow("RejectsStreamReadCancellationIsCancellationRequested")]
    public async Task CloseAsync_FinishedGame_RejectsExpectedConditionsAsync(string observationName)
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        GameSessionSnapshot finished = GameSessionTestData.Snapshot(2);
        finished.Status = "Completed";
        finished.EndReason = "Surrender";
        finished.Winner = GameStoneState.White;
        stream.Publish(new GameSessionServerEvent { Snapshot = finished });
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Last().ServerEvent?.Snapshot?.Status == "Completed");
        Task closing = context.Session.CloseAsync(CancellationToken.None);
        Task repeated = context.Session.CloseAsync(CancellationToken.None);
        await closing.WaitAsync(TimeSpan.FromSeconds(5));
        bool? actualObservation = observationName switch
        {
            "RejectsStreamWasCancelledBeforeCompletion" => stream.WasCancelledBeforeCompletion,
            "RejectsStreamReadCancellationIsCancellationRequested" => stream.ReadCancellation.IsCancellationRequested,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public async Task CloseAsync_FinishedGame_MatchesContextClientConnectCountAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        GameSessionSnapshot finished = GameSessionTestData.Snapshot(2);
        finished.Status = "Completed";
        finished.EndReason = "Surrender";
        finished.Winner = GameStoneState.White;
        stream.Publish(new GameSessionServerEvent { Snapshot = finished });
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Last().ServerEvent?.Snapshot?.Status == "Completed");
        Task closing = context.Session.CloseAsync(CancellationToken.None);
        Task repeated = context.Session.CloseAsync(CancellationToken.None);
        await closing.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(1, context.Client.ConnectCount);
    }


    [TestMethod]
    [DataRow("AcceptsPending")]
    [DataRow("AcceptsStreamIsDisposed")]
    public async Task CloseAsync_ResponseStillOpen_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        StubGameSessionStream stream = new StubGameSessionStream
        {
            KeepResponseOpen = true
        };
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        Task closing = context.Session.CloseAsync(CancellationToken.None);
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsCompleting);
        bool pending = !closing.IsCompleted && !stream.IsDisposed;
        stream.FinishResponse();
        await closing.WaitAsync(TimeSpan.FromSeconds(5));
        bool? actualObservation = observationName switch
        {
            "AcceptsPending" => pending,
            "AcceptsStreamIsDisposed" => stream.IsDisposed,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task
        CloseAsync_ResponseStillOpen_RejectsStreamReadCancellationIsCancellationRequestedAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream
        {
            KeepResponseOpen = true
        };
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        Task closing = context.Session.CloseAsync(CancellationToken.None);
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsCompleting);
        bool pending = !closing.IsCompleted && !stream.IsDisposed;
        stream.FinishResponse();
        await closing.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsFalse(stream.ReadCancellation.IsCancellationRequested);
    }


    [TestMethod]
    public async Task
        CloseAsync_CancelledWhileServerDoesNotRespond_AcceptsStreamReadCancellationIsCancellationRequestedAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream
        {
            KeepResponseOpen = true
        };
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task closing = context.Session.CloseAsync(cancellation.Token);
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsCompleting);
        cancellation.Cancel();
        await closing.WaitAsync(TimeSpan.FromSeconds(5));
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsDisposed);
        Assert.IsTrue(stream.ReadCancellation.IsCancellationRequested);
    }


    [TestMethod]
    public async Task
        CloseAsync_CancelledWhileServerDoesNotRespond_MatchesContextClientConnectCountAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream
        {
            KeepResponseOpen = true
        };
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task closing = context.Session.CloseAsync(cancellation.Token);
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsCompleting);
        cancellation.Cancel();
        await closing.WaitAsync(TimeSpan.FromSeconds(5));
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsDisposed);
        Assert.AreEqual(1, context.Client.ConnectCount);
    }


    [TestMethod]
    [DataRow("AcceptsStreamIsCompleting")]
    [DataRow("AcceptsStreamReadCancellationIsCancellationRequested")]
    public async Task CloseAsync_ServerDoesNotFinish_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        StubGameSessionStream stream = new StubGameSessionStream
        {
            KeepResponseOpen = true
        };
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.CloseAsync(CancellationToken.None).WaitAsync(
            TimeSpan.FromSeconds(10));
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsDisposed);
        bool? actualObservation = observationName switch
        {
            "AcceptsStreamIsCompleting" => stream.IsCompleting,
            "AcceptsStreamReadCancellationIsCancellationRequested" => stream.ReadCancellation.IsCancellationRequested,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task CloseAsync_ServerDoesNotFinish_MatchesContextClientConnectCountAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream
        {
            KeepResponseOpen = true
        };
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.CloseAsync(CancellationToken.None).WaitAsync(
            TimeSpan.FromSeconds(10));
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsDisposed);
        Assert.AreEqual(1, context.Client.ConnectCount);
    }
}