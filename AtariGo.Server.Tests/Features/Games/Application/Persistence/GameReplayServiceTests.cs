using AtariGo.GameLogic.Models;
using AtariGo.GameLogic.Rules;
using AtariGo.Server.Features.Games.Application.Persistence;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Features.Games.Application.Persistence;

[TestClass]
[TestCategory("Unit")]
public sealed class GameReplayServiceTests
{

    [TestMethod]
    public void Reconstruct_EmptyHistory_ReturnsInitialBoard()
    {
        GameReplayService service = new GameReplayService(new GameRulesEngine());

        GameState state = service.Reconstruct(CreateGame(), Array.Empty<Move>());

        Assert.AreSequenceEqual(new GameState().Board, state.Board);
    }

    [TestMethod]
    public void Reconstruct_SkippedTurns_ReturnsBlackBoardWinner()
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

        Assert.AreEqual(StoneColor.Black, board.Winner);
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
        Game game = new Game { GameConfiguration = new GameConfiguration { CaptureGoal = 1 } };
        game.GamePlayers.Add(new GamePlayer { GamePlayerId = 1, StoneColor = "Black" });
        game.GamePlayers.Add(new GamePlayer { GamePlayerId = 2, StoneColor = "White" });
        return game;
    }
}
