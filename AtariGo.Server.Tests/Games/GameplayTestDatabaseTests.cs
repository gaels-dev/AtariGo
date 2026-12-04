using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using AtariGo.Server.Application.Games;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Games;
[TestClass]
[TestCategory("Integration")]
public sealed class GameplayTestDatabaseTests
{
    [TestMethod]
    public async Task CreateContext_AnotherContextHasActiveReader_AcceptsHasGameAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext first = database.CreateContext();
        await first.Database.OpenConnectionAsync();
        await using DbCommand command = first.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT \"GameId\" FROM \"Games\"";
        await using DbDataReader activeReader = await command.ExecuteReaderAsync();
        bool hasGame = await activeReader.ReadAsync();
        await using AtariGoDbContext reader = database.CreateContext();
        Game game = await reader.Games.AsNoTracking().SingleAsync(
            candidate => candidate.GameId == database.GameId);
        Assert.IsTrue(hasGame);
    }


    [TestMethod]
    [DataRow("MatchesGameGameId")]
    [DataRow("MatchesGameState")]
    public async Task CreateContext_AnotherContextHasActiveReader_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext first = database.CreateContext();
        await first.Database.OpenConnectionAsync();
        await using DbCommand command = first.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT \"GameId\" FROM \"Games\"";
        await using DbDataReader activeReader = await command.ExecuteReaderAsync();
        bool hasGame = await activeReader.ReadAsync();
        await using AtariGoDbContext reader = database.CreateContext();
        Game game = await reader.Games.AsNoTracking().SingleAsync(
            candidate => candidate.GameId == database.GameId);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesGameGameId" => ((object? )(database.GameId), (object? )(game.GameId)),
            "MatchesGameState" => ((object? )(GameRuntimeState.Waiting), (object? )(game.State)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }
}