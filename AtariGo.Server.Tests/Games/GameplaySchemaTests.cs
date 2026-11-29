using System.Diagnostics;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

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
    [DataRow("healthy")]
    [DataRow("blank")]
    [DataRow("missing")]
    public async Task ServerStartup_EmptyDatabase_HandlesReadinessOverGrpcAsync(string scenario)
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync(
            scenario == "healthy");
        string connection = scenario == "missing"
            ? new SqlConnectionStringBuilder(database.ConnectionString)
            {
                InitialCatalog = "AtariGoMissing_" + Guid.NewGuid().ToString("N")
            }.ConnectionString : database.ConnectionString;
        (Process server, Uri address) = await StartDatabaseServerAsync(connection);
        using (server)
        using (GrpcChannel channel = GrpcChannel.ForAddress(address))
        {
            try
            {
                var registration = new Registration.RegistrationClient(channel);
                var request = new RegisterAccountRequest
                {
                    UserName = "FirstPlayer", Email = "first@example.test",
                    Password = "ValidPassword9", PasswordConfirmation = "ValidPassword9"
                };
                DateTime deadline = DateTime.UtcNow.AddSeconds(15);

                // Act
                if (scenario == "healthy")
                {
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
                else
                {
                    string code = scenario == "blank" ? GrpcFailureCodes.DatabaseSchemaMissing
                        : GrpcFailureCodes.DatabaseUnavailable;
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
                        Assert.AreEqual(code,
                            failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
                    }
                    await using AtariGoDbContext context = database.CreateContext();
                    Assert.AreEqual(0, await context.Database.SqlQueryRaw<int>(
                        "SELECT COUNT(*) AS [Value] FROM sys.tables").SingleAsync());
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
    [DataRow("DROP TABLE dbo.UserPreferences")]
    [DataRow("ALTER TABLE dbo.Profiles DROP COLUMN Description")]
    public async Task CheckDatabaseAsync_IncompleteStructure_RejectsWithoutChangingRowsAsync(
        string sql)
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(sql);

        // Act
        string? code = await DatabaseConnectionSettings.CheckDatabaseAsync(context,
            CancellationToken.None);

        // Assert
        Assert.AreEqual(GrpcFailureCodes.DatabaseSchemaMissing, code);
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
    private static async Task<(Process Server, Uri Address)> StartDatabaseServerAsync(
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
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
            while (await process.StandardOutput.ReadLineAsync(timeout.Token) is string line)
            {
                const string marker = "Now listening on: ";
                int position = line.IndexOf(marker, StringComparison.Ordinal);
                if (position >= 0)
                {
                    return (process, new Uri(line[(position + marker.Length)..].Trim()));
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
