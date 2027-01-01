using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.GameLogic.Models;
using AtariGo.GameLogic.Rules;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Persistence;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Features.Games.Application.Persistence;

[TestClass]
[TestCategory("Integration")]
public sealed class GameRelationalPersistenceTests
{

    [TestMethod]
    public async Task ReadAsync_CompletedCapture_PreservesReplayedBoardBoardSequenceAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        await PlayAsync(database, black, new BoardPosition(0, 1));
        await PlayAsync(database, white, new BoardPosition(0, 0));
        await PlayAsync(database, black, new BoardPosition(1, 0));
        GameRuntimeState live = await database.ReadProgressAsync();
        await using AtariGoDbContext context = database.CreateContext();
        GamePersistenceService store = CreateFreshStore(database, context);
        Game game = await store.LoadAsync(database.GameId, CancellationToken.None);
        GameRuntimeState replayed = await store.ReadAsync(game, CancellationToken.None);

        Assert.AreSequenceEqual(live.Board.Board, replayed.Board.Board);
    }

    [TestMethod]
    public async Task CloseInterruptedGamesAsync_Restart_ReturnsServerRestartGameEndReasonAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        await PlayAsync(database, black, new BoardPosition(0, 1));
        await using AtariGoDbContext context = database.CreateContext();
        GamePersistenceService store = CreateFreshStore(database, context);
        await store.CloseInterruptedGamesAsync(CancellationToken.None);
        await store.CloseInterruptedGamesAsync(CancellationToken.None);
        Game game = await store.LoadAsync(database.GameId, CancellationToken.None);
        GameRuntimeState replayed = await store.ReadAsync(game, CancellationToken.None);

        Assert.AreEqual("ServerRestart", game.EndReason);
        foreach (GamePlayer player in game.GamePlayers)
        {
        }
    }

    [TestMethod]
    public async Task CloseInterruptedGamesAsync_ActiveRuntime_ReturnsWaitingGameStateAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        GamePersistenceService store = new GamePersistenceService(context, database.Time,
            database.Registry, new GameReplayService(new GameRulesEngine()),
                NullLogger<GamePersistenceService>.Instance);
        await store.CloseInterruptedGamesAsync(CancellationToken.None);
        Game game = await store.LoadAsync(database.GameId, CancellationToken.None);

        Assert.AreEqual(GameRuntimeState.Waiting, game.State);
    }

    private static GamePersistenceService CreateFreshStore(GameplayTestDatabase database,
        AtariGoDbContext context)
    {
        return new GamePersistenceService(context, database.Time,
            new GameSessionRegistry(database.Time,
                database.Services.GetRequiredService<GameOperationGate>()),
            new GameReplayService(new GameRulesEngine()),
            NullLogger<GamePersistenceService>.Instance);
    }

    private static async Task PlayAsync(GameplayTestDatabase database,
        GameSessionConnection connection, BoardPosition position)
    {
        await database.AcknowledgeTurnAsync(connection);
        GameActionCommand command = await database.CreateMoveAsync(position);
        await database.Coordinator.ProcessAsync(connection, command, CancellationToken.None);
    }
}
