using System.Diagnostics;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Contracts;
using AtariGo.Server.Data;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Application.Persistence;

public sealed partial class GameplaySchemaTests
{
    private const int ReadinessTimeoutSeconds = 15;

    [TestMethod]
    [DataRow("healthy")]
    [DataRow("blank")]
    [DataRow("missing")]
    [DataRow("recovery")]
    public async Task ServerStartup_DatabaseReadiness_KeepsServerRunningAsync(string scenario)
    {
        ServerReadinessObservation observation = await ObserveReadinessAsync(scenario);

        Assert.IsTrue(observation.IsRunning);
    }

    [TestMethod]
    [DataRow("recovering interrupted games", StringComparison.Ordinal)]
    [DataRow("SQL error: 334", StringComparison.Ordinal)]
    [DataRow("triggers", StringComparison.OrdinalIgnoreCase)]
    public async Task ServerStartup_RecoveryFailure_ExplainsCauseAsync(
        string expected,
        StringComparison comparison)
    {
        ServerReadinessObservation observation = await ObserveReadinessAsync("recovery");

        Assert.Contains(line => line.Contains(expected, comparison), observation.Logs);
    }

    [TestMethod]
    public async Task ServerStartup_RecoveryFailure_PreservesWaitingGameAsync()
    {
        ServerReadinessObservation observation = await ObserveReadinessAsync("recovery");

        Assert.AreEqual("Waiting", observation.GameState);
    }

    [TestMethod]
    [DataRow("blank")]
    [DataRow("missing")]
    public async Task ServerStartup_UnavailableSchema_DoesNotCreateTablesAsync(string scenario)
    {
        ServerReadinessObservation observation = await ObserveReadinessAsync(scenario);

        Assert.AreEqual(0, observation.TableCount);
    }

    [TestMethod]
    public async Task ServerStartup_HealthyDatabase_ReturnsEmptyLeaderboardAsync()
    {
        ServerReadinessObservation observation = await ObserveReadinessAsync("healthy");

        Assert.AreEqual(0, observation.LeaderboardCount);
    }

    [TestMethod]
    public async Task ServerStartup_HealthyDatabase_RejectsUnknownCredentialsAsync()
    {
        ServerReadinessObservation observation = await ObserveReadinessAsync("healthy");

        Assert.AreEqual(LoginResult.InvalidCredentials, observation.LoginResult);
    }

    [TestMethod]
    public async Task ServerStartup_HealthyDatabase_ReportsUnavailableRegistrationAsync()
    {
        ServerReadinessObservation observation = await ObserveReadinessAsync("healthy");

        Assert.AreEqual(RegistrationResult.Unavailable, observation.RegistrationResult);
    }

    [TestMethod]
    public async Task ServerStartup_HealthyDatabase_DoesNotCreateUsersAsync()
    {
        ServerReadinessObservation observation = await ObserveReadinessAsync("healthy");

        Assert.AreEqual(0, observation.UserCount);
    }

    [TestMethod]
    public async Task ServerStartup_HealthyDatabase_DoesNotCreateCredentialsAsync()
    {
        ServerReadinessObservation observation = await ObserveReadinessAsync("healthy");

        Assert.AreEqual(0, observation.CredentialCount);
    }

    [TestMethod]
    public async Task ServerStartup_HealthyDatabase_DoesNotCreateProfilesAsync()
    {
        ServerReadinessObservation observation = await ObserveReadinessAsync("healthy");

        Assert.AreEqual(0, observation.ProfileCount);
    }

    [TestMethod]
    [DataRow("blank", "unary")]
    [DataRow("blank", "streaming")]
    [DataRow("blank", "duplex")]
    [DataRow("missing", "unary")]
    [DataRow("missing", "streaming")]
    [DataRow("missing", "duplex")]
    [DataRow("recovery", "unary")]
    [DataRow("recovery", "streaming")]
    [DataRow("recovery", "duplex")]
    public async Task ServerStartup_UnavailableDatabase_RejectsGrpcCallAsync(
        string scenario,
        string transport)
    {
        ServerReadinessObservation observation = await ObserveReadinessAsync(scenario);

        Assert.IsInstanceOfType<RpcException>(observation.Failures[transport]);
    }

