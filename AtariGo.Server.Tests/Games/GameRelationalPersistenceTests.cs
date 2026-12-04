using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using AtariGo.GameLogic.Models;
using AtariGo.GameLogic.Rules;
using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Games.Persistence;
using AtariGo.Server.Application.Games.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Games;
[TestClass]
[TestCategory("Integration")]
public sealed class GameRelationalPersistenceTests
{
    [TestMethod]
    public async Task ReadAsync_CompletedCapture_MatchesReplayedBoardBoardAsync()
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
        CollectionAssert.AreEqual(live.Board.Board, replayed.Board.Board);
        _ = await context.Moves.CountAsync();
    }


    [TestMethod]
    [DataRow("MatchesReplayedBoardBoard")]
    [DataRow("MatchesReplayedBoardBlackCaptures")]
    [DataRow("MatchesReplayedBoardWinner")]
    [DataRow("MatchesReplayedStatus")]
    [DataRow("MatchesContextMovesCountAsync")]
    public async Task ReadAsync_CompletedCapture_MatchesExpectedValues2Async(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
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
        observations["MatchesReplayedBoardBoard"] = (
            (object? )(StoneColor.Empty),
            (object? )(replayed.Board.Board[0]));
        observations["MatchesReplayedBoardBlackCaptures"] = (
            (object? )(1),
            (object? )(replayed.Board.BlackCaptures));
        observations["MatchesReplayedBoardWinner"] = (
            (object? )(StoneColor.Black),
            (object? )(replayed.Board.Winner));
        observations["MatchesReplayedStatus"] = (
            (object? )(GameRuntimeState.Completed),
            (object? )(replayed.Status));
        observations["MatchesContextMovesCountAsync"] = (
            (object? )(3),
            (object? )(await context.Moves.CountAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesGameState")]
    [DataRow("MatchesGameEndReason")]
    [DataRow("MatchesReplayedBoardWinner")]
    [DataRow("MatchesReplayedBoardBoard")]
    [DataRow("MatchesContextMovesCountAsync")]
    [DataRow("MatchesEntryEntryEventTypeGameFinished")]
    public async Task CloseInterruptedGamesAsync_Restart_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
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
        observations["MatchesGameState"] = (
            (object? )(GameRuntimeState.Cancelled),
            (object? )(game.State));
        observations["MatchesGameEndReason"] = (
            (object? )("ServerRestart"),
            (object? )(game.EndReason));
        foreach (GamePlayer player in game.GamePlayers)
        {
        }

        observations["MatchesReplayedBoardWinner"] = (
            (object? )(StoneColor.Empty),
            (object? )(replayed.Board.Winner));
        observations["MatchesReplayedBoardBoard"] = (
            (object? )(StoneColor.Black),
            (object? )(replayed.Board.Board[1]));
        observations["MatchesContextMovesCountAsync"] = (
            (object? )(1),
            (object? )(await context.Moves.CountAsync()));
        observations["MatchesEntryEntryEventTypeGameFinished"] = (
            (object? )(1),
            (object? )(await context.GameEvents.CountAsync(
                entry => entry.EventType == "GameFinished")));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task CloseInterruptedGamesAsync_Restart_HasGameFinishedAtAsync()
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
        Assert.IsNotNull(game.FinishedAt);
        foreach (GamePlayer player in game.GamePlayers)
        {
        }

        _ = await context.Moves.CountAsync();
        _ = await context.GameEvents.CountAsync(entry => entry.EventType == "GameFinished");
    }


    [TestMethod]
    public async Task CloseInterruptedGamesAsync_Restart_MatchesPlayerResult3Async()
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
        foreach (GamePlayer player in game.GamePlayers)
        {
            Assert.AreEqual("Abandoned", player.Result);
        }

        _ = await context.Moves.CountAsync();
        _ = await context.GameEvents.CountAsync(entry => entry.EventType == "GameFinished");
    }


    [TestMethod]
    public async Task CloseInterruptedGamesAsync_ActiveRuntime_MatchesGameStateAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        GamePersistenceService store = new GamePersistenceService(
            context,
            database.Time,
            database.Registry,
            new GameReplayService(new GameRulesEngine()),
            NullLogger<GamePersistenceService>.Instance);
        await store.CloseInterruptedGamesAsync(CancellationToken.None);
        Game game = await store.LoadAsync(database.GameId, CancellationToken.None);
        Assert.AreEqual(GameRuntimeState.Waiting, game.State);
    }


    [TestMethod]
    public async Task CloseInterruptedGamesAsync_ActiveRuntime_OmitsGameFinishedAtAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        GamePersistenceService store = new GamePersistenceService(
            context,
            database.Time,
            database.Registry,
            new GameReplayService(new GameRulesEngine()),
            NullLogger<GamePersistenceService>.Instance);
        await store.CloseInterruptedGamesAsync(CancellationToken.None);
        Game game = await store.LoadAsync(database.GameId, CancellationToken.None);
        Assert.IsNull(game.FinishedAt);
    }


    private static GamePersistenceService CreateFreshStore(
        GameplayTestDatabase database,
        AtariGoDbContext context)
    {
        return new GamePersistenceService(
            context,
            database.Time,
            new GameSessionRegistry(
                database.Time,
                database.Services.GetRequiredService<GameOperationGate>()),
            new GameReplayService(new GameRulesEngine()),
            NullLogger<GamePersistenceService>.Instance);
    }


    private static async Task PlayAsync(
        GameplayTestDatabase database,
        GameSessionConnection connection,
        BoardPosition position)
    {
        await database.AcknowledgeTurnAsync(connection);
        GameActionCommand command = await database.CreateMoveAsync(position);
        await database.Coordinator.ProcessAsync(connection, command, CancellationToken.None);
    }
}