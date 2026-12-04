using AtariGo.GameLogic.Models;

namespace AtariGo.GameLogic.Tests;
[TestClass]
[TestCategory("Unit")]
public sealed class GameStateTests
{
    [TestMethod]
    [DataRow("MatchesGameStateBoardSize")]
    [DataRow("MatchesStateBoard")]
    [DataRow("MatchesStateBoard2")]
    [DataRow("MatchesStateBoard3")]
    [DataRow("MatchesStateBoard4")]
    [DataRow("MatchesStoneStoneStoneColorBlack")]
    [DataRow("MatchesStoneStoneStoneColorWhite")]
    [DataRow("MatchesStoneStoneStoneColorEmpty")]
    [DataRow("MatchesStateBlackCaptures")]
    [DataRow("MatchesStateWhiteCaptures")]
    [DataRow("MatchesStateCurrentTurn")]
    [DataRow("MatchesStateTurnNumber")]
    [DataRow("MatchesStateWinner")]
    public void Constructor_NewGame_MatchesExpectedValues(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        string[] rows =
        {
            "000000000",
            "000000000",
            "000000000",
            "000021000",
            "000012000",
            "000000000",
            "000000000",
            "000000000",
            "000000000"
        };
        GameState state = new GameState();
        observations["MatchesGameStateBoardSize"] = (
            (object? )(9),
            (object? )(GameState.BoardSize));
        observations["MatchesStateBoard"] = (
            (object? )(StoneColor.Black),
            (object? )(state.Board[4 * 9 + 4]));
        observations["MatchesStateBoard2"] = (
            (object? )(StoneColor.White),
            (object? )(state.Board[3 * 9 + 4]));
        observations["MatchesStateBoard3"] = (
            (object? )(StoneColor.White),
            (object? )(state.Board[4 * 9 + 5]));
        observations["MatchesStateBoard4"] = (
            (object? )(StoneColor.Black),
            (object? )(state.Board[3 * 9 + 5]));
        observations["MatchesStoneStoneStoneColorBlack"] = (
            (object? )(2),
            (object? )(state.Board.Count(stone => stone == StoneColor.Black)));
        observations["MatchesStoneStoneStoneColorWhite"] = (
            (object? )(2),
            (object? )(state.Board.Count(stone => stone == StoneColor.White)));
        observations["MatchesStoneStoneStoneColorEmpty"] = (
            (object? )(77),
            (object? )(state.Board.Count(stone => stone == StoneColor.Empty)));
        observations["MatchesStateBlackCaptures"] = (
            (object? )(0),
            (object? )(state.BlackCaptures));
        observations["MatchesStateWhiteCaptures"] = (
            (object? )(0),
            (object? )(state.WhiteCaptures));
        observations["MatchesStateCurrentTurn"] = (
            (object? )(StoneColor.Black),
            (object? )(state.CurrentTurn));
        observations["MatchesStateTurnNumber"] = ((object? )(1), (object? )(state.TurnNumber));
        observations["MatchesStateWinner"] = (
            (object? )(StoneColor.Empty),
            (object? )(state.Winner));
        _ = new[]
        {
            string.Concat(rows)
        };
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void Constructor_NewGame_HasCount()
    {
        string[] rows =
        {
            "000000000",
            "000000000",
            "000000000",
            "000021000",
            "000012000",
            "000000000",
            "000000000",
            "000000000",
            "000000000"
        };
        GameState state = new GameState();
        Assert.HasCount(81, state.Board);
        _ = new[]
        {
            string.Concat(rows)
        };
    }


    [TestMethod]
    public void Constructor_NewGame_OmitsStateLastMove()
    {
        string[] rows =
        {
            "000000000",
            "000000000",
            "000000000",
            "000021000",
            "000012000",
            "000000000",
            "000000000",
            "000000000",
            "000000000"
        };
        GameState state = new GameState();
        Assert.IsNull(state.LastMove);
        _ = new[]
        {
            string.Concat(rows)
        };
    }


    [TestMethod]
    public void Constructor_NewGame_MatchesStatePositionHistory4()
    {
        string[] rows =
        {
            "000000000",
            "000000000",
            "000000000",
            "000021000",
            "000012000",
            "000000000",
            "000000000",
            "000000000",
            "000000000"
        };
        GameState state = new GameState();
        CollectionAssert.AreEqual(new[] { string.Concat(rows) }, state.PositionHistory);
    }


    [TestMethod]
    [DataRow("MatchesSecondBoard")]
    [DataRow("MatchesSecondPositionHistorySingle")]
    public void Constructor_IndependentGames_MatchesExpectedValues(string observationName)
    {
        GameState first = new GameState();
        GameState second = new GameState();
        string secondPosition = second.PositionHistory.Single();
        first.Board[4 * 9 + 4] = StoneColor.Empty;
        first.PositionHistory[0] = string.Empty;
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesSecondBoard" => (
                (object? )(StoneColor.Black),
                (object? )(second.Board[4 * 9 + 4])),
            "MatchesSecondPositionHistorySingle" => (
                (object? )(secondPosition),
                (object? )(second.PositionHistory.Single())),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }
}