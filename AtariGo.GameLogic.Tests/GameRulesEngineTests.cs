using AtariGo.GameLogic.Actions;
using AtariGo.GameLogic.Models;
using AtariGo.GameLogic.Rules;

namespace AtariGo.GameLogic.Tests;

[TestClass]
[TestCategory("Unit")]
public sealed class GameRulesEngineTests
{
    private readonly GameRulesEngine _engine = new GameRulesEngine();

    [TestMethod]
    public void SubmitMove_CornerCapture_SetsBlackAsWinner()
    {
        (_, GameState state) = CreateCornerCaptureState();

        MoveResult result = _engine.SubmitMove(
            state, new MoveCommand(StoneColor.Black, new BoardPosition(1, 0)));

        Assert.AreEqual(StoneColor.Black, result.State.Winner);
    }

    [TestMethod]
    public void SubmitMove_CornerCapture_IncrementsBlackCapturesToOne()
    {
        (_, GameState state) = CreateCornerCaptureState();

        MoveResult result = _engine.SubmitMove(
            state, new MoveCommand(StoneColor.Black, new BoardPosition(1, 0)));

        Assert.AreEqual(1, result.State.BlackCaptures);
    }

    [TestMethod]
    public void SubmitMove_CornerCapture_ClearsCapturedCornerCell()
    {
        (_, GameState state) = CreateCornerCaptureState();

        MoveResult result = _engine.SubmitMove(
            state, new MoveCommand(StoneColor.Black, new BoardPosition(1, 0)));

        Assert.AreEqual(StoneColor.Empty, result.State.Board[0]);
    }

    [TestMethod]
    public void SubmitMove_CornerCapture_DoesNotMutateSecondStateBoard()
    {
        (_, GameState second) = CreateCornerCaptureState();

        _engine.SubmitMove(second, new MoveCommand(StoneColor.Black, new BoardPosition(1, 0)));

        Assert.AreEqual(StoneColor.White, second.Board[0]);
    }

    [TestMethod]
    public void SubmitMove_CornerCapture_DoesNotMutateInitialStateBoard()
    {
        GameState initial = new GameState();
        StoneColor[] previousBoard = (StoneColor[])initial.Board.Clone();
        MoveResult first = _engine.SubmitMove(
            initial,
            new MoveCommand(StoneColor.Black, new BoardPosition(0, 1)));
        MoveResult second = _engine.SubmitMove(
            first.State,
            new MoveCommand(StoneColor.White, new BoardPosition(0, 0)));
        _engine.SubmitMove(
            second.State,
            new MoveCommand(StoneColor.Black, new BoardPosition(1, 0)));

        Assert.AreSequenceEqual(previousBoard, initial.Board);
    }

