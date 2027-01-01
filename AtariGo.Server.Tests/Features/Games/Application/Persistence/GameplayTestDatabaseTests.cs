using System.Data.Common;

using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Features.Games.Application.Persistence;

[TestClass]
[TestCategory("Integration")]
public sealed class GameplayTestDatabaseTests
{

    [TestMethod]
    public async Task CreateContext_AnotherContextHasActiveReader_PreservesExpectedGameGameIdAsync()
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

        Assert.AreEqual(database.GameId, game.GameId);
    }
}
