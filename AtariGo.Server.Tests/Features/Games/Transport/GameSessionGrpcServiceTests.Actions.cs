using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Tests.Features.Games.Support;

namespace AtariGo.Server.Tests.Features.Games.Transport;

public sealed partial class GameSessionGrpcServiceTests
{
    private const int FirstActionTurn = 2;
    private const int SecondActionTurn = 3;
    private static readonly (int Row, int Column) firstActionMove = (0, 1);
    private static readonly (int Row, int Column) replyActionMove = (0, 0);
    private static readonly (int Row, int Column) captureActionMove = (1, 0);

    [TestMethod]
    public async Task Connect_ActionClients_ReceiveSameInitialBoardAsync()
    {
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync();

        Assert.AreSequenceEqual(test.BlackInitial.Cells, test.WhiteInitial.Cells);
    }

    [TestMethod]
    public async Task Connect_ActionMove_ReturnsAcceptedResultAsync()
    {
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync();

        await test.SendMoveAsync(test.Black, test.BlackInitial.Version, firstActionMove);
        GameActionResponse response = await test.ReadActionAsync(test.Black);

        Assert.IsTrue(response.IsAccepted);
    }

    [TestMethod]
    public async Task Connect_ActionMove_RequestsOpponentTurnConfirmationAsync()
    {
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync();

        await test.SendMoveAsync(test.Black, test.BlackInitial.Version, firstActionMove);
        GameSessionSnapshot pending = await test.ReadSnapshotAsync(test.White,
            snapshot => snapshot.TurnNumber == FirstActionTurn);

        Assert.IsTrue(pending.TurnConfirmationPending);
    }

    [TestMethod]
    public async Task Connect_ActionCapture_CompletesGameWithBlackWinnerAsync()
    {
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync();

        await test.SendMoveAsync(test.Black, test.BlackInitial.Version, firstActionMove);
        GameSessionSnapshot first = await test.ReadSnapshotAsync(test.White,
            snapshot => snapshot.TurnNumber == FirstActionTurn);
        GameSessionSnapshot whiteTurn = await test.ConfirmTurnAsync(test.White, first);
        await test.SendMoveAsync(test.White, whiteTurn.Version, replyActionMove);
        GameSessionSnapshot second = await test.ReadSnapshotAsync(test.Black,
            snapshot => snapshot.TurnNumber == SecondActionTurn);
        GameSessionSnapshot blackTurn = await test.ConfirmTurnAsync(test.Black, second);
        await test.SendMoveAsync(test.Black, blackTurn.Version, captureActionMove);
        GameSessionSnapshot finished = await test.ReadSnapshotAsync(test.Black,
            snapshot => snapshot.Status == GameRuntimeState.Completed);
        await test.ReadSnapshotAsync(test.White,
            snapshot => snapshot.Status == GameRuntimeState.Completed);

        Assert.AreEqual(GameStoneState.Black, finished.Winner);
    }

    [TestMethod]
    public async Task Connect_ActionWriteFailure_ReturnsUnavailableAsync()
    {
        GameWriteFailureInterceptor interceptor = new GameWriteFailureInterceptor();
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync(interceptor: interceptor);
        interceptor.FailMoveWrite = true;

        await test.SendMoveAsync(test.Black, test.BlackInitial.Version, firstActionMove);
        RpcException? failure = await test.ReadBlackFailureAsync();

        Assert.AreEqual(StatusCode.Unavailable, failure?.StatusCode);
    }

    [TestMethod]
    public async Task Connect_ActionGuestChat_ReturnsGuestNotAllowedAsync()
    {
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync(connectOpponent: false);

        await test.Black.SendAsync(new GameSessionClientEvent
        {
            SendChatMessage = new SendChatMessage { Text = "Hello" }
        }, test.Token);
        GameSessionServerEvent response = await test.Black.ReadAsync(
            delivery => delivery.ChatMessageRejected is not null, test.Token);

        Assert.AreEqual(ChatMessageRejectionReason.GuestNotAllowed,
            response.ChatMessageRejected.Reason);
    }

    [TestMethod]
    public async Task Connect_ActionRejectedChat_AllowsFollowingMoveAsync()
    {
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync(connectOpponent: false);
        await test.Black.SendAsync(new GameSessionClientEvent
        {
            SendChatMessage = new SendChatMessage { Text = "Hello" }
        }, test.Token);
        await test.Black.ReadAsync(
            delivery => delivery.ChatMessageRejected is not null, test.Token);
        await test.ConnectOpponentAsync();

        await test.SendMoveAsync(test.Black, test.BlackInitial.Version, firstActionMove);
        GameSessionSnapshot played = await test.ReadSnapshotAsync(test.White,
            snapshot => snapshot.TurnNumber == FirstActionTurn);

        Assert.AreEqual(GameStoneState.Black, played.Cells.Single(cell =>
            cell.Row == firstActionMove.Row && cell.Column == firstActionMove.Column).Stone);
    }
}
