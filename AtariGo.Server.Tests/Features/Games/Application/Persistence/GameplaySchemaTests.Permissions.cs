using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Data;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Application.Persistence;

public sealed partial class GameplaySchemaTests
{
    private const string RestrictedTestPassword = "IsolatedTestPassword9!";

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task CheckDatabaseAsync_MissingPermissions_RejectsRestrictedAccountAsync(
        bool visibleMetadata)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = await CreateRestrictedLoginAsync(owner);
        try
        {
            await using AtariGoDbContext restricted = await CreateRestrictedContextAsync(
                owner, login, visibleMetadata);

            string? failure = await DatabaseConnectionSettings.CheckDatabaseAsync(
                restricted, CancellationToken.None);

            Assert.AreEqual(DatabaseConnectionSettings.PermissionDeniedFailure, failure);
        }
        finally
        {
            await DropRestrictedLoginAsync(owner, login);
        }
    }

    [TestMethod]
    public async Task GrantPermissions_RestrictedAccount_RepairsDatabaseAccessAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = await CreateRestrictedLoginAsync(owner);
        try
        {
            await using AtariGoDbContext restricted = await CreateRestrictedContextAsync(
                owner, login, false);

            await GrantDatabasePermissionsAsync(owner, login);
            string? failure = await DatabaseConnectionSettings.CheckDatabaseAsync(
                restricted, CancellationToken.None);

            Assert.IsNull(failure);
        }
        finally
        {
            await DropRestrictedLoginAsync(owner, login);
        }
    }

    private static async Task<string> CreateRestrictedLoginAsync(AtariGoDbContext owner)
    {
        string login = "AtariGoProbe_" + Guid.NewGuid().ToString("N");
        await ExecuteLoginSqlAsync(owner,
            "CREATE LOGIN {login} "
                + $"WITH PASSWORD = '{RestrictedTestPassword}', CHECK_POLICY = OFF;", login);
        return login;
    }

    private static Task<int> DropRestrictedLoginAsync(AtariGoDbContext owner, string login)
    {
        SqlConnection.ClearAllPools();
        return ExecuteLoginSqlAsync(owner,
            "DROP USER IF EXISTS {login}; DROP LOGIN {login};", login);
    }

    private static async Task GrantDatabasePermissionsAsync(AtariGoDbContext owner, string login)
    {
        string grant = await ReadDatabaseScriptAsync("Grant-ServerDatabaseReadPermissions.sql");
        await owner.Database.ExecuteSqlRawAsync(grant.Replace(
            "DECLARE @ServerUser SYSNAME = N'REPLACE_WITH_SERVER_DATABASE_USER';",
            "DECLARE @ServerUser SYSNAME = @TestUser;"), new SqlParameter("@TestUser", login));
    }

    private static async Task<AtariGoDbContext> CreateRestrictedContextAsync(
        AtariGoDbContext owner, string login, bool visibleMetadata)
    {
        await ExecuteLoginSqlAsync(owner,
            "CREATE USER {login} FOR LOGIN {login}; "
                + "DECLARE @Sql nvarchar(max); "
                + "SELECT @Sql = STRING_AGG(CONVERT(nvarchar(max), "
                + "N'GRANT SELECT ON OBJECT::dbo.' + QUOTENAME(name) + N' TO {login};'), "
                + "NCHAR(10)) FROM sys.tables "
                + "WHERE name NOT IN ('Invitations', 'UserPreferences'); "
                + "EXEC sys.sp_executesql @Sql;", login);
        if (visibleMetadata)
        {
            await ExecuteLoginSqlAsync(owner, "GRANT VIEW DEFINITION TO {login}", login);
        }
        SqlConnectionStringBuilder settings = new SqlConnectionStringBuilder(
            owner.Database.GetConnectionString())
        {
            IntegratedSecurity = false, UserID = login, Password = RestrictedTestPassword
        };
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>()
            .UseSqlServer(settings.ConnectionString).Options;
        return new AtariGoDbContext(options);
    }

    private static Task<int> ExecuteLoginSqlAsync(
        AtariGoDbContext context, string sql, string login)
    {
        using var identifiers = new SqlCommandBuilder();
        return context.Database.ExecuteSqlRawAsync(
            sql.Replace("{login}", identifiers.QuoteIdentifier(login)));
    }

    private static Task<string> ReadDatabaseScriptAsync(string name)
    {
        return File.ReadAllTextAsync(Path.Combine(
            AppContext.BaseDirectory, "DatabaseScripts", name));
    }
}
