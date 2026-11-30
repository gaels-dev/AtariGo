using System.Diagnostics;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Contracts;
using AtariGo.Contracts.Validation;
using AtariGo.Server.Configuration;
using AtariGo.Server.Data;

namespace AtariGo.Server.Tests.Games;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed class GameplaySchemaTests
{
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
            await ExecuteLoginSqlAsync(owner,
                "GRANT SELECT ON OBJECT::dbo.Invitations TO {login}; "
                + "GRANT SELECT ON OBJECT::dbo.UserPreferences TO {login};", login);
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
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteLoginSqlAsync(owner,
                "DROP USER IF EXISTS {login}; DROP LOGIN {login};", login);
        }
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
        Assert.AreEqual(RegistrationResult.Success, created.Result);
        await using AtariGoDbContext context = database.CreateContext();
        Assert.AreEqual(1, await context.Users.CountAsync());
        Assert.AreEqual(1, await context.Credentials.CountAsync());
        Assert.AreEqual(1, await context.Profiles.CountAsync());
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

    private static Task<int> ExecuteLoginSqlAsync(
        AtariGoDbContext context, string sql, string login)
    {
        using var identifiers = new SqlCommandBuilder();
        return context.Database.ExecuteSqlRawAsync(
            sql.Replace("{login}", identifiers.QuoteIdentifier(login)));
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
