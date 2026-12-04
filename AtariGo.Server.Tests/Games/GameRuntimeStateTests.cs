using AtariGo.GameLogic.Models;
using AtariGo.Server.Application.Games;

namespace AtariGo.Server.Tests.Games;
[TestClass]
[TestCategory("Unit")]
public sealed class GameRuntimeStateTests
{
    [TestMethod]
    [DataRow(1, "MatchesStateBoardCaptureGoal")]
    [DataRow(3, "MatchesStateBoardCaptureGoal")]
    [DataRow(5, "MatchesStateBoardCaptureGoal")]
    [DataRow(1, "MatchesStateStatus")]
    [DataRow(3, "MatchesStateStatus")]
    [DataRow(5, "MatchesStateStatus")]
    [DataRow(1, "MatchesStateBoardBoard")]
    [DataRow(3, "MatchesStateBoardBoard")]
    [DataRow(5, "MatchesStateBoardBoard")]
    [DataRow(1, "MatchesStateBoardBoard2")]
    [DataRow(3, "MatchesStateBoardBoard2")]
    [DataRow(5, "MatchesStateBoardBoard2")]
    [DataRow(1, "MatchesStateBoardBoard3")]
    [DataRow(3, "MatchesStateBoardBoard3")]
    [DataRow(5, "MatchesStateBoardBoard3")]
    [DataRow(1, "MatchesStateBoardBoard4")]
    [DataRow(3, "MatchesStateBoardBoard4")]
    [DataRow(5, "MatchesStateBoardBoard4")]
    [DataRow(1, "MatchesStoneStoneStoneColorBlack")]
    [DataRow(3, "MatchesStoneStoneStoneColorBlack")]
    [DataRow(5, "MatchesStoneStoneStoneColorBlack")]
    [DataRow(1, "MatchesStoneStoneStoneColorWhite")]
    [DataRow(3, "MatchesStoneStoneStoneColorWhite")]
    [DataRow(5, "MatchesStoneStoneStoneColorWhite")]
    [DataRow(1, "MatchesStateBoardBlackCaptures")]
    [DataRow(3, "MatchesStateBoardBlackCaptures")]
    [DataRow(5, "MatchesStateBoardBlackCaptures")]
    [DataRow(1, "MatchesStateBoardWhiteCaptures")]
    [DataRow(3, "MatchesStateBoardWhiteCaptures")]
    [DataRow(5, "MatchesStateBoardWhiteCaptures")]
    [DataRow(1, "MatchesStateBoardCurrentTurn")]
    [DataRow(3, "MatchesStateBoardCurrentTurn")]
    [DataRow(5, "MatchesStateBoardCurrentTurn")]
    [DataRow(1, "MatchesStateBoardTurnNumber")]
    [DataRow(3, "MatchesStateBoardTurnNumber")]
    [DataRow(5, "MatchesStateBoardTurnNumber")]
    public void CreateInitial_CaptureGoal_MatchesExpectedValues(
        int captureGoal,
        string observationName)
    {
        DateTime now = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        GameRuntimeState state = GameRuntimeState.CreateInitial(captureGoal, now);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesStateBoardCaptureGoal" => (
                (object? )(captureGoal),
                (object? )(state.Board.CaptureGoal)),
            "MatchesStateStatus" => (
                (object? )(GameRuntimeState.Waiting),
                (object? )(state.Status)),
            "MatchesStateBoardBoard" => (
                (object? )(StoneColor.Black),
                (object? )(state.Board.Board[4 * 9 + 4])),
            "MatchesStateBoardBoard2" => (
                (object? )(StoneColor.White),
                (object? )(state.Board.Board[3 * 9 + 4])),
            "MatchesStateBoardBoard3" => (
                (object? )(StoneColor.White),
                (object? )(state.Board.Board[4 * 9 + 5])),
            "MatchesStateBoardBoard4" => (
                (object? )(StoneColor.Black),
                (object? )(state.Board.Board[3 * 9 + 5])),
            "MatchesStoneStoneStoneColorBlack" => (
                (object? )(2),
                (object? )(state.Board.Board.Count(stone => stone == StoneColor.Black))),
            "MatchesStoneStoneStoneColorWhite" => (
                (object? )(2),
                (object? )(state.Board.Board.Count(stone => stone == StoneColor.White))),
            "MatchesStateBoardBlackCaptures" => (
                (object? )(0),
                (object? )(state.Board.BlackCaptures)),
            "MatchesStateBoardWhiteCaptures" => (
                (object? )(0),
                (object? )(state.Board.WhiteCaptures)),
            "MatchesStateBoardCurrentTurn" => (
                (object? )(StoneColor.Black),
                (object? )(state.Board.CurrentTurn)),
            "MatchesStateBoardTurnNumber" => ((object? )(1), (object? )(state.Board.TurnNumber)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    [DataRow(5)]
    public void CreateInitial_CaptureGoal_OmitsStateBoardLastMove(int captureGoal)
    {
        DateTime now = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        GameRuntimeState state = GameRuntimeState.CreateInitial(captureGoal, now);
        Assert.IsNull(state.Board.LastMove);
    }
}