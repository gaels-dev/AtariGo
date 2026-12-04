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
    [DataRow("MatchesResultWinner")]
    [DataRow("MatchesResultBlackCaptures")]
    [DataRow("MatchesResultBoard")]
    [DataRow("MatchesSecondBoard")]
    public void SubmitMove_CornerCapture_MatchesExpectedValues(string observationName)
    {
        GameState initial = new GameState();
        StoneColor[] previousBoard = (StoneColor[])initial.Board.Clone();
        GameState first = Play(initial, StoneColor.Black, new BoardPosition(0, 1));
        GameState second = Play(first, StoneColor.White, new BoardPosition(0, 0));
        GameState result = Play(second, StoneColor.Black, new BoardPosition(1, 0));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultWinner" => ((object? )(StoneColor.Black), (object? )(result.Winner)),
            "MatchesResultBlackCaptures" => ((object? )(1), (object? )(result.BlackCaptures)),
            "MatchesResultBoard" => ((object? )(StoneColor.Empty), (object? )(result.Board[0])),
            "MatchesSecondBoard" => ((object? )(StoneColor.White), (object? )(second.Board[0])),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void SubmitMove_CornerCapture_MatchesInitialBoard2()
    {
        GameState initial = new GameState();
        StoneColor[] previousBoard = (StoneColor[])initial.Board.Clone();
        GameState first = Play(initial, StoneColor.Black, new BoardPosition(0, 1));
        GameState second = Play(first, StoneColor.White, new BoardPosition(0, 0));
        GameState result = Play(second, StoneColor.Black, new BoardPosition(1, 0));
        CollectionAssert.AreEqual(previousBoard, initial.Board);
    }


    [TestMethod]
    public void SubmitMove_SurroundedPoint_MatchesResultRejection()
    {
        GameState state = new GameState
        {
            CurrentTurn = StoneColor.White
        };
        state.Board[1] = StoneColor.Black;
        state.Board[GameState.BoardSize] = StoneColor.Black;
        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.White, new BoardPosition(0, 0)));
        Assert.AreEqual(MoveRejectionReason.Suicide, result.Rejection);
    }


    [TestMethod]
    public void SubmitMove_SurroundedPoint_KeepsResultState()
    {
        GameState state = new GameState
        {
            CurrentTurn = StoneColor.White
        };
        state.Board[1] = StoneColor.Black;
        state.Board[GameState.BoardSize] = StoneColor.Black;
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
        GameState state = initial with
        {
            PositionHistory = [repeated]
        };
        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.Black, new BoardPosition(0, 0)));
        Assert.AreEqual(MoveRejectionReason.Repetition, result.Rejection);
    }


    [TestMethod]
    [DataRow(3, 4, "MatchesResultRejection")]
    [DataRow(3, 5, "MatchesResultRejection")]
    [DataRow(4, 4, "MatchesResultRejection")]
    [DataRow(4, 5, "MatchesResultRejection")]
    [DataRow(3, 4, "MatchesResultStateBlackCaptures")]
    [DataRow(3, 5, "MatchesResultStateBlackCaptures")]
    [DataRow(4, 4, "MatchesResultStateBlackCaptures")]
    [DataRow(4, 5, "MatchesResultStateBlackCaptures")]
    [DataRow(3, 4, "MatchesResultStateWhiteCaptures")]
    [DataRow(3, 5, "MatchesResultStateWhiteCaptures")]
    [DataRow(4, 4, "MatchesResultStateWhiteCaptures")]
    [DataRow(4, 5, "MatchesResultStateWhiteCaptures")]
    public void SubmitMove_InitialStone_MatchesExpectedValues(
        int row,
        int column,
        string observationName)
    {
        GameState state = new GameState();
        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.Black, new BoardPosition(row, column)));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultRejection" => (
                (object? )(MoveRejectionReason.Occupied),
                (object? )(result.Rejection)),
            "MatchesResultStateBlackCaptures" => (
                (object? )(0),
                (object? )(result.State.BlackCaptures)),
            "MatchesResultStateWhiteCaptures" => (
                (object? )(0),
                (object? )(result.State.WhiteCaptures)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(3, 4)]
    [DataRow(3, 5)]
    [DataRow(4, 4)]
    [DataRow(4, 5)]
    public void SubmitMove_InitialStone_KeepsResultState(int row, int column)
    {
        GameState state = new GameState();
        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.Black, new BoardPosition(row, column)));
        Assert.AreSame(state, result.State);
    }


    [TestMethod]
    [DataRow("MatchesNextBlackCaptures")]
    [DataRow("MatchesNextBoard")]
    [DataRow("MatchesNextBoard2")]
    [DataRow("MatchesNextWinner")]
    public void SubmitMove_ConnectedEnemyGroup_MatchesExpectedValues(string observationName)
    {
        GameState state = new GameState
        {
            CaptureGoal = 5
        };
        state.Board[0] = StoneColor.White;
        state.Board[1] = StoneColor.White;
        state.Board[GameState.BoardSize] = StoneColor.Black;
        state.Board[GameState.BoardSize + 1] = StoneColor.Black;
        GameState next = Play(state, StoneColor.Black, new BoardPosition(0, 2));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesNextBlackCaptures" => ((object? )(2), (object? )(next.BlackCaptures)),
            "MatchesNextBoard" => ((object? )(StoneColor.Empty), (object? )(next.Board[0])),
            "MatchesNextBoard2" => ((object? )(StoneColor.Empty), (object? )(next.Board[1])),
            "MatchesNextWinner" => ((object? )(StoneColor.Empty), (object? )(next.Winner)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void SubmitMove_CaptureCreatesLiberty_AcceptsResultIsAccepted()
    {
        GameState state = new GameState();
        state.Board[1] = StoneColor.White;
        state.Board[GameState.BoardSize] = StoneColor.White;
        state.Board[2] = StoneColor.Black;
        state.Board[GameState.BoardSize + 1] = StoneColor.Black;
        state.Board[GameState.BoardSize * 2] = StoneColor.Black;
        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.Black, new BoardPosition(0, 0)));
        Assert.IsTrue(result.IsAccepted);
    }


    [TestMethod]
    public void SubmitMove_CaptureCreatesLiberty_MatchesResultStateBlackCaptures()
    {
        GameState state = new GameState();
        state.Board[1] = StoneColor.White;
        state.Board[GameState.BoardSize] = StoneColor.White;
        state.Board[2] = StoneColor.Black;
        state.Board[GameState.BoardSize + 1] = StoneColor.Black;
        state.Board[GameState.BoardSize * 2] = StoneColor.Black;
        MoveResult result = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.Black, new BoardPosition(0, 0)));
        Assert.AreEqual(2, result.State.BlackCaptures);
    }


    [TestMethod]
    [DataRow("MatchesBoundsRejection")]
    [DataRow("MatchesTurnRejection")]
    public void SubmitMove_InvalidCoordinatesOrTurn_MatchesExpectedValues(string observationName)
    {
        GameState state = new GameState();
        MoveResult bounds = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.Black, new BoardPosition(-1, 0)));
        MoveResult turn = _engine.SubmitMove(
            state,
            new MoveCommand(StoneColor.White, new BoardPosition(0, 0)));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesBoundsRejection" => (
                (object? )(MoveRejectionReason.OutOfBounds),
                (object? )(bounds.Rejection)),
            "MatchesTurnRejection" => (
                (object? )(MoveRejectionReason.NotYourTurn),
                (object? )(turn.Rejection)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesNextCurrentTurn")]
    [DataRow("MatchesNextTurnNumber")]
    [DataRow("MatchesNextPositionHistoryLength")]
    public void SkipTurn_ActiveGame_MatchesExpectedValues(string observationName)
    {
        GameState state = new GameState();
        GameState next = _engine.SkipTurn(state);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesNextCurrentTurn" => (
                (object? )(StoneColor.White),
                (object? )(next.CurrentTurn)),
            "MatchesNextTurnNumber" => ((object? )(2), (object? )(next.TurnNumber)),
            "MatchesNextPositionHistoryLength" => (
                (object? )(state.PositionHistory.Length),
                (object? )(next.PositionHistory.Length)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void SkipTurn_ActiveGame_KeepsNextBoard()
    {
        GameState state = new GameState();
        GameState next = _engine.SkipTurn(state);
        Assert.AreSame(state.Board, next.Board);
    }


    private GameState Play(GameState state, StoneColor color, BoardPosition position)
    {
        MoveResult result = _engine.SubmitMove(state, new MoveCommand(color, position));
        if (!result.IsAccepted)
        {
            throw new InvalidOperationException(result.Rejection.ToString());
        }

        return result.State;
    }
}