    [TestMethod]
    [DataRow("blank", "unary")]
    [DataRow("blank", "streaming")]
    [DataRow("blank", "duplex")]
    [DataRow("missing", "unary")]
    [DataRow("missing", "streaming")]
    [DataRow("missing", "duplex")]
    [DataRow("recovery", "unary")]
    [DataRow("recovery", "streaming")]
    [DataRow("recovery", "duplex")]
    public async Task ServerStartup_UnavailableDatabase_ReturnsFailedPreconditionAsync(
        string scenario,
        string transport)
    {
        ServerReadinessObservation observation = await ObserveReadinessAsync(scenario);

        Assert.AreEqual(StatusCode.FailedPrecondition, observation.Failures[transport]?.StatusCode);
    }

    [TestMethod]
    [DataRow("blank", "unary")]
    [DataRow("blank", "streaming")]
    [DataRow("blank", "duplex")]
    [DataRow("missing", "unary")]
    [DataRow("missing", "streaming")]
    [DataRow("missing", "duplex")]
    [DataRow("recovery", "unary")]
    [DataRow("recovery", "streaming")]
    [DataRow("recovery", "duplex")]
    public async Task ServerStartup_UnavailableDatabase_ReturnsSafeFailureCodeAsync(
        string scenario,
        string transport)
    {
        ServerReadinessObservation observation = await ObserveReadinessAsync(scenario);

        Assert.AreEqual(
            GrpcFailureCodes.ServerUnavailable,
            observation.Failures[transport]?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    [DataRow("blank", "unary")]
    [DataRow("blank", "streaming")]
    [DataRow("blank", "duplex")]
    [DataRow("missing", "unary")]
    [DataRow("missing", "streaming")]
    [DataRow("missing", "duplex")]
    [DataRow("recovery", "unary")]
    [DataRow("recovery", "streaming")]
    [DataRow("recovery", "duplex")]
    public async Task ServerStartup_UnavailableDatabase_ReturnsSafeFailureMessageAsync(
        string scenario,
        string transport)
    {
        ServerReadinessObservation observation = await ObserveReadinessAsync(scenario);

        Assert.AreEqual(
            "The server cannot complete this operation. Try again later.",
            observation.Failures[transport]?.Status.Detail);
    }

    private static async Task<ServerReadinessObservation> ObserveReadinessAsync(string scenario)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync(
            scenario is "healthy" or "recovery");
        await PrepareReadinessScenarioAsync(database, scenario);
        string connection = scenario == "missing"
            ? new SqlConnectionStringBuilder(database.ConnectionString)
            {
                InitialCatalog = "AtariGoMissing_" + Guid.NewGuid().ToString("N")
            }.ConnectionString : database.ConnectionString;
        (Process server, Uri address, List<string> logs) =
            await StartDatabaseServerAsync(connection);
        using (server)
        using (GrpcChannel channel = GrpcChannel.ForAddress(address))
        {
            try
            {
                ServerReadinessObservation observation = scenario == "healthy"
                    ? await ReadHealthyStartupAsync(channel, database)
                    : await ReadRejectedStartupAsync(channel, database, scenario);
                return observation with { IsRunning = !server.HasExited, Logs = logs.ToArray() };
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

    private static async Task PrepareReadinessScenarioAsync(
        SqlServerTestDatabase database, string scenario)
    {
        if (scenario != "recovery")
        {
            return;
        }
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            INSERT INTO dbo.GameConfigurations (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
            VALUES (1, 0, 30);
            INSERT INTO dbo.Games (GameConfigurationId, GameType, State)
            VALUES (SCOPE_IDENTITY(), 'Public', 'Waiting');
            """);
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailRecovery ON dbo.Games AFTER UPDATE AS
            THROW 51000, 'Simulated recovery failure.', 1;
            """);
    }

    private static async Task<ServerReadinessObservation> ReadHealthyStartupAsync(
        GrpcChannel channel, SqlServerTestDatabase database)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(ReadinessTimeoutSeconds);
        Leaderboard.LeaderboardClient leaderboard = new Leaderboard.LeaderboardClient(channel);
        GetTopPlayersResponse empty = await leaderboard.GetTopPlayersAsync(
            new GetTopPlayersRequest(), deadline: deadline);
        Contracts.Authentication.AuthenticationClient authentication =
            new Contracts.Authentication.AuthenticationClient(channel);
        LoginResponse unknown = await authentication.LoginAsync(new LoginRequest
        {
            Identifier = "Missing", Password = "ValidPassword9"
        }, deadline: deadline);
        Registration.RegistrationClient registration = new Registration.RegistrationClient(channel);
        RegisterAccountResponse created = await registration.RegisterAccountAsync(
            CreateReadinessRegistration(), deadline: deadline);
        await using AtariGoDbContext context = database.CreateContext();
        return new ServerReadinessObservation
        {
            LeaderboardCount = empty.Entries.Count,
            LoginResult = unknown.Result,
            RegistrationResult = created.Result,
            UserCount = await context.Users.CountAsync(),
            CredentialCount = await context.Credentials.CountAsync(),
            ProfileCount = await context.Profiles.CountAsync()
        };
    }

    private static async Task<ServerReadinessObservation> ReadRejectedStartupAsync(
        GrpcChannel channel, SqlServerTestDatabase database, string scenario)
    {
        IReadOnlyDictionary<string, RpcException?> failures = await CaptureReadinessFailuresAsync(
            channel);
        await using AtariGoDbContext context = database.CreateContext();
        return new ServerReadinessObservation
        {
            Failures = failures,
            GameState = scenario == "recovery"
                ? await context.Games.Select(game => game.State).SingleAsync() : null,
            TableCount = scenario == "recovery" ? 0 : await context.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS [Value] FROM sys.tables").SingleAsync()
        };
    }

    private static async Task<IReadOnlyDictionary<string, RpcException?>>
        CaptureReadinessFailuresAsync(GrpcChannel channel)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(ReadinessTimeoutSeconds);
        Registration.RegistrationClient registration = new Registration.RegistrationClient(channel);
        RpcException? unary = await TestExceptionCapture.CaptureAsync<RpcException>(() => registration
            .RegisterAccountAsync(CreateReadinessRegistration(), deadline: deadline).ResponseAsync);
        Contracts.Matchmaking.MatchmakingClient matchmaking =
            new Contracts.Matchmaking.MatchmakingClient(channel);
        using AsyncServerStreamingCall<MatchmakingEvent> stream = matchmaking.SearchPublicMatch(
            new SearchPublicMatchRequest(), deadline: deadline);
        RpcException? streaming = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            stream.ResponseStream.MoveNext(CancellationToken.None));
        GameSession.GameSessionClient games = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> duplex =
            games.Connect(deadline: deadline);
        await duplex.RequestStream.CompleteAsync();
        RpcException? bidirectional = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            duplex.ResponseStream.MoveNext(CancellationToken.None));
        return new Dictionary<string, RpcException?>
        {
            ["unary"] = unary, ["streaming"] = streaming, ["duplex"] = bidirectional
        };
    }

    private static RegisterAccountRequest CreateReadinessRegistration()
    {
        return new RegisterAccountRequest
        {
            UserName = "FirstPlayer", Email = "first@example.test",
            Password = "ValidPassword9", PasswordConfirmation = "ValidPassword9"
        };
    }
}
