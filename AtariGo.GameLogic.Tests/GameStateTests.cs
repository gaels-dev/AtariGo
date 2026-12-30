using AtariGo.GameLogic.Models;

namespace AtariGo.GameLogic.Tests;

[TestClass]
[TestCategory("Unit")]
public sealed class GameStateTests
{
    private const string ExpectedInitialPosition =
        "000000000" + "000000000" + "000000000" +
        "000021000" + "000012000" + "000000000" +
        "000000000" + "000000000" + "000000000";

    [TestMethod]
    public void BoardSize_Constant_IsNine()
    {
        Assert.AreEqual(9, GameState.BoardSize);
    }

    [TestMethod]
    public void Constructor_NewGame_CreatesBoardWith81Cells()
    {
        GameState state = new GameState();

        Assert.HasCount(81, state.Board);
    }

    [TestMethod]
    public void Constructor_NewGame_PlacesBlackStoneAtRow4Col4()
    {
        GameState state = new GameState();

        Assert.AreEqual(StoneColor.Black, state.Board[4 * GameState.BoardSize + 4]);
    }

    [TestMethod]
    public void Constructor_NewGame_PlacesWhiteStoneAtRow3Col4()
    {
        GameState state = new GameState();

        Assert.AreEqual(StoneColor.White, state.Board[3 * GameState.BoardSize + 4]);
    }

    [TestMethod]
    public void Constructor_NewGame_PlacesWhiteStoneAtRow4Col5()
    {
        GameState state = new GameState();

        Assert.AreEqual(StoneColor.White, state.Board[4 * GameState.BoardSize + 5]);
    }

    [TestMethod]
    public void Constructor_NewGame_PlacesBlackStoneAtRow3Col5()
    {
        GameState state = new GameState();

        Assert.AreEqual(StoneColor.Black, state.Board[3 * GameState.BoardSize + 5]);
    }

    [TestMethod]
    public void Constructor_NewGame_InitializesTwoBlackStones()
    {
        GameState state = new GameState();

        Assert.AreEqual(2, state.Board.Count(stone => stone == StoneColor.Black));
    }

    [TestMethod]
    public void Constructor_NewGame_InitializesTwoWhiteStones()
    {
        GameState state = new GameState();

        Assert.AreEqual(2, state.Board.Count(stone => stone == StoneColor.White));
    }

    [TestMethod]
    public void Constructor_NewGame_InitializesSeventySevenEmptyCells()
    {
        GameState state = new GameState();

        Assert.AreEqual(77, state.Board.Count(stone => stone == StoneColor.Empty));
    }

    [TestMethod]
    public void Constructor_NewGame_InitializesBlackCapturesToZero()
    {
        GameState state = new GameState();

        Assert.AreEqual(0, state.BlackCaptures);
    }

    [TestMethod]
    public void Constructor_NewGame_InitializesWhiteCapturesToZero()
    {
        GameState state = new GameState();

        Assert.AreEqual(0, state.WhiteCaptures);
    }

    [TestMethod]
    public void Constructor_NewGame_SetsCaptureGoalToOne()
    {
        GameState state = new GameState();

        Assert.AreEqual(1, state.CaptureGoal);
    }

    [TestMethod]
    public void Constructor_NewGame_SetsCurrentTurnToBlack()
    {
        GameState state = new GameState();

        Assert.AreEqual(StoneColor.Black, state.CurrentTurn);
    }

    [TestMethod]
    public void Constructor_NewGame_SetsTurnNumberToOne()
    {
        GameState state = new GameState();

        Assert.AreEqual(1, state.TurnNumber);
    }

    [TestMethod]
    public void Constructor_NewGame_SetsWinnerToEmpty()
    {
        GameState state = new GameState();

        Assert.AreEqual(StoneColor.Empty, state.Winner);
    }

    [TestMethod]
    public void Constructor_NewGame_LeavesLastMoveNull()
    {
        GameState state = new GameState();

        Assert.IsNull(state.LastMove);
    }

    [TestMethod]
    public void Constructor_NewGame_RecordsInitialPositionHistory()
    {
        GameState state = new GameState();

        CollectionAssert.AreEqual(new[] { ExpectedInitialPosition }, state.PositionHistory);
    }

    [TestMethod]
    public void Constructor_IndependentGames_MutatingFirstBoardDoesNotAffectSecond()
    {
        GameState first = new GameState();
        GameState second = new GameState();

        first.Board[4 * GameState.BoardSize + 4] = StoneColor.Empty;

        Assert.AreEqual(StoneColor.Black, second.Board[4 * GameState.BoardSize + 4]);
    }

    [TestMethod]
    public void Constructor_IndependentGames_MutatingFirstHistoryDoesNotAffectSecond()
    {
        GameState first = new GameState();
        GameState second = new GameState();
        string secondPosition = second.PositionHistory.Single();

        first.PositionHistory[0] = string.Empty;

        Assert.AreEqual(secondPosition, second.PositionHistory.Single());
    }
}
