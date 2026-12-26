using AtariGo.GameLogic.Models;
using AtariGo.Server.Features.Games.Application;

namespace AtariGo.Server.Tests.Features.Games.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class GameRuntimeStateTests
{
    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    [DataRow(5)]
    public void CreateInitial_CaptureGoal_StartsWithCentralCrossAndZeroCaptures(int captureGoal)
    {
        // Arrange
        DateTime now = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

        // Act
        GameRuntimeState state = GameRuntimeState.CreateInitial(captureGoal, now);

        // Assert
        Assert.AreEqual(captureGoal, state.Board.CaptureGoal);
        Assert.AreEqual(GameRuntimeState.Waiting, state.Status);
        Assert.AreEqual(StoneColor.Black, state.Board.Board[4 * 9 + 4]);
        Assert.AreEqual(StoneColor.White, state.Board.Board[3 * 9 + 4]);
        Assert.AreEqual(StoneColor.White, state.Board.Board[4 * 9 + 5]);
        Assert.AreEqual(StoneColor.Black, state.Board.Board[3 * 9 + 5]);
        Assert.AreEqual(2, state.Board.Board.Count(stone => stone == StoneColor.Black));
        Assert.AreEqual(2, state.Board.Board.Count(stone => stone == StoneColor.White));
        Assert.AreEqual(0, state.Board.BlackCaptures);
        Assert.AreEqual(0, state.Board.WhiteCaptures);
        Assert.AreEqual(StoneColor.Black, state.Board.CurrentTurn);
        Assert.AreEqual(1, state.Board.TurnNumber);
        Assert.IsNull(state.Board.LastMove);
    }
}
