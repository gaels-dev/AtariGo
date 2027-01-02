using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Data;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Application.Persistence;

public sealed partial class GameplaySchemaTests
{
    private const int LegacyAvatarId = 5;
    private const string LegacyProfileName = "SchemaOwner";

    [TestMethod]
    public async Task Create_CurrentSchema_ExcludesUnusedObjectsAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();

        int obsolete = await CountUnusedObjectsAsync(context);

        Assert.AreEqual(0, obsolete);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    public async Task RemoveUnusedObjects_LegacySchema_RemovesObsoleteDataAsync(int executions)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await AddLegacyDataAsync(context);
        string cleanup = await ReadDatabaseScriptAsync("Remove-UnusedDatabaseObjects.sql");

        for (int execution = 0; execution < executions; execution++)
        {
            await context.Database.ExecuteSqlRawAsync(cleanup);
        }
        int obsolete = await CountUnusedObjectsAsync(context);

        Assert.AreEqual(0, obsolete);
    }

    [TestMethod]
    public async Task RemoveUnusedObjects_LegacyProfile_PreservesAvatarAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await AddLegacyDataAsync(context);
        string cleanup = await ReadDatabaseScriptAsync("Remove-UnusedDatabaseObjects.sql");

        await context.Database.ExecuteSqlRawAsync(cleanup);
        int avatarId = await context.Profiles.Where(profile =>
            profile.User.UserName == LegacyProfileName).Select(profile => profile.AvatarId)
            .SingleAsync();

        Assert.AreEqual(LegacyAvatarId, avatarId);
    }

    [TestMethod]
    public async Task RemoveUnusedObjects_DependentView_RejectsCleanupAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await AddLegacyDataAsync(context);
        await context.Database.ExecuteSqlRawAsync(
            "CREATE VIEW dbo.ProfileDescriptionUsage AS SELECT Description FROM dbo.Profiles;");
        string cleanup = await ReadDatabaseScriptAsync("Remove-UnusedDatabaseObjects.sql");

        await Assert.ThrowsExactlyAsync<SqlException>(() =>
            context.Database.ExecuteSqlRawAsync(cleanup));
    }

    [TestMethod]
    public async Task AlignInstalledDatabase_CurrentSchema_PreservesStartupAccessAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        string alignment = await ReadDatabaseScriptAsync("Align-InstalledDatabase.sql");

        await context.Database.ExecuteSqlRawAsync(alignment);
        string? failure = await DatabaseConnectionSettings.CheckDatabaseAsync(
            context, CancellationToken.None);

        Assert.IsNull(failure);
    }

    [TestMethod]
    [DataRow("Create-ServerDatabaseUser.sql")]
    [DataRow("Update-ServerDatabaseUser.sql")]
    public async Task ConfigureUser_ExistingLogin_GrantsRuntimeWriteAccessAsync(string scriptName)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = await CreateRestrictedLoginAsync(owner);
        try
        {
            await using AtariGoDbContext restricted = await CreateRestrictedContextAsync(
                owner, login, false);

            await ConfigureRuntimeUserAsync(owner, login, scriptName);
            int affected = await restricted.Database.ExecuteSqlRawAsync(
                "INSERT INTO dbo.Users (UserName, Email) "
                    + "VALUES (N'PermissionUser', N'permissions@example.test');");

            Assert.AreEqual(1, affected);
        }
        finally
        {
            await DropRestrictedLoginAsync(owner, login);
        }
    }

    private static async Task AddLegacyDataAsync(AtariGoDbContext context)
    {
        string legacy = await ReadDatabaseScriptAsync("Legacy-UnusedData.sql");
        await context.Database.ExecuteSqlRawAsync(legacy);
    }

    private static Task<int> CountUnusedObjectsAsync(AtariGoDbContext context)
    {
        return context.Database.SqlQueryRaw<int>(
            "SELECT (SELECT COUNT(*) FROM sys.tables WHERE schema_id = SCHEMA_ID('dbo') "
                + "AND name IN ('UserPreferences', 'Invitations')) "
                + "+ (SELECT COUNT(*) FROM sys.columns WHERE object_id = "
                + "OBJECT_ID('dbo.Profiles') AND name = 'Description') AS Value").SingleAsync();
    }

    private static async Task ConfigureRuntimeUserAsync(AtariGoDbContext context, string login,
        string scriptName)
    {
        string script = await ReadDatabaseScriptAsync(scriptName);
        script = script.Replace(
            "DECLARE @ServerUser SYSNAME = N'REPLACE_WITH_SERVER_DATABASE_USER';",
            "DECLARE @ServerUser SYSNAME = @TestUser;")
            .Replace("DECLARE @ServerUser SYSNAME = N'AtariGoApp';",
                "DECLARE @ServerUser SYSNAME = @TestUser;")
            .Replace("DECLARE @ServerLogin SYSNAME = N'AtariGoApp';",
                "DECLARE @ServerLogin SYSNAME = @TestUser;");
        await context.Database.ExecuteSqlRawAsync(script,
            new SqlParameter("@TestUser", login));
    }
}
