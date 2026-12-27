using System.Diagnostics;

using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Server.Tests.Support;
using AtariGo.Contracts;
using AtariGo.Contracts.Validation;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Data;
using AtariGo.Server.Infrastructure.Security;

using Credential = AtariGo.Server.Data.Entities.Credential;
using User = AtariGo.Server.Data.Entities.User;

namespace AtariGo.Server.Tests.Features.Games.Application.Persistence;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed class GameplaySchemaTests
{
    [TestMethod]
    public async Task Runtime_DatabaseRemoved_ReturnsControlledFailureWithoutStoppingAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        string sessionToken = await SeedRuntimeProfileAsync(database);
        (Process server, Uri address, List<string> _) =
            await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await database.DisposeAsync();
                await AssertRuntimeDatabaseRejectedAsync(channel, sessionToken);
                await AssertRuntimeStreamsRejectedAsync(channel);
                Assert.IsFalse(server.HasExited);
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }
                await server.WaitForExitAsync();
            }
            string log = await output;
            Assert.IsTrue(log.Contains("Database operation failed", StringComparison.Ordinal));
            Assert.IsFalse(log.Contains(sessionToken, StringComparison.Ordinal));
        }
    }

    [TestMethod]
    public async Task Runtime_PermissionsRemoved_RejectsAndRecoversAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = "AtariGoRuntime_" + Guid.NewGuid().ToString("N");
        await ExecuteLoginSqlAsync(owner, "CREATE LOGIN {login} "
            + "WITH PASSWORD = 'IsolatedTestPassword9!', CHECK_POLICY = OFF; "
            + "CREATE USER {login} FOR LOGIN {login}; "
            + "ALTER ROLE db_datareader ADD MEMBER {login}; "
            + "ALTER ROLE db_datawriter ADD MEMBER {login};", login);
        try
        {
            await AssertRuntimePermissionRecoveryAsync(database, login);
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteLoginSqlAsync(owner,
                "DROP USER IF EXISTS {login}; DROP LOGIN {login};", login);
        }
    }

    [TestMethod]
    [DataRow("EXEC sp_rename 'dbo.Profiles', 'UnavailableProfiles'",
        "EXEC sp_rename 'dbo.UnavailableProfiles', 'Profiles'", 208)]
    [DataRow("ALTER TABLE dbo.Profiles DROP CONSTRAINT CK_Profiles_AvatarId; "
        + "ALTER TABLE dbo.Profiles DROP CONSTRAINT DF_Profiles_AvatarId; "
        + "EXEC sp_rename 'dbo.Profiles.AvatarId', 'UnavailableAvatar', 'COLUMN'",
        "EXEC sp_rename 'dbo.Profiles.UnavailableAvatar', 'AvatarId', 'COLUMN'; "
        + "ALTER TABLE dbo.Profiles ADD CONSTRAINT CK_Profiles_AvatarId "
        + "CHECK (AvatarId BETWEEN 1 AND 20); "
        + "ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR AvatarId",
        207)]
    public async Task Runtime_SchemaChanges_RejectsSafelyAndRecoversAsync(
        string breakSql, string repairSql, int sqlError)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        string sessionToken = await SeedRuntimeProfileAsync(database);
        await using AtariGoDbContext context = database.CreateContext();
        (Process server, Uri address, List<string> _) =
            await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await context.Database.ExecuteSqlRawAsync(breakSql);
                await AssertRuntimeDatabaseRejectedAsync(channel, sessionToken);
                foreach (string statement in repairSql.Split(';',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    await context.Database.ExecuteSqlRawAsync(statement);
                }
                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                await AssertRuntimeProfileRecoveredAsync(channel, sessionToken);
                Assert.AreEqual(0, recovered.Entries.Count);
                Assert.AreEqual(1, await context.Users.CountAsync());
                Assert.IsFalse(server.HasExited);
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }
                await server.WaitForExitAsync();
            }
            string log = await output;
            Assert.IsTrue(log.Contains("Database operation failed", StringComparison.Ordinal));
            Assert.IsTrue(log.Contains("A required table or column is missing",
                StringComparison.Ordinal));
            Assert.IsTrue(log.Contains("SQL error: " + sqlError, StringComparison.Ordinal));
            Assert.IsTrue(log.Contains(sqlError == 208 ? "Profiles" : "AvatarId",
                StringComparison.Ordinal));
            Assert.IsFalse(log.Contains(sessionToken, StringComparison.Ordinal));
        }
    }

    [TestMethod]
    [DataRow("WAITFOR DELAY '00:00:04'", "exceeded its time limit")]
    [DataRow("THROW 51000, 'PRIVATE_RUNTIME_VALUE', 1", "database read or write failed")]
    public async Task Runtime_SqlFailure_ExplainsCauseWithoutSubmittedValuesAsync(
        string sql, string expectedCause)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync(false);
        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 1 };
        SqlException failure = await Assert.ThrowsAsync<SqlException>(
            () => command.ExecuteNonQueryAsync());
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        DatabaseConnectionSettings.ReportOperationFailure(failure,
            factory.CreateLogger("Runtime"), "Read leaderboard");
        string message = logs.Entries.Single().Message;
        Assert.IsTrue(message.Contains(expectedCause, StringComparison.Ordinal));
        Assert.IsTrue(message.Contains("Read leaderboard", StringComparison.Ordinal));
        Assert.IsTrue(message.Contains("SQL error: " + failure.Number, StringComparison.Ordinal));
        Assert.IsFalse(message.Contains("PRIVATE_RUNTIME_VALUE", StringComparison.Ordinal));
        Assert.IsNull(logs.Entries.Single().Exception);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task CheckDatabaseAsync_RestrictedAccount_DistinguishesPermissionsAsync(
        bool visibleMetadata)
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = "AtariGoProbe_" + Guid.NewGuid().ToString("N");
        await ExecuteLoginSqlAsync(owner, "CREATE LOGIN {login} "
            + "WITH PASSWORD = 'IsolatedTestPassword9!', CHECK_POLICY = OFF;", login);
        try
        {
            await ExecuteLoginSqlAsync(owner, "CREATE USER {login} FOR LOGIN {login}; "
                + "DECLARE @Sql nvarchar(max); SELECT @Sql = STRING_AGG(CONVERT(nvarchar(max), "
                + "N'GRANT SELECT ON OBJECT::dbo.' + QUOTENAME(name) + N' TO {login};'), "
                + "NCHAR(10)) FROM sys.tables "
                + "WHERE name NOT IN ('Invitations', 'UserPreferences'); "
                + "EXEC sys.sp_executesql @Sql;", login);
            if (visibleMetadata)
            {
                await ExecuteLoginSqlAsync(owner, "GRANT VIEW DEFINITION TO {login}", login);
            }
            var settings = new SqlConnectionStringBuilder(database.ConnectionString)
            {
                IntegratedSecurity = false, UserID = login, Password = "IsolatedTestPassword9!"
            };
            var options = new DbContextOptionsBuilder<AtariGoDbContext>()
                .UseSqlServer(settings.ConnectionString);
            await using var restricted = new AtariGoDbContext(options.Options);

            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);

            // Act
            string? failure = await DatabaseConnectionSettings.CheckDatabaseAsync(restricted,
                CancellationToken.None, factory.CreateLogger("Startup"));
            Assert.IsTrue(logs.Entries.Single().Message.Contains(
                "lacks a required database permission", StringComparison.Ordinal));
            string grant = await ReadDatabaseScriptAsync("Grant-ServerDatabaseReadPermissions.sql");
            await owner.Database.ExecuteSqlRawAsync(grant.Replace(
                "DECLARE @ServerUser SYSNAME = N'REPLACE_WITH_SERVER_DATABASE_USER';",
                "DECLARE @ServerUser SYSNAME = @TestUser;"), new SqlParameter("@TestUser", login));
            string? repaired = await DatabaseConnectionSettings.CheckDatabaseAsync(restricted,
                CancellationToken.None);

            // Assert
            Assert.AreEqual(DatabaseConnectionSettings.PermissionDeniedFailure, failure);
            Assert.IsNull(repaired);
            Assert.AreEqual(0, await owner.Users.CountAsync());
            await ExecuteLoginSqlAsync(owner,
                "DENY SELECT ON OBJECT::dbo.Profiles (Description) TO {login};", login);
            Assert.AreEqual(DatabaseConnectionSettings.PermissionDeniedFailure,
                await DatabaseConnectionSettings.CheckDatabaseAsync(restricted,
                    CancellationToken.None));
            await ExecuteLoginSqlAsync(owner,
                "REVOKE SELECT ON OBJECT::dbo.Invitations FROM {login}; "
                + "CREATE ROLE DeniedReader; ALTER ROLE DeniedReader ADD MEMBER {login}; "
                + "DENY SELECT ON OBJECT::dbo.UserPreferences TO DeniedReader;", login);
            SqlException deniedGrant = await Assert.ThrowsAsync<SqlException>(() =>
                owner.Database.ExecuteSqlRawAsync(grant.Replace(
                    "DECLARE @ServerUser SYSNAME = N'REPLACE_WITH_SERVER_DATABASE_USER';",
                    "DECLARE @ServerUser SYSNAME = @TestUser;"),
                    new SqlParameter("@TestUser", login)));
            Assert.AreEqual(51000, deniedGrant.Number);
            Assert.AreEqual(0, await owner.Database.SqlQuery<int>($"""
                SELECT COUNT(*) AS Value FROM sys.database_permissions
                WHERE grantee_principal_id = DATABASE_PRINCIPAL_ID({login})
                    AND major_id = OBJECT_ID('dbo.Invitations')
                    AND permission_name = 'SELECT' AND state = 'G'
                """).SingleAsync());
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteLoginSqlAsync(owner,
                "DROP USER IF EXISTS {login}; DROP LOGIN {login};", login);
        }
    }

    [TestMethod]
    public async Task Cleanup_LegacyColumns_RemovesDependenciesAndPreservesRowsAsync()
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            INSERT INTO dbo.GameConfigurations (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
            VALUES (1, 0, 30);
            INSERT INTO dbo.Games (GameConfigurationId, GameType, State)
            VALUES (SCOPE_IDENTITY(), 'Public', 'Waiting');
            INSERT INTO dbo.GameEvents (GameId, EventType, Description)
            VALUES (SCOPE_IDENTITY(), 'GameStarted', N'Preserved event');
            ALTER TABLE dbo.Games ADD BoardStateJson nvarchar(max) NULL,
                CurrentTurnGamePlayerId bigint NULL, TurnDeadlineUtc datetime2(3) NULL;
            ALTER TABLE dbo.GameEvents ADD ActionId varchar(64) NULL,
                ActionRequestJson nvarchar(max) NULL, ActionResultJson nvarchar(max) NULL;
            """);
        await context.Database.ExecuteSqlRawAsync("""
            ALTER TABLE dbo.Games ADD CONSTRAINT CK_Test_Board CHECK
                (BoardStateJson IS NULL OR ISJSON(BoardStateJson) = 1);
            ALTER TABLE dbo.Games ADD CONSTRAINT CK_Test_Deadline CHECK
                ((BoardStateJson IS NULL AND TurnDeadlineUtc IS NULL)
                OR (BoardStateJson IS NOT NULL AND TurnDeadlineUtc IS NOT NULL));
            ALTER TABLE dbo.Games ADD CONSTRAINT FK_Test_Turn FOREIGN KEY
                (CurrentTurnGamePlayerId) REFERENCES dbo.GamePlayers(GamePlayerId);
            ALTER TABLE dbo.GameEvents ADD CONSTRAINT DF_Test_Action DEFAULT NULL FOR ActionId;
            ALTER TABLE dbo.GameEvents ADD CONSTRAINT CK_Test_Action CHECK
                (ActionId IS NULL OR
                    (ActionRequestJson IS NOT NULL AND ActionResultJson IS NOT NULL));
            CREATE INDEX IX_Test_Deadline ON dbo.Games(State, TurnDeadlineUtc);
            CREATE UNIQUE INDEX UX_Test_Action ON dbo.GameEvents(GameId, GamePlayerId, ActionId)
                WHERE ActionId IS NOT NULL;
            CREATE INDEX IX_Test_Filter ON dbo.GameEvents(EventType) WHERE ActionId IS NOT NULL;
            """);
        string script = await ReadDatabaseScriptAsync("Remove-LegacyGameplayColumns.sql");

        // Act
        await context.Database.ExecuteSqlRawAsync(script);
        await context.Database.ExecuteSqlRawAsync(script);

        // Assert
        Assert.AreEqual(0, await CountLegacyColumnsAsync(context));
        Assert.AreEqual(1, await context.Games.CountAsync());
        Assert.AreEqual("Preserved event", await context.GameEvents.Select(
            gameEvent => gameEvent.Description).SingleAsync());
        Assert.IsNull(await DatabaseConnectionSettings.CheckDatabaseAsync(context,
            CancellationToken.None));
    }

    [TestMethod]
    public async Task Cleanup_UnexpectedDependency_RollsBackWithoutRemovingColumnsAsync()
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "ALTER TABLE dbo.Games ADD BoardStateJson nvarchar(max) NULL;");
        await context.Database.ExecuteSqlRawAsync(
            "CREATE VIEW dbo.LegacyBoard AS SELECT BoardStateJson FROM dbo.Games;");
        string script = await ReadDatabaseScriptAsync("Remove-LegacyGameplayColumns.sql");

        // Act
        SqlException failure = await Assert.ThrowsAsync<SqlException>(
            () => context.Database.ExecuteSqlRawAsync(script));

        // Assert
        Assert.AreEqual(51000, failure.Number);
        Assert.AreEqual(1, await CountLegacyColumnsAsync(context));
    }

    [TestMethod]
    public async Task Cleanup_UnexpectedKey_RollsBackPreviouslyRemovedDependenciesAsync()
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "ALTER TABLE dbo.GameEvents ADD ActionId varchar(64) NULL;");
        await context.Database.ExecuteSqlRawAsync("""
            ALTER TABLE dbo.GameEvents ADD CONSTRAINT UQ_Test_Action UNIQUE (ActionId);
            ALTER TABLE dbo.GameEvents ADD CONSTRAINT DF_Test_Action DEFAULT NULL FOR ActionId;
            CREATE INDEX IX_Test_Action ON dbo.GameEvents(ActionId);
            """);
        string script = await ReadDatabaseScriptAsync("Remove-LegacyGameplayColumns.sql");

        // Act
        await Assert.ThrowsAsync<SqlException>(() => context.Database.ExecuteSqlRawAsync(script));

        // Assert
        Assert.AreEqual(1, await CountLegacyColumnsAsync(context));
        Assert.AreEqual(1, await context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sys.default_constraints "
                + "WHERE name = 'DF_Test_Action'").SingleAsync());
        Assert.AreEqual(1, await context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sys.indexes "
                + "WHERE name = 'IX_Test_Action'").SingleAsync());
    }

    [TestMethod]
    [DataRow("healthy")]
    [DataRow("blank")]
    [DataRow("missing")]
    [DataRow("recovery")]
    public async Task ServerStartup_EmptyDatabase_HandlesReadinessOverGrpcAsync(string scenario)
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync(
            scenario is "healthy" or "recovery");
        string connection = scenario == "missing"
            ? new SqlConnectionStringBuilder(database.ConnectionString)
            {
                InitialCatalog = "AtariGoMissing_" + Guid.NewGuid().ToString("N")
            }.ConnectionString : database.ConnectionString;
        if (scenario == "recovery")
        {
            await using AtariGoDbContext seed = database.CreateContext();
            await seed.Database.ExecuteSqlRawAsync("""
                INSERT INTO dbo.GameConfigurations (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
                VALUES (1, 0, 30);
                INSERT INTO dbo.Games (GameConfigurationId, GameType, State)
                VALUES (SCOPE_IDENTITY(), 'Public', 'Waiting');
                """);
            await seed.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER dbo.FailRecovery ON dbo.Games AFTER UPDATE AS
                THROW 51000, 'Simulated recovery failure.', 1;
                """);
        }
        (Process server, Uri address, List<string> startupLogs) =
            await StartDatabaseServerAsync(connection);
        using (server)
        using (GrpcChannel channel = GrpcChannel.ForAddress(address))
        {
            try
            {
                var request = new RegisterAccountRequest
                {
                    UserName = "FirstPlayer", Email = "first@example.test",
                    Password = "ValidPassword9", PasswordConfirmation = "ValidPassword9"
                };

                // Act
                if (scenario == "healthy")
                {
                    await AssertEmptyDatabaseUsableAsync(channel, request, database);
                }
                else
                {

                    await AssertDatabaseCallsRejectedAsync(channel, request);
                    await using AtariGoDbContext context = database.CreateContext();
                    if (scenario == "recovery")
                    {
                        Assert.IsTrue(startupLogs.Any(line => line.Contains(
                            "recovering interrupted games", StringComparison.Ordinal)));
                        Assert.IsTrue(startupLogs.Any(line => line.Contains(
                            "SQL error: 334", StringComparison.Ordinal)));
                        Assert.IsTrue(startupLogs.Any(line => line.Contains(
                            "triggers", StringComparison.OrdinalIgnoreCase)));
                        Assert.AreEqual("Waiting", await context.Games.Select(game => game.State)
                            .SingleAsync());
                    }
                    else
                    {
                        Assert.AreEqual(0, await context.Database.SqlQueryRaw<int>(
                            "SELECT COUNT(*) AS [Value] FROM sys.tables").SingleAsync());
                    }
                }
                Assert.IsFalse(server.HasExited);
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }
                await server.WaitForExitAsync();
            }
        }
    }

    [TestMethod]
    [DataRow("DROP TABLE dbo.UserPreferences", "UserPreferences", 208)]
    [DataRow("ALTER TABLE dbo.Profiles DROP COLUMN Description", "Profiles", 207)]
    public async Task CheckDatabaseAsync_IncompleteStructure_RejectsWithoutChangingRowsAsync(
        string sql, string table, int sqlError)
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(sql);

        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);

        // Act
        string? code = await DatabaseConnectionSettings.CheckDatabaseAsync(context,
            CancellationToken.None, factory.CreateLogger("Startup"));

        // Assert
        Assert.AreEqual(GrpcFailureCodes.DatabaseSchemaMissing, code);
        string message = logs.Entries.Single().Message;
        Assert.IsTrue(message.Contains("A required table or column is missing",
            StringComparison.Ordinal));
        Assert.IsTrue(message.Contains(table, StringComparison.Ordinal));
        Assert.IsTrue(message.Contains("SQL error: " + sqlError, StringComparison.Ordinal));
        Assert.IsTrue(message.Contains("restart the server", StringComparison.Ordinal));
        Assert.AreEqual(0, await context.Users.CountAsync());
    }

    [TestMethod]
    public async Task Insert_CaptureGoals_EnforcesAllowedValuesAsync()
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        byte[] goals = { 0, 1, 2, 3, 4, 5, 6, byte.MaxValue };
        foreach (byte goal in goals)
        {
            await using AtariGoDbContext context = database.CreateContext();
            FormattableString insert = $"""
                INSERT INTO dbo.GameConfigurations
                    (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
                VALUES ({goal}, 0, 30)
                """;

            // Act
            if (PrivateRoomCaptureGoalRules.IsValid(goal))
            {
                await context.Database.ExecuteSqlInterpolatedAsync(insert);

                // Assert
                Assert.AreEqual(1, await context.GameConfigurations.AsNoTracking()
                    .CountAsync(configuration => configuration.CaptureGoal == goal));
            }
            else
            {
                SqlException failure = await Assert.ThrowsAsync<SqlException>(
                    () => context.Database.ExecuteSqlInterpolatedAsync(insert));

                // Assert
                Assert.AreEqual(547, failure.Number);
                StringAssert.Contains(failure.Message, "CK_GameConfigurations_CaptureGoal");
            }
        }
    }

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
        foreach ((string table, string column, string type, int bytes) in columns)
        {
            int matches = await context.Database.SqlQuery<int>($"""
                SELECT COUNT(*) AS Value FROM sys.columns
                WHERE object_id = OBJECT_ID({table}) AND name = {column}
                    AND max_length = {bytes} AND TYPE_NAME(user_type_id) = {type}
                """).SingleAsync();
            Assert.AreEqual(1, matches, table + "." + column);
        }
    }

    [TestMethod]
    public async Task Create_CurrentSchema_CreatesRelationalTablesWithoutLegacyColumnsAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();

        int obsolete = await context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sys.columns WHERE object_id IN "
                + "(OBJECT_ID('dbo.Games'), OBJECT_ID('dbo.GameEvents')) AND name IN "
                + "('BoardStateJson', 'ActionRequestJson', 'ActionResultJson', 'ActionId', "
                + "'CurrentTurnGamePlayerId', 'TurnDeadlineUtc')").SingleAsync();

        Assert.AreEqual(0, obsolete);
        Assert.AreEqual(0, await context.Games.CountAsync());
        Assert.AreEqual(0, await context.Moves.CountAsync());
        Assert.AreEqual(0, await context.GamePlayers.CountAsync());
        Assert.AreEqual(0, await context.GameEvents.CountAsync());
    }

    private static async Task AssertRuntimeStreamsRejectedAsync(GrpcChannel channel)
    {
        var headers = new Metadata { { "authorization", "Bearer runtime-probe" } };
        DateTime deadline = DateTime.UtcNow.AddSeconds(15);
        var matchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(channel);
        using AsyncServerStreamingCall<MatchmakingEvent> search = matchmaking.SearchPublicMatch(
            new SearchPublicMatchRequest(), headers, deadline);
        RpcException searching = await Assert.ThrowsAsync<RpcException>(() =>
            search.ResponseStream.MoveNext(CancellationToken.None));
        var presence = new Session.SessionClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session =
            presence.Connect(headers, deadline);
        await session.RequestStream.WriteAsync(new SessionClientEvent
        {
            ClientConnected = new ClientConnected()
        });
        RpcException connecting = await Assert.ThrowsAsync<RpcException>(() =>
            session.ResponseStream.MoveNext(CancellationToken.None));
        var games = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> game =
            games.Connect(headers, deadline);
        await game.RequestStream.WriteAsync(new GameSessionClientEvent
        {
            JoinGame = new JoinGame { GameId = 1 }
        });
        RpcException playing = await Assert.ThrowsAsync<RpcException>(() =>
            game.ResponseStream.MoveNext(CancellationToken.None));
        foreach (RpcException failure in new[] { searching, connecting, playing })
        {
            Assert.AreEqual(StatusCode.Unavailable, failure.StatusCode);
            Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
                failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
            Assert.AreEqual(DatabaseConnectionSettings.OperationFailureMessage,
                failure.Status.Detail);
        }
    }

    private static async Task AssertRuntimePermissionRecoveryAsync(
        SqlServerTestDatabase database, string login)
    {
        string sessionToken = await SeedRuntimeProfileAsync(database);
        var settings = new SqlConnectionStringBuilder(database.ConnectionString)
        {
            IntegratedSecurity = false,
            UserID = login,
            Password = "IsolatedTestPassword9!"
        };
        await using AtariGoDbContext owner = database.CreateContext();
        (Process server, Uri address, List<string> _) =
            await StartDatabaseServerAsync(settings.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                await ExecuteLoginSqlAsync(owner,
                    "DENY SELECT, INSERT ON OBJECT::dbo.Profiles TO {login}", login);
                await AssertRuntimeDatabaseRejectedAsync(channel, sessionToken);
                await ExecuteLoginSqlAsync(owner,
                    "REVOKE SELECT, INSERT ON OBJECT::dbo.Profiles FROM {login}", login);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                await AssertRuntimeProfileRecoveredAsync(channel, sessionToken);
                Assert.AreEqual(0, recovered.Entries.Count);
                Assert.IsFalse(server.HasExited);
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }
                await server.WaitForExitAsync();
            }
            string log = await output;
            Assert.IsTrue(log.Contains("lacks a required database permission",
                StringComparison.Ordinal));
            Assert.IsFalse(log.Contains("IsolatedTestPassword9!", StringComparison.Ordinal));
            Assert.IsFalse(log.Contains(sessionToken, StringComparison.Ordinal));
        }
    }

    private static async Task AssertRuntimeDatabaseRejectedAsync(GrpcChannel channel,
        string sessionToken)
    {
        var ranking = new Leaderboard.LeaderboardClient(channel);
        var profile = new AtariGo.Contracts.Profile.ProfileClient(channel);
        DateTime deadline = DateTime.UtcNow.AddSeconds(15);
        RpcException read = await Assert.ThrowsAsync<RpcException>(() => ranking
            .GetTopPlayersAsync(new GetTopPlayersRequest(), deadline: deadline).ResponseAsync);
        var update = new UpdateProfileRequest { UserName = "UpdatedPlayer", AvatarId = 1 };
        var headers = new Metadata { { "authorization", $"Bearer {sessionToken}" } };
        RpcException write = await Assert.ThrowsAsync<RpcException>(() => profile
            .UpdateProfileAsync(update, headers: headers, deadline: deadline).ResponseAsync);
        foreach (RpcException failure in new[] { read, write })
        {
            Assert.AreEqual(StatusCode.Unavailable, failure.StatusCode);
            Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
                failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
            Assert.AreEqual(DatabaseConnectionSettings.OperationFailureMessage,
                failure.Status.Detail);
        }
    }

    private static async Task<string> SeedRuntimeProfileAsync(SqlServerTestDatabase database)
    {
        await using AtariGoDbContext context = database.CreateContext();
        IssuedSessionToken token = new SessionTokenProvider().Create();
        DateTime now = DateTime.UtcNow;
        var user = new User
        {
            UserName = "RuntimePlayer",
            Email = "runtime@example.test",
            State = DatabaseValues.AccountStates.Active,
            RegistrationDate = now
        };
        user.Credential = new Credential
        {
            PasswordHash = new PasswordHasher<User>().HashPassword(user, "RuntimePassword9")
        };
        user.Profile = new AtariGo.Server.Data.Entities.Profile
        {
            AvatarId = DatabaseValues.AvatarIds.Default
        };
        user.Sessions.Add(new AtariGo.Server.Data.Entities.Session
        {
            SessionTokenHash = token.Hash,
            State = DatabaseValues.SessionStates.Active,
            StartedAt = now,
            LastActivityAt = now,
            ExpiresAt = now.AddHours(1)
        });
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return token.Value;
    }

    private static async Task AssertRuntimeProfileRecoveredAsync(GrpcChannel channel,
        string sessionToken)
    {
        var profile = new AtariGo.Contracts.Profile.ProfileClient(channel);
        var update = new UpdateProfileRequest { UserName = "UpdatedPlayer", AvatarId = 1 };
        var headers = new Metadata { { "authorization", $"Bearer {sessionToken}" } };
        UpdateProfileResponse response = await profile.UpdateProfileAsync(update, headers: headers,
            deadline: DateTime.UtcNow.AddSeconds(15));
        Assert.AreEqual(AtariGo.Contracts.ProfileUpdateStatus.Updated, response.Status);
    }

    private static async Task AssertEmptyDatabaseUsableAsync(GrpcChannel channel,
        RegisterAccountRequest request, SqlServerTestDatabase database)
    {
        var registration = new Registration.RegistrationClient(channel);
        DateTime deadline = DateTime.UtcNow.AddSeconds(15);
        var leaderboard = new Leaderboard.LeaderboardClient(channel);
        GetTopPlayersResponse empty = await leaderboard.GetTopPlayersAsync(
            new GetTopPlayersRequest(), deadline: deadline);
        var authentication = new AtariGo.Contracts.Authentication.AuthenticationClient(
            channel);
        LoginResponse unknown = await authentication.LoginAsync(new LoginRequest
        {
            Identifier = "Missing", Password = "ValidPassword9"
        }, deadline: deadline);
        RegisterAccountResponse created = await registration.RegisterAccountAsync(
            request, deadline: deadline);

        // Assert
        Assert.AreEqual(0, empty.Entries.Count);
        Assert.AreEqual(LoginResult.InvalidCredentials, unknown.Result);
        Assert.AreEqual(RegistrationResult.Unavailable, created.Result);
        await using AtariGoDbContext context = database.CreateContext();
        Assert.AreEqual(0, await context.Users.CountAsync());
        Assert.AreEqual(0, await context.Credentials.CountAsync());
        Assert.AreEqual(0, await context.Profiles.CountAsync());
    }

    private static async Task AssertDatabaseCallsRejectedAsync(GrpcChannel channel,
        RegisterAccountRequest request)
    {
        var registration = new Registration.RegistrationClient(channel);
        DateTime deadline = DateTime.UtcNow.AddSeconds(15);
        RpcException unary = await Assert.ThrowsAsync<RpcException>(() => registration
            .RegisterAccountAsync(request, deadline: deadline).ResponseAsync);
        var matchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(channel);
        using AsyncServerStreamingCall<MatchmakingEvent> stream = matchmaking
            .SearchPublicMatch(new SearchPublicMatchRequest(), deadline: deadline);
        RpcException streaming = await Assert.ThrowsAsync<RpcException>(() =>
            stream.ResponseStream.MoveNext(CancellationToken.None));
        var games = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent>
            duplex = games.Connect(deadline: deadline);
        await duplex.RequestStream.CompleteAsync();
        RpcException bidirectional = await Assert.ThrowsAsync<RpcException>(() =>
            duplex.ResponseStream.MoveNext(CancellationToken.None));

        // Assert
        foreach (RpcException failure in new[] { unary, streaming, bidirectional })
        {
            Assert.AreEqual(StatusCode.FailedPrecondition, failure.StatusCode);
            Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
                failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
            Assert.AreEqual("The server cannot complete this operation. "
                + "Try again later.", failure.Status.Detail);
        }
    }

    private static Task<string> ReadDatabaseScriptAsync(string name)
    {
        return File.ReadAllTextAsync(Path.Combine(
            AppContext.BaseDirectory, "DatabaseScripts", name));
    }

    private static Task<int> ExecuteLoginSqlAsync(
        AtariGoDbContext context, string sql, string login)
    {
        using var identifiers = new SqlCommandBuilder();
        return context.Database.ExecuteSqlRawAsync(
            sql.Replace("{login}", identifiers.QuoteIdentifier(login)));
    }

    private static Task<int> CountLegacyColumnsAsync(AtariGoDbContext context)
    {
        return context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sys.columns WHERE object_id IN "
                + "(OBJECT_ID('dbo.Games'), OBJECT_ID('dbo.GameEvents')) AND name IN "
                + "('BoardStateJson', 'ActionRequestJson', 'ActionResultJson', 'ActionId', "
                + "'CurrentTurnGamePlayerId', 'TurnDeadlineUtc')").SingleAsync();
    }

    private static async Task<(Process Server, Uri Address, List<string> Logs)>
        StartDatabaseServerAsync(
        string connectionString)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = AppContext.BaseDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true
        };
        start.ArgumentList.Add(typeof(AtariGoDbContext).Assembly.Location);
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        start.Environment["ConnectionStrings__AtariGoConnection"] = connectionString;
        start.Environment["AtariGo__Lan__Enabled"] = "false";
        start.Environment["Kestrel__Endpoints__Grpc__Url"] = "http://127.0.0.1:0";
        start.Environment["Kestrel__Endpoints__Grpc__Protocols"] = "Http2";
        start.Environment["PasswordRecovery__HmacKey"] = new string('K', 64);
        start.Environment["Logging__LogLevel__Default"] = "Warning";
        start.Environment["Logging__LogLevel__Microsoft.Hosting.Lifetime"] = "Information";
        var process = new Process { StartInfo = start };
        try
        {
            process.Start();
            var logs = new List<string>();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
            while (await process.StandardOutput.ReadLineAsync(timeout.Token) is string line)
            {
                logs.Add(line);
                const string marker = "Now listening on: ";
                int position = line.IndexOf(marker, StringComparison.Ordinal);
                if (position >= 0)
                {
                    return (process, new Uri(line[(position + marker.Length)..].Trim()), logs);
                }
            }
            throw new AssertFailedException("The server exited before it could accept requests.");
        }
        catch
        {
            if (!process.HasExited)
            {
                process.Kill();
            }
            process.Dispose();
            throw;
        }
    }
}
