using AtariGo.GameLogic.Models;

namespace AtariGo.GameLogic.Tests;

[TestClass]
[TestCategory("Unit")]
public sealed class GameStateTests
{
    [TestMethod]
    public void Constructor_NewGame_PlacesCentralCrossBeforeFirstTurn()
    {
        // Arrange
        string[] rows =
        {
            "000000000", "000000000", "000000000",
            "000021000", "000012000", "000000000",
            "000000000", "000000000", "000000000"
        };

        // Act
        GameState state = new GameState();

        // Assert
        Assert.AreEqual(9, GameState.BoardSize);
        Assert.HasCount(81, state.Board);
        Assert.AreEqual(StoneColor.Black, state.Board[4 * 9 + 4]);
        Assert.AreEqual(StoneColor.White, state.Board[3 * 9 + 4]);
        Assert.AreEqual(StoneColor.White, state.Board[4 * 9 + 5]);
        Assert.AreEqual(StoneColor.Black, state.Board[3 * 9 + 5]);
        Assert.AreEqual(2, state.Board.Count(stone => stone == StoneColor.Black));
        Assert.AreEqual(2, state.Board.Count(stone => stone == StoneColor.White));
        Assert.AreEqual(77, state.Board.Count(stone => stone == StoneColor.Empty));
        Assert.AreEqual(0, state.BlackCaptures);
        Assert.AreEqual(0, state.WhiteCaptures);
        Assert.AreEqual(StoneColor.Black, state.CurrentTurn);
        Assert.AreEqual(1, state.TurnNumber);
        Assert.AreEqual(StoneColor.Empty, state.Winner);
        Assert.IsNull(state.LastMove);
        CollectionAssert.AreEqual(new[] { string.Concat(rows) }, state.PositionHistory);
    }

    [TestMethod]
    public void Constructor_IndependentGames_DoNotShareMutableInitialState()
    {
        // Arrange
        GameState first = new GameState();
        GameState second = new GameState();
        string secondPosition = second.PositionHistory.Single();

        // Act
        first.Board[4 * 9 + 4] = StoneColor.Empty;
        first.PositionHistory[0] = string.Empty;

        // Assert
        Assert.AreEqual(StoneColor.Black, second.Board[4 * 9 + 4]);
        Assert.AreEqual(secondPosition, second.PositionHistory.Single());
    }
}
