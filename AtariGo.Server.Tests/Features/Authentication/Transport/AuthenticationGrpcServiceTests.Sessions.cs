using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Grpc.Core;
using StoredProfile = AtariGo.Server.Data.Entities.Profile;
using StoredSession = AtariGo.Server.Data.Entities.Session;

using AtariGo.Server.Tests.Support;
using AtariGo.Contracts;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Data;
using AtariGo.Server.Infrastructure.Security;
using AtariGo.Server.Tests.Features.Authentication.Transport.PasswordRecovery;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

public sealed partial class AuthenticationGrpcServiceTests
{
    private const string SessionProbeToken = "PRIVATE_SESSION_TOKEN";

    [TestMethod]
    [DataRow(false, "unknown", "does not match a stored session")]
    [DataRow(true, "unknown", "does not match a stored session")]
    [DataRow(false, "revoked", "session was revoked")]
    [DataRow(true, "revoked", "session was revoked")]
    [DataRow(false, "expired-state", "marked as expired")]
    [DataRow(true, "expired-state", "marked as expired")]
    [DataRow(false, "idle-expired", "no active presence connection")]
    [DataRow(true, "idle-expired", "no active presence connection")]
    [DataRow(false, "inactive", "account is inactive")]
    [DataRow(true, "inactive", "account is inactive")]
    [DataRow(false, "unsupported", "unsupported state")]
    [DataRow(true, "unsupported", "unsupported state")]
    public async Task SessionAccess_RejectedState_LogsCauseWithoutRenewingAsync(
        bool openConnection, string scenario, string expectedReason)
    {
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        (DateTime expiration, string tokenHash) = await PrepareRejectedSessionAsync(host, scenario);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        if (openConnection)
        {
            RpcException failure = await Assert.ThrowsAsync<RpcException>(async () =>
            {
                using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> call =
                    await ConnectAsync(host, SessionProbeToken);
            });
            Assert.AreEqual(StatusCode.Unauthenticated, failure.StatusCode);
            Assert.AreEqual("The access could not be validated. Sign in again.",
                failure.Status.Detail);
            Assert.IsNull(failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        }
        else
        {
            Assert.IsNull(await sessions.ValidateSessionAsync(SessionProbeToken,
                CancellationToken.None));
        }
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single(entry =>
            entry.Message.StartsWith("Session access rejected.", StringComparison.Ordinal));
        Assert.AreEqual(LogLevel.Warning, level);
        Assert.IsTrue(message.Contains(expectedReason, StringComparison.Ordinal));
        string operation = openConnection ? "OpenConnectionAsync" : "ValidateSessionAsync";
        Assert.IsTrue(message.Contains(operation, StringComparison.Ordinal));
        Assert.IsFalse(message.Contains(SessionProbeToken, StringComparison.Ordinal));
        Assert.IsFalse(message.Contains(tokenHash, StringComparison.Ordinal));
        Assert.IsNull(exception);
        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.AsNoTracking()
            .SingleAsync(row => row.UserId == 1);
        Assert.AreEqual(expiration, stored.ExpiresAt);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SessionAccess_ExpiryBoundary_RespectsActivePresenceAsync(bool connected)
    {
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.SingleAsync(row => row.UserId == 1);
        ISessionConnectionRegistry registry = host.Services
            .GetRequiredService<ISessionConnectionRegistry>();
        using SessionConnectionLease? presence = connected
            ? registry.Register(new SessionConnectionInfo(stored.SessionId, 1, "Owner")) : null;
        host.Clock.Advance(TimeSpan.FromHours(1));
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        SessionIdentity? identity = await sessions.ValidateSessionAsync("Owner",
            CancellationToken.None);
        SessionConnectionInfo? opened = await sessions.OpenConnectionAsync("Owner",
            CancellationToken.None);
        Assert.AreEqual(connected, identity is not null);
        Assert.AreEqual(connected, opened is not null);
        StoredSession after = await context.Sessions.AsNoTracking()
            .SingleAsync(row => row.UserId == 1);
        Assert.AreEqual(connected ? host.Clock.GetUtcNow().UtcDateTime.AddHours(1)
            : stored.ExpiresAt, after.ExpiresAt);
        Assert.AreEqual(connected ? 0 : 2, logs.Entries.Count(entry =>
            entry.Message.StartsWith("Session access rejected.", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task ValidateSessionAsync_ProfileExists_ReturnsSelectedAvatarAsync()
    {
        // Arrange
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        int userId = await context.Users.Where(user => user.UserName == "Owner")
            .Select(user => user.UserId).SingleAsync();
        context.Profiles.Add(new StoredProfile { UserId = userId, AvatarId = 4 });
        await context.SaveChangesAsync();
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();

        // Act
        SessionIdentity? identity = await sessions.ValidateSessionAsync("Owner",
            CancellationToken.None);

        // Assert
        Assert.AreEqual(4, identity?.AvatarId);
    }

    [TestMethod]
    public async Task SessionAccess_DatabaseFailure_ThrowsSqlExceptionAsync()
    {
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("DROP TABLE dbo.Sessions");
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();

        await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(
            () => sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None));
    }

    [TestMethod]
    public async Task
    SessionAccess_DatabaseFailure_DoesNotLogUnknownCredentialAsync()
    {
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("DROP TABLE dbo.Sessions");
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        await TestExceptionCapture.CaptureAsync<Microsoft.Data.SqlClient.SqlException>(
            () => sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None));

        Assert.DoesNotContain(
            entry => entry.Message.StartsWith("Session access rejected.", StringComparison.Ordinal),
            logs.Entries);
    }

    [TestMethod]
    public async Task Logout_ActiveSession_RevokesPresenceAndGamesWithoutAffectingOtherUserAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> presence =
            await ConnectAsync(host, "Owner");
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        GameSessionDefinition definition = CreateSessionGame();
        using GameSessionConnection player = games.Connect(definition);
        using GameSessionConnection opponent = games.Connect(definition with
        {
            Player = definition.Opponent, Opponent = definition.Player
        });
        var sessions = new Session.SessionClient(host.Channel);

        await sessions.LogoutAsync(new LogoutRequest(), CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        RpcException failure = await Assert.ThrowsAsync<RpcException>(() =>
            presence.ResponseStream.MoveNext(CancellationToken.None));

        Assert.AreEqual(StatusCode.Unauthenticated, failure.StatusCode);
        Assert.IsNull(failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        Assert.IsTrue(player.IsRevoked);
        Assert.IsFalse(games.IsCurrent(player));
        Assert.IsTrue(games.IsCurrent(opponent));
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService service = scope.ServiceProvider.GetRequiredService<ISessionService>();
        Assert.IsNull(await service.ValidateSessionAsync("Owner", CancellationToken.None));
        Assert.IsNotNull(await service.ValidateSessionAsync("Other", CancellationToken.None));
        await sessions.LogoutAsync(new LogoutRequest(), CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
    }

    [TestMethod]
    public async Task Login_ConnectedAccount_ReturnsAlreadySignedInDeniedResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection =
            await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await LoginAsync(host);

        Assert.AreEqual(LoginResult.AlreadySignedIn, denied.Result);
    }

    [TestMethod]
    public async Task Login_ConnectedAccount_LeavesDeniedSessionTokenEmptyAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection =
            await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await LoginAsync(host);

        Assert.AreEqual(string.Empty, denied.SessionToken);
    }

    [TestMethod]
    public async Task Login_ConnectedAccount_LeavesHostEmailCodesEmptyAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection =
            await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await LoginAsync(host);

        Assert.IsEmpty(host.Email.Codes);
    }

    [TestMethod]
    public async Task Login_ConnectedAccount_ReturnsSuccessConfirmedResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection =
            await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await LoginAsync(host);
        host.Email.ExpectedRecipient = "Other@example.test";
        LoginResponse other = await LoginAsync(host, "Other");
        LoginResponse confirmed = await VerifyAsync(
            host,
            other.ChallengeToken,
            host.Email.Codes.Last());
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> second =
            await ConnectAsync(
            host,
            confirmed.SessionToken);

        Assert.AreEqual(LoginResult.Success, confirmed.Result);
    }

    [TestMethod]
    public async Task
    Login_ConnectedAccount_ConfirmsHostServicesGetRequiredServiceISessionConnAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection =
            await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await LoginAsync(host);
        host.Email.ExpectedRecipient = "Other@example.test";
        LoginResponse other = await LoginAsync(host, "Other");
        LoginResponse confirmed = await VerifyAsync(
            host,
            other.ChallengeToken,
            host.Email.Codes.Last());
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> second =
            await ConnectAsync(
            host,
            confirmed.SessionToken);

        Assert.IsTrue(
            host.Services.GetRequiredService<ISessionConnectionRegistry>().IsUserConnected(1));
    }

    [TestMethod]
    public async Task
    VerifyLoginCode_AccountConnectsAfterChallenge_ReturnsAlreadySignedInDeniedResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection =
            await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await VerifyAsync(host, pending.ChallengeToken, code);

        Assert.AreEqual(LoginResult.AlreadySignedIn, denied.Result);
    }

