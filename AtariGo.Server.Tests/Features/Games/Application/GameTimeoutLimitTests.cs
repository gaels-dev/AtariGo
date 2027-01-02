using AtariGo.GameLogic.Models;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Tests.Features.Games.Support;

namespace AtariGo.Server.Tests.Features.Games.Application;

[TestClass]
[TestCategory("Integration")]
public sealed class GameTimeoutLimitTests
{
    [TestMethod]
    [DataRow(DatabaseValues.StoneColors.Black, DatabaseValues.GamePlayerResults.Lost)]
    [DataRow(DatabaseValues.StoneColors.White, DatabaseValues.GamePlayerResults.Won)]
    public async Task AdvanceAsync_ThirdExpiration_PersistsPlayerResultAsync(
        string color, string expected)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using GameSessionConnection black = await database.ConnectAsync("Black");
        using GameSessionConnection white = await database.ConnectAsync("White");

        await ExpireUntilFinishedAsync(database, black, white);
        Game game = await database.ReadAsync();

        Assert.AreEqual(expected,
            game.GamePlayers.Single(player => player.StoneColor == color).Result);
    }

    [TestMethod]
    public async Task AdvanceAsync_ThirdExpiration_PersistsEndReasonAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using GameSessionConnection black = await database.ConnectAsync("Black");
        using GameSessionConnection white = await database.ConnectAsync("White");

        await ExpireUntilFinishedAsync(database, black, white);
        Game game = await database.ReadAsync();

        Assert.AreEqual(DatabaseValues.GameEndReasons.TurnTimeoutLimit, game.EndReason);
    }

    [TestMethod]
    [DataRow(DatabaseValues.StoneColors.Black)]
    [DataRow(DatabaseValues.StoneColors.White)]
    public async Task AdvanceAsync_ThirdExpiration_NotifiesBothPlayersAsync(string color)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using GameSessionConnection black = await database.ConnectAsync("Black");
        using GameSessionConnection white = await database.ConnectAsync("White");

        await ExpireUntilFinishedAsync(database, black, white);
        GameSessionConnection receiver = color == DatabaseValues.StoneColors.Black ? black : white;
        GameRuntimeState? received = null;
        while (receiver.Events.TryRead(out GameSessionDelivery? delivery))
        {
            received = delivery.Snapshot?.Progress ?? received;
        }

        Assert.AreEqual(DatabaseValues.GameEndReasons.TurnTimeoutLimit, received?.EndReason);
    }

    private static async Task ExpireUntilFinishedAsync(GameplayTestDatabase database,
        GameSessionConnection black, GameSessionConnection white)
    {
        int maximumTurns = GameRuntimeState.MaximumExpiredTurnsPerPlayer
            * GameSessionRules.PlayerCount;
        Game game = await database.ReadAsync();
        TimeSpan turnDuration = TimeSpan.FromSeconds(game.GameConfiguration.TurnTimeSeconds);
        for (int turn = 0; turn < maximumTurns; turn++)
        {
            GameRuntimeState progress = await database.ReadProgressAsync();
            if (progress.IsTerminal)
            {
                return;
            }
            GameSessionConnection current = progress.Board.CurrentTurn == StoneColor.Black
                ? black : white;
            await database.AcknowledgeTurnAsync(current);
            database.Time.Advance(turnDuration);
            await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        }
    }
}
