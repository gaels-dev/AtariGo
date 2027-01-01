using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Data;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Application.Persistence;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed partial class GameplaySchemaTests
{
    [TestMethod]
    public async Task Create_TextColumns_MatchAgreedStorageLimitsAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (string Table, string Column, string Type, int Bytes)[] columns =
        {
            ("dbo.Profiles", "Description", "nvarchar", 400),
            ("dbo.Reports", "Description", "nvarchar", 400),
            ("dbo.GameEvents", "Description", "nvarchar", 400),
            ("dbo.GamePlayers", "GuestName", "nvarchar", 42),
            ("dbo.Rooms", "InvitationCode", "varchar", 10),
            ("dbo.Sessions", "SessionTokenHash", "char", 64),
            ("dbo.AuthenticationCodes", "CodeHash", "char", 64),
            ("dbo.Credentials", "PasswordHash", "varchar", 255),
            ("dbo.Users", "UserName", "nvarchar", 30),
            ("dbo.Users", "Email", "nvarchar", 508),
            ("dbo.Invitations", "RecipientEmail", "nvarchar", 508)
        };
        List<string> actual = new List<string>();

        foreach ((string table, string column, string type, int bytes) in columns)
        {
            string definition = await context.Database.SqlQuery<string>($"""
                SELECT CONCAT(OBJECT_SCHEMA_NAME(object_id), '.', OBJECT_NAME(object_id),
                    '.', name, ':', TYPE_NAME(user_type_id), ':', max_length) AS Value
                FROM sys.columns WHERE object_id = OBJECT_ID({table}) AND name = {column}
                """).SingleAsync();
            actual.Add(definition);
        }

        Assert.AreSequenceEqual(columns.Select(column =>
            $"{column.Table}.{column.Column}:{column.Type}:{column.Bytes}"), actual);
    }

    [TestMethod]
    public async Task Create_CurrentSchema_ExcludesLegacyGameplayColumnsAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();

        int obsolete = await CountLegacyColumnsAsync(context);

        Assert.AreEqual(0, obsolete);
    }

    [TestMethod]
    public async Task CheckDatabaseAsync_CurrentSchema_AcceptsDatabaseAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();

        string? failure = await DatabaseConnectionSettings.CheckDatabaseAsync(
            context, CancellationToken.None);

        Assert.IsNull(failure);
    }

    private static Task<int> CountLegacyColumnsAsync(AtariGoDbContext context)
    {
        return context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sys.columns WHERE object_id IN "
                + "(OBJECT_ID('dbo.Games'), OBJECT_ID('dbo.GameEvents')) AND name IN "
                + "('BoardStateJson', 'ActionRequestJson', 'ActionResultJson', 'ActionId', "
                + "'CurrentTurnGamePlayerId', 'TurnDeadlineUtc')").SingleAsync();
    }
}