    [TestMethod]
    public async Task
    VerifyLoginCode_AccountConnectsAfterChallenge_ReturnsSuccessConfirmedResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection =
            await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await VerifyAsync(host, pending.ChallengeToken, code);
        await DisconnectAsync(connection);
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);

        Assert.AreEqual(LoginResult.Success, confirmed.Result);
    }

    [TestMethod]
    public async Task
    VerifyLoginCode_AccountConnectsAfterChallenge_KeepsExpectedHostEmailCodesCountAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection =
            await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await VerifyAsync(host, pending.ChallengeToken, code);
        await DisconnectAsync(connection);
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);

        Assert.HasCount(1, host.Email.Codes);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Login_PreviousClientLeaves_AllowsImmediateAccessAndRevokesOldTokenAsync(
        bool logsOut)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection =
            await ConnectAsync(host, "Owner");
        if (logsOut)
        {
            var client = new Session.SessionClient(host.Channel);
            await client.LogoutAsync(new LogoutRequest(), CreateHeaders("Owner"),
                DateTime.UtcNow.AddSeconds(30));
            RpcException revoked = await Assert.ThrowsAsync<RpcException>(() =>
                connection.ResponseStream.MoveNext(CancellationToken.None));
            Assert.IsNull(revoked.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        }
        else
        {
            await DisconnectAsync(connection);
        }

        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection oldGame = games.Connect(CreateSessionGame());
        LoginResponse pending = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken,
            host.Email.Codes.Last());

        Assert.AreEqual(LoginResult.Success, confirmed.Result);
        Assert.IsTrue(oldGame.IsRevoked);
        Assert.IsFalse(games.IsCurrent(oldGame));
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        Assert.IsNull(await sessions.ValidateSessionAsync("Owner", CancellationToken.None));
        Assert.IsNotNull(await sessions.ValidateSessionAsync(confirmed.SessionToken,
            CancellationToken.None));
        RpcException denied = await Assert.ThrowsAsync<RpcException>(() =>
            ConnectAsync(host, "Owner"));
        Assert.AreEqual(StatusCode.Unauthenticated, denied.StatusCode);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> current =
            await ConnectAsync(host, confirmed.SessionToken);
        using GameSessionConnection newGame = games.Connect(CreateSessionGame());
        var logout = new Session.SessionClient(host.Channel);
        await logout.LogoutAsync(new LogoutRequest(), CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        Assert.IsFalse(newGame.IsRevoked);
        Assert.IsTrue(games.IsCurrent(newGame));
    }

    [TestMethod]
    public async Task Connect_TransientDisconnect_ReturnsAlreadySignedInDeniedResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection =
            await ConnectAsync(
            host,
            "Owner");
        await DisconnectAsync(connection);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected =
            await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await LoginAsync(host);

        Assert.AreEqual(LoginResult.AlreadySignedIn, denied.Result);
    }

    [TestMethod]
    public async Task Connect_TransientDisconnect_LeavesHostEmailCodesEmptyAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection =
            await ConnectAsync(
            host,
            "Owner");
        await DisconnectAsync(connection);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected =
            await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await LoginAsync(host);

        Assert.IsEmpty(host.Email.Codes);
    }

    [TestMethod]
    public async Task VerifyLoginCode_ConcurrentAttempts_LeavesOnlyOneAuthorizedSessionAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse first = await LoginAsync(host);
        string firstCode = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse second = await LoginAsync(host);
        string secondCode = host.Email.Codes.Last();

        LoginResponse[] results = await Task.WhenAll(
            VerifyAsync(host, first.ChallengeToken, firstCode),
            VerifyAsync(host, second.ChallengeToken, secondCode));

        Assert.IsTrue(results.All(result => result.Result == LoginResult.Success));
        await using AtariGoDbContext context = host.Database.CreateContext();
        Assert.AreEqual(1, await context.Sessions.CountAsync(session => session.UserId == 1
            && session.State == "Active"));
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        int validTokens = 0;
        foreach (LoginResponse result in results)
        {
            if (await sessions.ValidateSessionAsync(result.SessionToken,
                CancellationToken.None) is not null)
            {
                validTokens++;
            }
        }
        Assert.AreEqual(1, validTokens);
    }

    [TestMethod]
    public async Task
    VerifyLoginCode_OldSessionReconnectsConcurrently_RejectsReplacedSessionSafelyAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        Task<AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent>> connecting =
            ConnectAsync(
            host,
            "Owner");
        Task<LoginResponse> verifying = VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent>? connection = null;
        RpcException? connectionFailure = null;
        try
        {
            connection = await connecting;
        }
        catch (RpcException exception)
        {
            connectionFailure = exception;
        }

        using (connection)
        {
            await verifying;

            Assert.IsTrue(
                connectionFailure is null || connectionFailure
                    .StatusCode == StatusCode.Unauthenticated);
        }
    }

    [TestMethod]
    public async Task
    VerifyLoginCode_OldSessionReconnectsConcurrently_AuthorizesOnlyOneAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        Task<AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent>> connecting =
            ConnectAsync(
            host,
            "Owner");
        Task<LoginResponse> verifying = VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent>? connection = null;
        RpcException? connectionFailure = null;
        try
        {
            connection = await connecting;
        }
        catch (RpcException exception)
        {
            connectionFailure = exception;
        }

        using (connection)
        {
            LoginResponse result = await verifying;
            LoginResult expected =
                connection is null ? LoginResult.Success : LoginResult.AlreadySignedIn;

            Assert.AreEqual(expected, result.Result);
        }
    }

    [TestMethod]
    public async Task VerifyLoginCode_WriteFails_RollsBackSessionAndPreservesCodeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailSession ON dbo.Sessions AFTER INSERT AS
            THROW 51000, 'Simulated session write failure.', 1;
            """);

        await Assert.ThrowsAsync<RpcException>(() => VerifyAsync(host,
            pending.ChallengeToken, code));

        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        Assert.IsNotNull(await sessions.ValidateSessionAsync("Owner", CancellationToken.None));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailSession;");
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);
        Assert.AreEqual(LoginResult.Success, confirmed.Result);
    }

    private static async Task<(DateTime Expiration, string TokenHash)> PrepareRejectedSessionAsync(
        RecoveryTestHost host, string scenario)
    {
        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession session = await context.Sessions.Include(row => row.User)
            .SingleAsync(row => row.UserId == 1);
        if (scenario != "unknown")
        {
            session.SessionTokenHash = new SessionTokenProvider().Hash(SessionProbeToken);
        }
        switch (scenario)
        {
            case "revoked":
                session.State = DatabaseValues.SessionStates.Revoked;
                break;
            case "expired-state":
                session.State = DatabaseValues.SessionStates.Expired;
                break;
            case "idle-expired":
                host.Clock.Advance(TimeSpan.FromHours(1));
                break;
            case "inactive":
                session.User.State = DatabaseValues.AccountStates.Inactive;
                break;
            case "unsupported":
                await context.Database.ExecuteSqlRawAsync(
                    "ALTER TABLE dbo.Sessions DROP CONSTRAINT CK_Sessions_State");
                session.State = "Unsupported";
                break;
        }
        await context.SaveChangesAsync();
        return (session.ExpiresAt, session.SessionTokenHash);
    }

    private static async Task<AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent>>
        ConnectAsync(RecoveryTestHost host, string token)
    {
        var client = new Session.SessionClient(host.Channel);
        AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection =
            client.Connect(CreateHeaders(token), deadline: DateTime.UtcNow.AddSeconds(30));
        try
        {
            await connection.RequestStream.WriteAsync(new SessionClientEvent
            {
                ClientConnected = new ClientConnected()
            });
            await connection.ResponseStream.MoveNext(CancellationToken.None);
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static GameSessionDefinition CreateSessionGame()
    {
        return new GameSessionDefinition
        {
            GameId = 1, CaptureGoal = 1, TurnTimeSeconds = 30,
            Player = new GameSessionParticipant("user:1", "Owner", "Black"),
            Opponent = new GameSessionParticipant("user:2", "Other", "White")
        };
    }

    private static async Task DisconnectAsync(
        AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection)
    {
        await connection.RequestStream.CompleteAsync();
        await connection.ResponseStream.MoveNext(CancellationToken.None);
    }

    private static Metadata CreateHeaders(string token)
    {
        return new Metadata { { "authorization", "Bearer " + token } };
    }
}
