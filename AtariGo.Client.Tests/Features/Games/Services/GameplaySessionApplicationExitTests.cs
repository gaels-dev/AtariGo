using AtariGo.Client.Features.Games.Models;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GameplaySessionApplicationExitTests
{
    private const int SingleEvent = 1;
    private const int TwoEvents = 2;
    private const int SingleConnection = 1;
    private const int FirstMoveX = 0;
    private const int FirstMoveY = 1;
    private const int SecondMoveX = 1;
    private const int SecondMoveY = 1;
    private const int ExitTimeoutSeconds = 5;
    private const int NoResponseTimeoutSeconds = 10;
    private const string CompletedStatus = "Completed";
    private const string InvalidActionRejection = "InvalidAction";

    [TestMethod]
    public async Task SurrenderAndCloseAsync_RepeatedCall_ReturnsSameTaskAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        (Task exit, Task repeated, _) = await RunAcceptedExitAsync(context, stream);

        Assert.AreSame(exit, repeated);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_AcceptedResponse_WaitsForConfirmationAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        (_, _, bool waited) = await RunAcceptedExitAsync(context, stream);

        Assert.IsTrue(waited);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_AcceptedResponse_CompletesStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunAcceptedExitAsync(context, stream);

        Assert.IsTrue(stream.IsCompleting);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_AcceptedResponse_DoesNotCancelBeforeCompletionAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunAcceptedExitAsync(context, stream);

        Assert.IsFalse(stream.WasCancelledBeforeCompletion);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_AcceptedResponse_DisposesStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunAcceptedExitAsync(context, stream);

        Assert.IsTrue(stream.IsDisposed);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_AcceptedResponse_ConnectsOnceAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunAcceptedExitAsync(context, stream);

        Assert.AreEqual(SingleConnection, context.Client.ConnectCount);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_MovePending_IgnoresSecondMoveBeforeSendingAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(FirstMoveX, FirstMoveY, CancellationToken.None);

        Task exit = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        await context.Session.SubmitMoveAsync(SecondMoveX, SecondMoveY, CancellationToken.None);
        int countWhilePending = stream.Sent.Count;
        stream.Publish(AcceptAction(stream.Sent.Single().SubmitMove.ActionId));
        await WaitForSentCountAsync(stream, TwoEvents);
        stream.Publish(AcceptAction(stream.Sent.Last().Surrender.ActionId));
        await exit.WaitAsync(TimeSpan.FromSeconds(ExitTimeoutSeconds));

        Assert.AreEqual(SingleEvent, countWhilePending);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_MovePending_SendsSurrenderAfterMoveAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        GameSessionClientEvent surrender = await RunMovePendingExitAsync(context, stream);

        Assert.IsNotNull(surrender.Surrender);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_MovePending_CompletesStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunMovePendingExitAsync(context, stream);

        Assert.IsTrue(stream.IsCompleting);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_MovePending_SendsTwoEventsTotalAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunMovePendingExitAsync(context, stream);

        Assert.AreEqual(TwoEvents, stream.Sent.Count);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_NoResponse_DoesNotCompleteStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunNoResponseExitAsync(context, stream);

        Assert.IsFalse(stream.IsCompleting);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_NoResponse_CancelsReadStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunNoResponseExitAsync(context, stream);

        Assert.IsTrue(stream.ReadCancellation.IsCancellationRequested);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_NoResponse_SendsOnlySurrenderAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunNoResponseExitAsync(context, stream);

        Assert.AreEqual(SingleEvent, stream.Sent.Count);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_NoResponse_DoesNotInventCompletedStatusAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunNoResponseExitAsync(context, stream);

        bool hasCompletedSnapshot = context.Updates.Any(
            update => update.ServerEvent?.Snapshot?.Status == CompletedStatus);

        Assert.IsFalse(hasCompletedSnapshot);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_RejectedResponse_WaitsForCancellationAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        bool waited = await RunRejectedExitAsync(context, stream);

        Assert.IsTrue(waited);
    }

    [TestMethod]
    public async Task SurrenderAndCloseAsync_RejectedResponse_DoesNotCompleteStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunRejectedExitAsync(context, stream);

        Assert.IsFalse(stream.IsCompleting);
    }

    private static async Task<(Task Exit, Task Repeated, bool Waited)> RunAcceptedExitAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream stream)
    {
        await context.StartAsync();
        Task exit = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        Task repeated = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        await WaitForSentCountAsync(stream, SingleEvent);
        bool waited = !exit.IsCompleted && !stream.IsDisposed && !stream.IsCompleting;
        stream.Publish(AcceptAction(stream.Sent.Single().Surrender.ActionId));
        await exit.WaitAsync(TimeSpan.FromSeconds(ExitTimeoutSeconds));
        return (exit, repeated, waited);
    }

    private static async Task<GameSessionClientEvent> RunMovePendingExitAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream stream)
    {
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(FirstMoveX, FirstMoveY, CancellationToken.None);
        Task exit = context.Session.SurrenderAndCloseAsync(CancellationToken.None);
        await context.Session.SubmitMoveAsync(SecondMoveX, SecondMoveY, CancellationToken.None);
        stream.Publish(AcceptAction(stream.Sent.Single().SubmitMove.ActionId));
        await WaitForSentCountAsync(stream, TwoEvents);
        GameSessionClientEvent surrender = stream.Sent.Last();
        stream.Publish(AcceptAction(surrender.Surrender.ActionId));
        await exit.WaitAsync(TimeSpan.FromSeconds(ExitTimeoutSeconds));
        return surrender;
    }

    private static async Task RunNoResponseExitAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream stream)
    {
        await context.StartAsync();
        await context.Session.SurrenderAndCloseAsync(CancellationToken.None)
            .WaitAsync(TimeSpan.FromSeconds(NoResponseTimeoutSeconds));
        bool IsStreamDisposed()
        {
            return stream.IsDisposed;
        }
        await GameplaySessionTestContext.WaitUntilAsync(IsStreamDisposed);
    }

    private static async Task<bool> RunRejectedExitAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream stream)
    {
        await context.StartAsync();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task exit = context.Session.SurrenderAndCloseAsync(cancellation.Token);
        await WaitForSentCountAsync(stream, SingleEvent);
        stream.Publish(RejectAction(stream.Sent.Single().Surrender.ActionId));
        bool HasMatchingResult()
        {
            return context.Updates.Last().IsMatchingActionResult;
        }
        await GameplaySessionTestContext.WaitUntilAsync(HasMatchingResult);
        bool waited = !exit.IsCompleted && !stream.IsCompleting;
        cancellation.Cancel();
        await exit.WaitAsync(TimeSpan.FromSeconds(ExitTimeoutSeconds));
        return waited;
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

    private static GameSessionServerEvent RejectAction(string actionId)
    {
        return new GameSessionServerEvent
        {
            ActionResult = new GameActionResponse
            {
                ActionId = actionId,
                IsAccepted = false,
                Rejection = InvalidActionRejection
            }
        };
    }
}