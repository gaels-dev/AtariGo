using AtariGo.Client.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class GameplaySessionApplicationExitTests
{
    [TestMethod]
    public async Task SurrenderAndCloseAsync_AcceptedResponse_KeepsRepeatedAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        Task exit = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        Task repeated = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        await WaitForSentCountAsync(stream, 1);
        bool waited = !exit.IsCompleted && !stream.IsDisposed && !stream.IsCompleting;
        stream.Publish(AcceptAction(stream.Sent.Single().Surrender.ActionId));
        await exit.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreSame(exit, repeated);
    }


    [TestMethod]
    [DataRow("AcceptsWaited")]
    [DataRow("AcceptsStreamIsCompleting")]
    [DataRow("AcceptsStreamIsDisposed")]
    public async Task SurrenderAndCloseAsync_AcceptedResponse_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        Task exit = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        Task repeated = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        await WaitForSentCountAsync(stream, 1);
        bool waited = !exit.IsCompleted && !stream.IsDisposed && !stream.IsCompleting;
        stream.Publish(AcceptAction(stream.Sent.Single().Surrender.ActionId));
        await exit.WaitAsync(TimeSpan.FromSeconds(5));
        bool? actualObservation = observationName switch
        {
            "AcceptsWaited" => waited,
            "AcceptsStreamIsCompleting" => stream.IsCompleting,
            "AcceptsStreamIsDisposed" => stream.IsDisposed,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task
        SurrenderAndCloseAsync_AcceptedResponse_RejectsStreamWasCancelledBeforeCompletionAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        Task exit = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        Task repeated = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        await WaitForSentCountAsync(stream, 1);
        bool waited = !exit.IsCompleted && !stream.IsDisposed && !stream.IsCompleting;
        stream.Publish(AcceptAction(stream.Sent.Single().Surrender.ActionId));
        await exit.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsFalse(stream.WasCancelledBeforeCompletion);
    }


    [TestMethod]
    public async Task
        SurrenderAndCloseAsync_AcceptedResponse_MatchesContextClientConnectCountAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        Task exit = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        Task repeated = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        await WaitForSentCountAsync(stream, 1);
        bool waited = !exit.IsCompleted && !stream.IsDisposed && !stream.IsCompleting;
        stream.Publish(AcceptAction(stream.Sent.Single().Surrender.ActionId));
        await exit.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(1, context.Client.ConnectCount);
    }


    [TestMethod]
    [DataRow("MatchesStreamSentCount")]
    [DataRow("MatchesStreamSentCount2")]
    public async Task SurrenderAndCloseAsync_MovePending_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        Task exit = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        await context.Session.SubmitMoveAsync(1, 1, CancellationToken.None);
        observations["MatchesStreamSentCount"] = ((object? )(1), (object? )(stream.Sent.Count));
        stream.Publish(AcceptAction(stream.Sent.Single().SubmitMove.ActionId));
        await WaitForSentCountAsync(stream, 2);
        GameSessionClientEvent surrender = stream.Sent.Last();
        stream.Publish(AcceptAction(surrender.Surrender.ActionId));
        await exit.WaitAsync(TimeSpan.FromSeconds(5));
        observations["MatchesStreamSentCount2"] = ((object? )(2), (object? )(stream.Sent.Count));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SurrenderAndCloseAsync_MovePending_HasSurrenderSurrenderAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        Task exit = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        await context.Session.SubmitMoveAsync(1, 1, CancellationToken.None);
        stream.Publish(AcceptAction(stream.Sent.Single().SubmitMove.ActionId));
        await WaitForSentCountAsync(stream, 2);
        GameSessionClientEvent surrender = stream.Sent.Last();
        stream.Publish(AcceptAction(surrender.Surrender.ActionId));
        await exit.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsNotNull(surrender.Surrender);
    }


    [TestMethod]
    public async Task SurrenderAndCloseAsync_MovePending_AcceptsStreamIsCompletingAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        Task exit = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        await context.Session.SubmitMoveAsync(1, 1, CancellationToken.None);
        stream.Publish(AcceptAction(stream.Sent.Single().SubmitMove.ActionId));
        await WaitForSentCountAsync(stream, 2);
        GameSessionClientEvent surrender = stream.Sent.Last();
        stream.Publish(AcceptAction(surrender.Surrender.ActionId));
        await exit.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsTrue(stream.IsCompleting);
    }


    [TestMethod]
    public async Task SurrenderAndCloseAsync_NoResponse_RejectsStreamIsCompletingAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.SurrenderAndCloseAsync(CancellationToken.None).WaitAsync(
            TimeSpan.FromSeconds(10));
        bool IsStreamDisposed()
        {
            return stream.IsDisposed;
        }

        await GameplaySessionTestContext.WaitUntilAsync(IsStreamDisposed);
        Assert.IsFalse(stream.IsCompleting);
        foreach (AtariGo.Client.Models.GameplaySessionUpdate update in context.Updates)
        {
            if (update.ServerEvent?.Snapshot is GameSessionSnapshot snapshot)
            {
            }
        }
    }


    [TestMethod]
    public async Task
        SurrenderAndCloseAsync_NoResponse_AcceptsStreamReadCancellationIsCancellationRequestedAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.SurrenderAndCloseAsync(CancellationToken.None).WaitAsync(
            TimeSpan.FromSeconds(10));
        bool IsStreamDisposed()
        {
            return stream.IsDisposed;
        }

        await GameplaySessionTestContext.WaitUntilAsync(IsStreamDisposed);
        Assert.IsTrue(stream.ReadCancellation.IsCancellationRequested);
        foreach (AtariGo.Client.Models.GameplaySessionUpdate update in context.Updates)
        {
            if (update.ServerEvent?.Snapshot is GameSessionSnapshot snapshot)
            {
            }
        }
    }


    [TestMethod]
    public async Task SurrenderAndCloseAsync_NoResponse_MatchesStreamSentCountAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.SurrenderAndCloseAsync(CancellationToken.None).WaitAsync(
            TimeSpan.FromSeconds(10));
        bool IsStreamDisposed()
        {
            return stream.IsDisposed;
        }

        await GameplaySessionTestContext.WaitUntilAsync(IsStreamDisposed);
        Assert.AreEqual(1, stream.Sent.Count);
        foreach (AtariGo.Client.Models.GameplaySessionUpdate update in context.Updates)
        {
            if (update.ServerEvent?.Snapshot is GameSessionSnapshot snapshot)
            {
            }
        }
    }


    [TestMethod]
    public async Task SurrenderAndCloseAsync_NoResponse_AreNotEqualSnapshotStatusAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.SurrenderAndCloseAsync(CancellationToken.None).WaitAsync(
            TimeSpan.FromSeconds(10));
        bool IsStreamDisposed()
        {
            return stream.IsDisposed;
        }

        await GameplaySessionTestContext.WaitUntilAsync(IsStreamDisposed);
        foreach (AtariGo.Client.Models.GameplaySessionUpdate update in context.Updates)
        {
            if (update.ServerEvent?.Snapshot is GameSessionSnapshot snapshot)
            {
                Assert.AreNotEqual("Completed", snapshot.Status);
            }
        }
    }


    [TestMethod]
    public async Task SurrenderAndCloseAsync_RejectedResponse_AcceptsWaitedAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task exit = context.Session.SurrenderAndCloseAsync(cancellation.Token);
        await WaitForSentCountAsync(stream, 1);
        GameSessionServerEvent rejected = AcceptAction(stream.Sent.Single().Surrender.ActionId);
        rejected.ActionResult.IsAccepted = false;
        rejected.ActionResult.Rejection = "InvalidAction";
        stream.Publish(rejected);
        bool HasMatchingResult()
        {
            return context.Updates.Last().IsMatchingActionResult;
        }

        await GameplaySessionTestContext.WaitUntilAsync(HasMatchingResult);
        bool waited = !exit.IsCompleted && !stream.IsCompleting;
        cancellation.Cancel();
        await exit.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsTrue(waited);
    }


    [TestMethod]
    public async Task SurrenderAndCloseAsync_RejectedResponse_RejectsStreamIsCompletingAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task exit = context.Session.SurrenderAndCloseAsync(cancellation.Token);
        await WaitForSentCountAsync(stream, 1);
        GameSessionServerEvent rejected = AcceptAction(stream.Sent.Single().Surrender.ActionId);
        rejected.ActionResult.IsAccepted = false;
        rejected.ActionResult.Rejection = "InvalidAction";
        stream.Publish(rejected);
        bool HasMatchingResult()
        {
            return context.Updates.Last().IsMatchingActionResult;
        }

        await GameplaySessionTestContext.WaitUntilAsync(HasMatchingResult);
        bool waited = !exit.IsCompleted && !stream.IsCompleting;
        cancellation.Cancel();
        await exit.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsFalse(stream.IsCompleting);
    }


    private static Task WaitForSentCountAsync(StubGameSessionStream stream, int count)
    {
        bool HasExpectedCount()
        {
            return stream.Sent.Count == count;
        }

        return GameplaySessionTestContext.WaitUntilAsync(HasExpectedCount);
    }


    private static GameSessionServerEvent AcceptAction(string actionId)
    {
        return new GameSessionServerEvent
        {
            ActionResult = new GameActionResponse
            {
                ActionId = actionId,
                IsAccepted = true
            }
        };
    }
}