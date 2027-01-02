using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Data;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Application.Persistence;

public sealed partial class GameplaySchemaTests
{
    [TestMethod]
    public async Task Create_CurrentSchema_ExcludesUnusedColumnsAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();

        int obsolete = await CountUnusedColumnsAsync(context);

        Assert.AreEqual(0, obsolete);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    public async Task RemoveUnusedColumns_LegacySchema_RemovesColumnsAsync(int executions)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await AddUnusedColumnsAsync(context);
        string cleanup = await ReadDatabaseScriptAsync("Remove-UnusedDatabaseColumns.sql");

        for (int execution = 0; execution < executions; execution++)
        {
            await context.Database.ExecuteSqlRawAsync(cleanup);
        }
        int obsolete = await CountUnusedColumnsAsync(context);

        Assert.AreEqual(0, obsolete);
    }

    [TestMethod]
    public async Task RemoveUnusedColumns_PendingRequest_PreservesRequestAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await AddUnusedColumnsAsync(context);
        await context.Database.ExecuteSqlRawAsync("""
            INSERT INTO dbo.Users (UserName, Email)
            VALUES (N'ColumnOwner', N'column-owner@example.test');
            DECLARE @RequesterId INT = CONVERT(INT, SCOPE_IDENTITY());
            INSERT INTO dbo.Users (UserName, Email)
            VALUES (N'ColumnFriend', N'column-friend@example.test');
            DECLARE @RecipientId INT = CONVERT(INT, SCOPE_IDENTITY());
            INSERT INTO dbo.FriendRequests (RequesterId, RecipientId)
            VALUES (@RequesterId, @RecipientId);
            """);
        string cleanup = await ReadDatabaseScriptAsync("Remove-UnusedDatabaseColumns.sql");

        await context.Database.ExecuteSqlRawAsync(cleanup);
        string requesterName = await context.FriendRequests.Select(request =>
            request.Requester.UserName).SingleAsync();

        Assert.AreEqual("ColumnOwner", requesterName);
    }

    [TestMethod]
    public async Task RemoveUnusedColumns_DependentView_RejectsCleanupAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await AddUnusedColumnsAsync(context);
        await context.Database.ExecuteSqlRawAsync(
            "CREATE VIEW dbo.RoomExpiryUsage AS SELECT ExpiresAt FROM dbo.Rooms;");
        string cleanup = await ReadDatabaseScriptAsync("Remove-UnusedDatabaseColumns.sql");

        await Assert.ThrowsExactlyAsync<SqlException>(() =>
            context.Database.ExecuteSqlRawAsync(cleanup));
    }

    private static async Task AddUnusedColumnsAsync(AtariGoDbContext context)
    {
        string legacy = await ReadDatabaseScriptAsync("Legacy-UnusedColumns.sql");
        await context.Database.ExecuteSqlRawAsync(legacy);
    }

    private static Task<int> CountUnusedColumnsAsync(AtariGoDbContext context)
    {
        return context.Database.SqlQueryRaw<int>("""
            SELECT COUNT(*) AS Value FROM sys.columns AS columnInfo
            JOIN (VALUES
                ('FriendRequests', 'RespondedAt'), ('GamePlayers', 'LeftAt'),
                ('Rooms', 'ExpiresAt'), ('GameEvents', 'GamePlayerId'))
                AS obsolete(TableName, ColumnName)
                ON columnInfo.object_id = OBJECT_ID('dbo.' + obsolete.TableName)
                    AND columnInfo.name = obsolete.ColumnName
            """).SingleAsync();
    }
}
