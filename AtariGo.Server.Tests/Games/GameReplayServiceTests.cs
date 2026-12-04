using AtariGo.GameLogic.Models;
using AtariGo.GameLogic.Rules;
using AtariGo.Server.Application.Games.Persistence;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Games;
[TestClass]
[TestCategory("Unit")]
public sealed class GameReplayServiceTests
{
    [TestMethod]
    [DataRow("MatchesStateBoard")]
    [DataRow("MatchesStateBoard2")]
    [DataRow("MatchesStateBoard3")]
    [DataRow("MatchesStateBoard4")]
    [DataRow("MatchesStoneStoneStoneColorBlack")]
    [DataRow("MatchesStoneStoneStoneColorWhite")]
    [DataRow("MatchesStateBlackCaptures")]
    [DataRow("MatchesStateWhiteCaptures")]
    [DataRow("MatchesStateTurnNumber")]
    public void Reconstruct_NoMoves_MatchesExpectedValues(string observationName)
    {
        Game game = CreateGame();
        GameReplayService service = new GameReplayService(new GameRulesEngine());
        GameState state = service.Reconstruct(game, Array.Empty<Move>());
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesStateBoard" => (
                (object? )(StoneColor.Black),
                (object? )(state.Board[4 * 9 + 4])),
            "MatchesStateBoard2" => (
                (object? )(StoneColor.White),
                (object? )(state.Board[3 * 9 + 4])),
            "MatchesStateBoard3" => (
                (object? )(StoneColor.White),
                (object? )(state.Board[4 * 9 + 5])),
            "MatchesStateBoard4" => (
                (object? )(StoneColor.Black),
                (object? )(state.Board[3 * 9 + 5])),
            "MatchesStoneStoneStoneColorBlack" => (
                (object? )(2),
                (object? )(state.Board.Count(stone => stone == StoneColor.Black))),
            "MatchesStoneStoneStoneColorWhite" => (
                (object? )(2),
                (object? )(state.Board.Count(stone => stone == StoneColor.White))),
            "MatchesStateBlackCaptures" => ((object? )(0), (object? )(state.BlackCaptures)),
            "MatchesStateWhiteCaptures" => ((object? )(0), (object? )(state.WhiteCaptures)),
            "MatchesStateTurnNumber" => ((object? )(1), (object? )(state.TurnNumber)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void Reconstruct_NoMoves_HasCount()
    {
        Game game = CreateGame();
        GameReplayService service = new GameReplayService(new GameRulesEngine());
        GameState state = service.Reconstruct(game, Array.Empty<Move>());
        Assert.HasCount(1, state.PositionHistory);
    }


    [TestMethod]
    public void Reconstruct_NoMoves_OmitsStateLastMove()
    {
        Game game = CreateGame();
        GameReplayService service = new GameReplayService(new GameRulesEngine());
        GameState state = service.Reconstruct(game, Array.Empty<Move>());
        Assert.IsNull(state.LastMove);
    }


    [TestMethod]
    [DataRow("MatchesBoardBoard")]
    [DataRow("MatchesBoardBlackCaptures")]
    [DataRow("MatchesBoardTurnNumber")]
    [DataRow("MatchesBoardWinner")]
    public void Reconstruct_SkippedTurns_MatchesExpectedValues(string observationName)
    {
        Game game = CreateGame();
        Move[] moves = [new Move
        {
            GamePlayerId = 1,
            TurnNumber = 1,
            Row = 0,
            Column = 1
        }, new Move
        {
            GamePlayerId = 2,
            TurnNumber = 2,
            Row = 0,
            Column = 0
        }, new Move
        {
            GamePlayerId = 1,
            TurnNumber = 5,
            Row = 1,
            Column = 0,
            CapturedStones = 1
        }

        ];
        GameReplayService service = new GameReplayService(new GameRulesEngine());
        GameState board = service.Reconstruct(game, moves);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesBoardBoard" => ((object? )(StoneColor.Empty), (object? )(board.Board[0])),
            "MatchesBoardBlackCaptures" => ((object? )(1), (object? )(board.BlackCaptures)),
            "MatchesBoardTurnNumber" => ((object? )(6), (object? )(board.TurnNumber)),
            "MatchesBoardWinner" => ((object? )(StoneColor.Black), (object? )(board.Winner)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void Reconstruct_SkippedTurns_HasCount()
    {
        Game game = CreateGame();
        Move[] moves = [new Move
        {
            GamePlayerId = 1,
            TurnNumber = 1,
            Row = 0,
            Column = 1
        }, new Move
        {
            GamePlayerId = 2,
            TurnNumber = 2,
            Row = 0,
            Column = 0
        }, new Move
        {
            GamePlayerId = 1,
            TurnNumber = 5,
            Row = 1,
            Column = 0,
            CapturedStones = 1
        }

        ];
        GameReplayService service = new GameReplayService(new GameRulesEngine());
        GameState board = service.Reconstruct(game, moves);
        Assert.HasCount(4, board.PositionHistory);
    }


    [TestMethod]
    public void Reconstruct_InconsistentCaptureCount_RejectsCorruptHistory()
    {
        Game game = CreateGame();
        Move[] moves = [new Move
        {
            GamePlayerId = 1,
            TurnNumber = 1,
            Row = 0,
            Column = 1,
            CapturedStones = 1
        }

        ];
        GameReplayService service = new GameReplayService(new GameRulesEngine());
        Assert.ThrowsExactly<InvalidOperationException>(() => service.Reconstruct(game, moves));
    }


    private static Game CreateGame()
    {
        Game game = new Game
        {
            GameConfiguration = new GameConfiguration
            {
                CaptureGoal = 1
            }
        };
        game.GamePlayers.Add(new GamePlayer { GamePlayerId = 1, StoneColor = "Black" });
        game.GamePlayers.Add(new GamePlayer { GamePlayerId = 2, StoneColor = "White" });
        return game;
    }
}