    [TestMethod]
    public void SubmitMove_SurroundedPoint_RejectsSuicide()
    {
        GameState state = CreateSurroundedCornerState();

        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.White, new BoardPosition(0, 0)));

        Assert.AreEqual(MoveRejectionReason.Suicide, result.Rejection);
    }

    [TestMethod]
    public void SubmitMove_SurroundedPoint_ReturnsOriginalState()
    {
        GameState state = CreateSurroundedCornerState();

        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.White, new BoardPosition(0, 0)));

        Assert.AreSame(state, result.State);
    }

    [TestMethod]
    public void SubmitMove_PreviousPosition_RejectsRepetition()
    {
        GameState initial = new GameState();
        string repeated = "1" + initial.PositionHistory[0][1..];
        GameState state = initial with { PositionHistory = [repeated] };

        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.Black, new BoardPosition(0, 0)));

        Assert.AreEqual(MoveRejectionReason.Repetition, result.Rejection);
    }

    [TestMethod]
    [DataRow(3, 4)]
    [DataRow(3, 5)]
    [DataRow(4, 4)]
    [DataRow(4, 5)]
    public void SubmitMove_InitialStone_RejectsOccupiedPosition(int row, int column)
    {
        GameState state = new GameState();

        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.Black, new BoardPosition(row, column)));

        Assert.AreEqual(MoveRejectionReason.Occupied, result.Rejection);
    }

    [TestMethod]
    [DataRow(3, 4)]
    [DataRow(3, 5)]
    [DataRow(4, 4)]
    [DataRow(4, 5)]
    public void SubmitMove_InitialStone_ReturnsOriginalState(int row, int column)
    {
        GameState state = new GameState();

        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.Black, new BoardPosition(row, column)));

        Assert.AreSame(state, result.State);
    }

    [TestMethod]
    [DataRow(3, 4)]
    [DataRow(3, 5)]
    [DataRow(4, 4)]
    [DataRow(4, 5)]
    public void SubmitMove_InitialStone_KeepsBlackCapturesAtZero(int row, int column)
    {
        GameState state = new GameState();

        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.Black, new BoardPosition(row, column)));

        Assert.AreEqual(0, result.State.BlackCaptures);
    }

    [TestMethod]
    [DataRow(3, 4)]
    [DataRow(3, 5)]
    [DataRow(4, 4)]
    [DataRow(4, 5)]
    public void SubmitMove_InitialStone_KeepsWhiteCapturesAtZero(int row, int column)
    {
        GameState state = new GameState();

        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.Black, new BoardPosition(row, column)));

        Assert.AreEqual(0, result.State.WhiteCaptures);
    }

    [TestMethod]
    public void SubmitMove_ConnectedEnemyGroup_IncrementsBlackCapturesByGroupSize()
    {
        GameState state = CreateConnectedEnemyGroupState();

        MoveResult result = _engine.SubmitMove(
            state, new MoveCommand(StoneColor.Black, new BoardPosition(0, 2)));

        Assert.AreEqual(2, result.State.BlackCaptures);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    public void SubmitMove_ConnectedEnemyGroup_ClearsCapturedStone(int boardIndex)
    {
        GameState state = CreateConnectedEnemyGroupState();

        MoveResult result = _engine.SubmitMove(
            state, new MoveCommand(StoneColor.Black, new BoardPosition(0, 2)));

        Assert.AreEqual(StoneColor.Empty, result.State.Board[boardIndex]);
    }

    [TestMethod]
    public void SubmitMove_ConnectedEnemyGroup_LeavesWinnerEmptyBelowGoal()
    {
        GameState state = CreateConnectedEnemyGroupState();

        MoveResult result = _engine.SubmitMove(
            state, new MoveCommand(StoneColor.Black, new BoardPosition(0, 2)));

        Assert.AreEqual(StoneColor.Empty, result.State.Winner);
    }

    [TestMethod]
    public void SubmitMove_CaptureCreatesLiberty_AcceptsApparentlySurroundedMove()
    {
        GameState state = CreateCaptureCreatesLibertyState();

        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.Black, new BoardPosition(0, 0)));

        Assert.IsTrue(result.IsAccepted);
    }

    [TestMethod]
    public void SubmitMove_CaptureCreatesLiberty_IncrementsBlackCapturesToTwo()
    {
        GameState state = CreateCaptureCreatesLibertyState();

        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.Black, new BoardPosition(0, 0)));

        Assert.AreEqual(2, result.State.BlackCaptures);
    }

    [TestMethod]
    public void SubmitMove_OutOfBoundsCoordinates_RejectsMove()
    {
        GameState state = new GameState();

        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.Black, new BoardPosition(-1, 0)));

        Assert.AreEqual(MoveRejectionReason.OutOfBounds, result.Rejection);
    }

    [TestMethod]
    public void SubmitMove_WrongPlayerTurn_RejectsMove()
    {
        GameState state = new GameState();

        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.White, new BoardPosition(0, 0)));

        Assert.AreEqual(MoveRejectionReason.NotYourTurn, result.Rejection);
    }

    [TestMethod]
    public void SkipTurn_ActiveGame_SwitchesCurrentTurnToWhite()
    {
        GameState state = new GameState();

        GameState next = _engine.SkipTurn(state);

        Assert.AreEqual(StoneColor.White, next.CurrentTurn);
    }

    [TestMethod]
    public void SkipTurn_ActiveGame_IncrementsTurnNumberToTwo()
    {
        GameState state = new GameState();

        GameState next = _engine.SkipTurn(state);

        Assert.AreEqual(2, next.TurnNumber);
    }

    [TestMethod]
    public void SkipTurn_ActiveGame_ReusesSameBoardReference()
    {
        GameState state = new GameState();

        GameState next = _engine.SkipTurn(state);

        Assert.AreSame(state.Board, next.Board);
    }

    [TestMethod]
    public void SkipTurn_ActiveGame_DoesNotAddPositionHistoryEntry()
    {
        GameState state = new GameState();
        GameState next = _engine.SkipTurn(state);

        Assert.HasCount(state.PositionHistory.Length, next.PositionHistory);
    }

    [TestMethod]
    public void SubmitMove_CornerCapture_AcceptsMove()
    {
        (_, GameState state) = CreateCornerCaptureState();

        MoveResult result = _engine.SubmitMove(
            state, new MoveCommand(StoneColor.Black, new BoardPosition(1, 0)));

        Assert.IsTrue(result.IsAccepted);
    }

    [TestMethod]
    public void SubmitMove_ConnectedEnemyGroup_AcceptsCapturingMove()
    {
        GameState state = CreateConnectedEnemyGroupState();

        MoveResult result = _engine.SubmitMove(
            state, new MoveCommand(StoneColor.Black, new BoardPosition(0, 2)));

        Assert.IsTrue(result.IsAccepted);
    }

    private (GameState Initial, GameState Second) CreateCornerCaptureState()
    {
        GameState initial = new GameState();
        MoveResult first = _engine.SubmitMove(
            initial, new MoveCommand(StoneColor.Black, new BoardPosition(0, 1)));
        MoveResult second = _engine.SubmitMove(
            first.State, new MoveCommand(StoneColor.White, new BoardPosition(0, 0)));
        return (initial, second.State);
    }

    private static GameState CreateSurroundedCornerState()
    {
        GameState state = new GameState { CurrentTurn = StoneColor.White };
        state.Board[1] = StoneColor.Black;
        state.Board[GameState.BoardSize] = StoneColor.Black;
        return state;
    }

    private static GameState CreateConnectedEnemyGroupState()
    {
        GameState state = new GameState { CaptureGoal = 5 };
        state.Board[0] = StoneColor.White;
        state.Board[1] = StoneColor.White;
        state.Board[GameState.BoardSize] = StoneColor.Black;
        state.Board[GameState.BoardSize + 1] = StoneColor.Black;
        return state;
    }

    private static GameState CreateCaptureCreatesLibertyState()
    {
        GameState state = new GameState();
        state.Board[1] = StoneColor.White;
        state.Board[GameState.BoardSize] = StoneColor.White;
        state.Board[2] = StoneColor.Black;
        state.Board[GameState.BoardSize + 1] = StoneColor.Black;
        state.Board[GameState.BoardSize * 2] = StoneColor.Black;
        return state;
    }
}
