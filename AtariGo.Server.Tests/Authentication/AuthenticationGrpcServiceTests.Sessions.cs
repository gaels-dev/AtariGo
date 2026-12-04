using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Grpc.Core;
using AtariGo.Contracts;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Application.Games.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Tests.PasswordRecovery;
using AtariGo.Server.Tests.Games;
using AtariGo.Server.Security;
using StoredSession = AtariGo.Server.Data.Entities.Session;

namespace AtariGo.Server.Tests.Authentication;
public sealed partial class AuthenticationGrpcServiceTests
{
    private const string SessionProbeToken = "PRIVATE_SESSION_TOKEN";

    [TestMethod]
    [DataRow(true, "unknown", "does not match a stored session")]
    [DataRow(true, "revoked", "session was revoked")]
    [DataRow(true, "expired-state", "marked as expired")]
    [DataRow(true, "idle-expired", "no active presence connection")]
    [DataRow(true, "inactive", "account is inactive")]
    [DataRow(true, "unsupported", "unsupported state")]
    public async Task
        SessionAccess_RejectedState_ThrowsAsyncCallConnectAsyncHostSessionProbeTokenAsync(
        bool openConnection,
        string scenario,
        string expectedReason)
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
                using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> call = await ConnectAsync(
                    host,
                    SessionProbeToken);
            });
        }
        else
        {
            _ = await sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None);
        }

        (LogLevel level, string message, Exception? exception) = logs.Entries.Single(
            entry => entry.Message.StartsWith(
                "Session access rejected.",
                StringComparison.Ordinal));
        string operation = openConnection ? "OpenConnectionAsync" : "ValidateSessionAsync";
        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.AsNoTracking().SingleAsync(
            row => row.UserId == 1);
    }


    [TestMethod]
    [DataRow(true, "unknown", "does not match a stored session")]
    [DataRow(true, "revoked", "session was revoked")]
    [DataRow(true, "expired-state", "marked as expired")]
    [DataRow(true, "idle-expired", "no active presence connection")]
    [DataRow(true, "inactive", "account is inactive")]
    [DataRow(true, "unsupported", "unsupported state")]
    public async Task SessionAccess_RejectedState_MatchesFailureStatusCodeAsync(
        bool openConnection,
        string scenario,
        string expectedReason)
    {
        var expectedObservation = new List<object?>();
        var actualObservation = new List<object?>();
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        (DateTime expiration, string tokenHash) = await PrepareRejectedSessionAsync(host, scenario);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        if (openConnection)
        {
            RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(async () =>
            {
                using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> call = await ConnectAsync(
                    host,
                    SessionProbeToken);
            });
            {
                expectedObservation.Add((object? )(StatusCode.Unauthenticated));
                actualObservation.Add((object? )(failure.StatusCode));
            }
        }
        else
        {
            _ = await sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None);
        }

        (LogLevel level, string message, Exception? exception) = logs.Entries.Single(
            entry => entry.Message.StartsWith(
                "Session access rejected.",
                StringComparison.Ordinal));
        string operation = openConnection ? "OpenConnectionAsync" : "ValidateSessionAsync";
        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.AsNoTracking().SingleAsync(
            row => row.UserId == 1);
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    [DataRow(true, "unknown", "does not match a stored session")]
    [DataRow(true, "revoked", "session was revoked")]
    [DataRow(true, "expired-state", "marked as expired")]
    [DataRow(true, "idle-expired", "no active presence connection")]
    [DataRow(true, "inactive", "account is inactive")]
    [DataRow(true, "unsupported", "unsupported state")]
    public async Task SessionAccess_RejectedState_MatchesFailureStatusDetailAsync(
        bool openConnection,
        string scenario,
        string expectedReason)
    {
        var expectedObservation = new List<object?>();
        var actualObservation = new List<object?>();
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        (DateTime expiration, string tokenHash) = await PrepareRejectedSessionAsync(host, scenario);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        if (openConnection)
        {
            RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(async () =>
            {
                using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> call = await ConnectAsync(
                    host,
                    SessionProbeToken);
            });
            {
                expectedObservation.Add(
                    (object? )("The access could not be validated. Sign in again."));
                actualObservation.Add((object? )(failure.Status.Detail));
            }
        }
        else
        {
            _ = await sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None);
        }

        (LogLevel level, string message, Exception? exception) = logs.Entries.Single(
            entry => entry.Message.StartsWith(
                "Session access rejected.",
                StringComparison.Ordinal));
        string operation = openConnection ? "OpenConnectionAsync" : "ValidateSessionAsync";
        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.AsNoTracking().SingleAsync(
            row => row.UserId == 1);
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    [DataRow(true, "unknown", "does not match a stored session")]
    [DataRow(true, "revoked", "session was revoked")]
    [DataRow(true, "expired-state", "marked as expired")]
    [DataRow(true, "idle-expired", "no active presence connection")]
    [DataRow(true, "inactive", "account is inactive")]
    [DataRow(true, "unsupported", "unsupported state")]
    public async Task
        SessionAccess_RejectedState_OmitsTrailersGetValueGrpcFailureCodesTrailerKeyAsync(
        bool openConnection,
        string scenario,
        string expectedReason)
    {
        var actualObservation = new List<object?>();
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        (DateTime expiration, string tokenHash) = await PrepareRejectedSessionAsync(host, scenario);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        if (openConnection)
        {
            RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(async () =>
            {
                using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> call = await ConnectAsync(
                    host,
                    SessionProbeToken);
            });
            {
                actualObservation.Add(failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
            }
        }
        else
        {
            {
                _ = await sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None);
            }
        }

        (LogLevel level, string message, Exception? exception) = logs.Entries.Single(
            entry => entry.Message.StartsWith(
                "Session access rejected.",
                StringComparison.Ordinal));
        string operation = openConnection ? "OpenConnectionAsync" : "ValidateSessionAsync";
        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.AsNoTracking().SingleAsync(
            row => row.UserId == 1);
        Assert.IsTrue(actualObservation.All(value => value is null));
    }


    [TestMethod]
    [DataRow(false, "unknown", "does not match a stored session")]
    [DataRow(false, "revoked", "session was revoked")]
    [DataRow(false, "expired-state", "marked as expired")]
    [DataRow(false, "idle-expired", "no active presence connection")]
    [DataRow(false, "inactive", "account is inactive")]
    [DataRow(false, "unsupported", "unsupported state")]
    public async Task
        SessionAccess_RejectedState_OmitsValidateSessionAsyncSessionProbeTokenCancellationTokenNoneAsync(
        bool openConnection,
        string scenario,
        string expectedReason)
    {
        var actualObservation = new List<object?>();
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        (DateTime expiration, string tokenHash) = await PrepareRejectedSessionAsync(host, scenario);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        if (openConnection)
        {
            RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(async () =>
            {
                using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> call = await ConnectAsync(
                    host,
                    SessionProbeToken);
            });
            {
            }
        }
        else
        {
            {
                actualObservation.Add(
                    await sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None));
            }
        }

        (LogLevel level, string message, Exception? exception) = logs.Entries.Single(
            entry => entry.Message.StartsWith(
                "Session access rejected.",
                StringComparison.Ordinal));
        string operation = openConnection ? "OpenConnectionAsync" : "ValidateSessionAsync";
        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.AsNoTracking().SingleAsync(
            row => row.UserId == 1);
        Assert.IsTrue(actualObservation.All(value => value is null));
    }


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
    public async Task SessionAccess_RejectedState_MatchesLevelAsync(
        bool openConnection,
        string scenario,
        string expectedReason)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        (DateTime expiration, string tokenHash) = await PrepareRejectedSessionAsync(host, scenario);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        if (openConnection)
        {
            RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(async () =>
            {
                using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> call = await ConnectAsync(
                    host,
                    SessionProbeToken);
            });
        }
        else
        {
            _ = await sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None);
        }

        (LogLevel level, string message, Exception? exception) = logs.Entries.Single(
            entry => entry.Message.StartsWith(
                "Session access rejected.",
                StringComparison.Ordinal));
        {
            expectedObservation = (object? )(LogLevel.Warning);
            actualObservation = (object? )(level);
        }

        string operation = openConnection ? "OpenConnectionAsync" : "ValidateSessionAsync";
        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.AsNoTracking().SingleAsync(
            row => row.UserId == 1);
        Assert.AreEqual(expectedObservation, actualObservation);
    }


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
    public async Task SessionAccess_RejectedState_MatchesStoredExpiresAtAsync(
        bool openConnection,
        string scenario,
        string expectedReason)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        (DateTime expiration, string tokenHash) = await PrepareRejectedSessionAsync(host, scenario);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        if (openConnection)
        {
            RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(async () =>
            {
                using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> call = await ConnectAsync(
                    host,
                    SessionProbeToken);
            });
        }
        else
        {
            _ = await sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None);
        }

        (LogLevel level, string message, Exception? exception) = logs.Entries.Single(
            entry => entry.Message.StartsWith(
                "Session access rejected.",
                StringComparison.Ordinal));
        string operation = openConnection ? "OpenConnectionAsync" : "ValidateSessionAsync";
        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.AsNoTracking().SingleAsync(
            row => row.UserId == 1);
        {
            expectedObservation = (object? )(expiration);
            actualObservation = (object? )(stored.ExpiresAt);
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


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
    public async Task
        SessionAccess_RejectedState_AcceptsMessageContainsExpectedReasonStringComparisonAsync(
        bool openConnection,
        string scenario,
        string expectedReason)
    {
        bool? actualObservation = default !;
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        (DateTime expiration, string tokenHash) = await PrepareRejectedSessionAsync(host, scenario);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        if (openConnection)
        {
            RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(async () =>
            {
                using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> call = await ConnectAsync(
                    host,
                    SessionProbeToken);
            });
        }
        else
        {
            _ = await sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None);
        }

        (LogLevel level, string message, Exception? exception) = logs.Entries.Single(
            entry => entry.Message.StartsWith(
                "Session access rejected.",
                StringComparison.Ordinal));
        {
            actualObservation = message.Contains(expectedReason, StringComparison.Ordinal);
        }

        string operation = openConnection ? "OpenConnectionAsync" : "ValidateSessionAsync";
        {
        }

        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.AsNoTracking().SingleAsync(
            row => row.UserId == 1);
        Assert.IsTrue(actualObservation);
    }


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
    public async Task
        SessionAccess_RejectedState_AcceptsMessageContainsOperationStringComparisonAsync(
        bool openConnection,
        string scenario,
        string expectedReason)
    {
        bool? actualObservation = default !;
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        (DateTime expiration, string tokenHash) = await PrepareRejectedSessionAsync(host, scenario);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        if (openConnection)
        {
            RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(async () =>
            {
                using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> call = await ConnectAsync(
                    host,
                    SessionProbeToken);
            });
        }
        else
        {
            _ = await sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None);
        }

        (LogLevel level, string message, Exception? exception) = logs.Entries.Single(
            entry => entry.Message.StartsWith(
                "Session access rejected.",
                StringComparison.Ordinal));
        {
        }

        string operation = openConnection ? "OpenConnectionAsync" : "ValidateSessionAsync";
        {
            actualObservation = message.Contains(operation, StringComparison.Ordinal);
        }

        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.AsNoTracking().SingleAsync(
            row => row.UserId == 1);
        Assert.IsTrue(actualObservation);
    }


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
    public async Task
        SessionAccess_RejectedState_RejectsMessageContainsSessionProbeTokenStringComparisonAsync(
        bool openConnection,
        string scenario,
        string expectedReason)
    {
        bool? actualObservation = default !;
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        (DateTime expiration, string tokenHash) = await PrepareRejectedSessionAsync(host, scenario);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        if (openConnection)
        {
            RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(async () =>
            {
                using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> call = await ConnectAsync(
                    host,
                    SessionProbeToken);
            });
        }
        else
        {
            _ = await sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None);
        }

        (LogLevel level, string message, Exception? exception) = logs.Entries.Single(
            entry => entry.Message.StartsWith(
                "Session access rejected.",
                StringComparison.Ordinal));
        string operation = openConnection ? "OpenConnectionAsync" : "ValidateSessionAsync";
        {
            actualObservation = message.Contains(SessionProbeToken, StringComparison.Ordinal);
        }

        {
        }

        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.AsNoTracking().SingleAsync(
            row => row.UserId == 1);
        Assert.IsFalse(actualObservation);
    }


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
    public async Task
        SessionAccess_RejectedState_RejectsMessageContainsTokenHashStringComparisonAsync(
        bool openConnection,
        string scenario,
        string expectedReason)
    {
        bool? actualObservation = default !;
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        (DateTime expiration, string tokenHash) = await PrepareRejectedSessionAsync(host, scenario);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        if (openConnection)
        {
            RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(async () =>
            {
                using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> call = await ConnectAsync(
                    host,
                    SessionProbeToken);
            });
        }
        else
        {
            _ = await sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None);
        }

        (LogLevel level, string message, Exception? exception) = logs.Entries.Single(
            entry => entry.Message.StartsWith(
                "Session access rejected.",
                StringComparison.Ordinal));
        string operation = openConnection ? "OpenConnectionAsync" : "ValidateSessionAsync";
        {
        }

        {
            actualObservation = message.Contains(tokenHash, StringComparison.Ordinal);
        }

        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.AsNoTracking().SingleAsync(
            row => row.UserId == 1);
        Assert.IsFalse(actualObservation);
    }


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
    public async Task SessionAccess_RejectedState_OmitsException7Async(
        bool openConnection,
        string scenario,
        string expectedReason)
    {
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        (DateTime expiration, string tokenHash) = await PrepareRejectedSessionAsync(host, scenario);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        if (openConnection)
        {
            RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(async () =>
            {
                using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> call = await ConnectAsync(
                    host,
                    SessionProbeToken);
            });
        }
        else
        {
            _ = await sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None);
        }

        (LogLevel level, string message, Exception? exception) = logs.Entries.Single(
            entry => entry.Message.StartsWith(
                "Session access rejected.",
                StringComparison.Ordinal));
        string operation = openConnection ? "OpenConnectionAsync" : "ValidateSessionAsync";
        Assert.IsNull(exception);
        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.AsNoTracking().SingleAsync(
            row => row.UserId == 1);
    }


    [TestMethod]
    [DataRow(false, "MatchesIdentityIsNotNull")]
    [DataRow(true, "MatchesIdentityIsNotNull")]
    [DataRow(false, "MatchesOpenedIsNotNull")]
    [DataRow(true, "MatchesOpenedIsNotNull")]
    [DataRow(false, "MatchesAfterExpiresAt")]
    [DataRow(true, "MatchesAfterExpiresAt")]
    [DataRow(false, "MatchesSessionAccessRejectedStringComparison")]
    [DataRow(true, "MatchesSessionAccessRejectedStringComparison")]
    public async Task SessionAccess_ExpiryBoundary_MatchesExpectedValuesAsync(
        bool connected,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession stored = await context.Sessions.SingleAsync(row => row.UserId == 1);
        ISessionConnectionRegistry registry = host.Services.GetRequiredService<ISessionConnectionRegistry>(
            );
        using SessionConnectionLease? presence = connected ? registry.Register(
            new SessionConnectionInfo(stored.SessionId, 1, "Owner")) : null;
        host.Clock.Advance(TimeSpan.FromHours(1));
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        SessionIdentity? identity = await sessions.ValidateSessionAsync(
            "Owner",
            CancellationToken.None);
        SessionConnectionInfo? opened = await sessions.OpenConnectionAsync(
            "Owner",
            CancellationToken.None);
        observations["MatchesIdentityIsNotNull"] = (
            (object? )(connected),
            (object? )(identity is not null));
        observations["MatchesOpenedIsNotNull"] = (
            (object? )(connected),
            (object? )(opened is not null));
        StoredSession after = await context.Sessions.AsNoTracking().SingleAsync(
            row => row.UserId == 1);
        observations["MatchesAfterExpiresAt"] = (
            (object? )(connected ? host.Clock.GetUtcNow().UtcDateTime.AddHours(
                1) : stored.ExpiresAt),
            (object? )(after.ExpiresAt));
        observations["MatchesSessionAccessRejectedStringComparison"] = (
            (object? )(connected ? 0 : 2),
            (object? )(logs.Entries.Count(
                entry => entry.Message.StartsWith(
                    "Session access rejected.",
                    StringComparison.Ordinal))));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        SessionAccess_DatabaseFailure_ThrowsAsyncValidateSessionAsyncSessionProbeTokenCancellationTokenAsync()
    {
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("DROP TABLE dbo.Sessions");
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(
            () => sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None));
        _ = logs.Entries.Any(
            entry => entry.Message.StartsWith(
                "Session access rejected.",
                StringComparison.Ordinal));
    }


    [TestMethod]
    public async Task
        SessionAccess_DatabaseFailure_RejectsSessionAccessRejectedStringComparisonAsync()
    {
        using var logs = new GameStreamLogProvider();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync(logs);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("DROP TABLE dbo.Sessions");
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        await ExceptionRecorder.RecordAsync<Microsoft.Data.SqlClient.SqlException>(
            () => sessions.ValidateSessionAsync(SessionProbeToken, CancellationToken.None));
        Assert.IsFalse(
            logs.Entries.Any(
                entry => entry.Message.StartsWith(
                    "Session access rejected.",
                    StringComparison.Ordinal)));
    }


    [TestMethod]
    public async Task
        Logout_ActiveSession_ThrowsAsyncResponseStreamMoveNextCancellationTokenNoneAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> presence = await ConnectAsync(
            host,
            "Owner");
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        GameSessionDefinition definition = CreateSessionGame();
        using GameSessionConnection player = games.Connect(definition);
        using GameSessionConnection opponent = games.Connect(
            definition with { Player = definition.Opponent, Opponent = definition.Player });
        var sessions = new Session.SessionClient(host.Channel);
        await sessions.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => presence.ResponseStream.MoveNext(CancellationToken.None));
        _ = games.IsCurrent(player);
        _ = games.IsCurrent(opponent);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService service = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await service.ValidateSessionAsync("Owner", CancellationToken.None);
        _ = await service.ValidateSessionAsync("Other", CancellationToken.None);
        await sessions.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
    }


    [TestMethod]
    public async Task Logout_ActiveSession_MatchesFailureStatusCodeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> presence = await ConnectAsync(
            host,
            "Owner");
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        GameSessionDefinition definition = CreateSessionGame();
        using GameSessionConnection player = games.Connect(definition);
        using GameSessionConnection opponent = games.Connect(
            definition with { Player = definition.Opponent, Opponent = definition.Player });
        var sessions = new Session.SessionClient(host.Channel);
        await sessions.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => presence.ResponseStream.MoveNext(CancellationToken.None));
        Assert.AreEqual(StatusCode.Unauthenticated, failure.StatusCode);
        _ = games.IsCurrent(player);
        _ = games.IsCurrent(opponent);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService service = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await service.ValidateSessionAsync("Owner", CancellationToken.None);
        _ = await service.ValidateSessionAsync("Other", CancellationToken.None);
        await sessions.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
    }


    [TestMethod]
    [DataRow("OmitsTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow("OmitsValidateSessionAsyncOwnerCancellationTokenNone")]
    public async Task Logout_ActiveSession_OmitsExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, object?>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> presence = await ConnectAsync(
            host,
            "Owner");
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        GameSessionDefinition definition = CreateSessionGame();
        using GameSessionConnection player = games.Connect(definition);
        using GameSessionConnection opponent = games.Connect(
            definition with { Player = definition.Opponent, Opponent = definition.Player });
        var sessions = new Session.SessionClient(host.Channel);
        await sessions.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => presence.ResponseStream.MoveNext(CancellationToken.None));
        observations["OmitsTrailersGetValueGrpcFailureCodesTrailerKey"] = failure.Trailers.GetValue(
            GrpcFailureCodes.TrailerKey);
        _ = games.IsCurrent(player);
        _ = games.IsCurrent(opponent);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService service = scope.ServiceProvider.GetRequiredService<ISessionService>();
        observations["OmitsValidateSessionAsyncOwnerCancellationTokenNone"] = await service.ValidateSessionAsync(
            "Owner",
            CancellationToken.None);
        _ = await service.ValidateSessionAsync("Other", CancellationToken.None);
        await sessions.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        object? actualObservation = observations[observationName];
        Assert.IsNull(actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsPlayerIsRevoked")]
    [DataRow("AcceptsGamesIsCurrentOpponent")]
    public async Task Logout_ActiveSession_AcceptsExpectedConditionsAsync(string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> presence = await ConnectAsync(
            host,
            "Owner");
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        GameSessionDefinition definition = CreateSessionGame();
        using GameSessionConnection player = games.Connect(definition);
        using GameSessionConnection opponent = games.Connect(
            definition with { Player = definition.Opponent, Opponent = definition.Player });
        var sessions = new Session.SessionClient(host.Channel);
        await sessions.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => presence.ResponseStream.MoveNext(CancellationToken.None));
        observations["AcceptsPlayerIsRevoked"] = player.IsRevoked;
        _ = games.IsCurrent(player);
        observations["AcceptsGamesIsCurrentOpponent"] = games.IsCurrent(opponent);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService service = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await service.ValidateSessionAsync("Owner", CancellationToken.None);
        _ = await service.ValidateSessionAsync("Other", CancellationToken.None);
        await sessions.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task Logout_ActiveSession_RejectsGamesIsCurrentPlayerAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> presence = await ConnectAsync(
            host,
            "Owner");
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        GameSessionDefinition definition = CreateSessionGame();
        using GameSessionConnection player = games.Connect(definition);
        using GameSessionConnection opponent = games.Connect(
            definition with { Player = definition.Opponent, Opponent = definition.Player });
        var sessions = new Session.SessionClient(host.Channel);
        await sessions.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => presence.ResponseStream.MoveNext(CancellationToken.None));
        Assert.IsFalse(games.IsCurrent(player));
        _ = games.IsCurrent(opponent);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService service = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await service.ValidateSessionAsync("Owner", CancellationToken.None);
        _ = await service.ValidateSessionAsync("Other", CancellationToken.None);
        await sessions.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
    }


    [TestMethod]
    public async Task Logout_ActiveSession_HasValidateSessionAsyncOtherCancellationTokenNoneAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> presence = await ConnectAsync(
            host,
            "Owner");
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        GameSessionDefinition definition = CreateSessionGame();
        using GameSessionConnection player = games.Connect(definition);
        using GameSessionConnection opponent = games.Connect(
            definition with { Player = definition.Opponent, Opponent = definition.Player });
        var sessions = new Session.SessionClient(host.Channel);
        await sessions.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => presence.ResponseStream.MoveNext(CancellationToken.None));
        _ = games.IsCurrent(player);
        _ = games.IsCurrent(opponent);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService service = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await service.ValidateSessionAsync("Owner", CancellationToken.None);
        Assert.IsNotNull(await service.ValidateSessionAsync("Other", CancellationToken.None));
        await sessions.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
    }


    [TestMethod]
    [DataRow("MatchesDeniedResult")]
    [DataRow("MatchesDeniedSessionToken")]
    [DataRow("MatchesHostEmailCodesCount")]
    [DataRow("MatchesConfirmedResult")]
    public async Task Login_ConnectedAccount_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await LoginAsync(host);
        observations["MatchesDeniedResult"] = (
            (object? )(LoginResult.AlreadySignedIn),
            (object? )(denied.Result));
        observations["MatchesDeniedSessionToken"] = (
            (object? )(string.Empty),
            (object? )(denied.SessionToken));
        observations["MatchesHostEmailCodesCount"] = (
            (object? )(0),
            (object? )(host.Email.Codes.Count));
        host.Email.ExpectedRecipient = "Other@example.test";
        LoginResponse other = await LoginAsync(host, "Other");
        LoginResponse confirmed = await VerifyAsync(
            host,
            other.ChallengeToken,
            host.Email.Codes.Last());
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> second = await ConnectAsync(
            host,
            confirmed.SessionToken);
        observations["MatchesConfirmedResult"] = (
            (object? )(LoginResult.Success),
            (object? )(confirmed.Result));
        _ = host.Services.GetRequiredService<ISessionConnectionRegistry>().IsUserConnected(1);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        Login_ConnectedAccount_AcceptsServicesGetRequiredServiceISessionConnectionRegistryIsUserAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await LoginAsync(host);
        host.Email.ExpectedRecipient = "Other@example.test";
        LoginResponse other = await LoginAsync(host, "Other");
        LoginResponse confirmed = await VerifyAsync(
            host,
            other.ChallengeToken,
            host.Email.Codes.Last());
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> second = await ConnectAsync(
            host,
            confirmed.SessionToken);
        Assert.IsTrue(
            host.Services.GetRequiredService<ISessionConnectionRegistry>().IsUserConnected(1));
    }


    [TestMethod]
    [DataRow("MatchesDeniedResult")]
    [DataRow("MatchesConfirmedResult")]
    [DataRow("MatchesHostEmailCodesCount")]
    public async Task VerifyLoginCode_AccountConnectsAfterChallenge_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await VerifyAsync(host, pending.ChallengeToken, code);
        observations["MatchesDeniedResult"] = (
            (object? )(LoginResult.AlreadySignedIn),
            (object? )(denied.Result));
        {
            await connection.RequestStream.CompleteAsync();
            _ = await connection.ResponseStream.MoveNext(CancellationToken.None);
        }

        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);
        observations["MatchesConfirmedResult"] = (
            (object? )(LoginResult.Success),
            (object? )(confirmed.Result));
        observations["MatchesHostEmailCodesCount"] = (
            (object? )(1),
            (object? )(host.Email.Codes.Count));
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> current = await ConnectAsync(
            host,
            confirmed.SessionToken);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        VerifyLoginCode_AccountConnectsAfterChallenge_RejectsResponseStreamMoveNextCancellationTokenNoneAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await VerifyAsync(host, pending.ChallengeToken, code);
        {
            await connection.RequestStream.CompleteAsync();
            Assert.IsFalse(await connection.ResponseStream.MoveNext(CancellationToken.None));
        }

        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> current = await ConnectAsync(
            host,
            confirmed.SessionToken);
    }


    [TestMethod]
    [DataRow(true)]
    public async Task
        Login_PreviousClientLeaves_ThrowsAsyncResponseStreamMoveNextCancellationTokenNoneAsync(
        bool logsOut)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        if (logsOut)
        {
            var client = new Session.SessionClient(host.Channel);
            await client.LogoutAsync(
                new LogoutRequest(),
                CreateHeaders("Owner"),
                DateTime.UtcNow.AddSeconds(30));
            RpcException revoked = await Assert.ThrowsAsync<RpcException>(
                () => connection.ResponseStream.MoveNext(CancellationToken.None));
        }
        else
        {
            {
                await connection.RequestStream.CompleteAsync();
                _ = await connection.ResponseStream.MoveNext(CancellationToken.None);
            }
        }

        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection oldGame = games.Connect(CreateSessionGame());
        LoginResponse pending = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        _ = games.IsCurrent(oldGame);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await sessions.ValidateSessionAsync("Owner", CancellationToken.None);
        _ = await sessions.ValidateSessionAsync(confirmed.SessionToken, CancellationToken.None);
        RpcException denied = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ConnectAsync(host, "Owner"));
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> current = await ConnectAsync(
            host,
            confirmed.SessionToken);
        using GameSessionConnection newGame = games.Connect(CreateSessionGame());
        var logout = new Session.SessionClient(host.Channel);
        await logout.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        _ = games.IsCurrent(newGame);
    }


    [TestMethod]
    [DataRow(true)]
    public async Task
        Login_PreviousClientLeaves_OmitsTrailersGetValueGrpcFailureCodesTrailerKeyAsync(
        bool logsOut)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        if (logsOut)
        {
            var client = new Session.SessionClient(host.Channel);
            await client.LogoutAsync(
                new LogoutRequest(),
                CreateHeaders("Owner"),
                DateTime.UtcNow.AddSeconds(30));
            RpcException revoked = await ExceptionRecorder.RecordAsync<RpcException>(
                () => connection.ResponseStream.MoveNext(CancellationToken.None));
            Assert.IsNull(revoked.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        }
        else
        {
            {
                await connection.RequestStream.CompleteAsync();
                _ = await connection.ResponseStream.MoveNext(CancellationToken.None);
            }
        }

        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection oldGame = games.Connect(CreateSessionGame());
        LoginResponse pending = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        _ = games.IsCurrent(oldGame);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await sessions.ValidateSessionAsync("Owner", CancellationToken.None);
        _ = await sessions.ValidateSessionAsync(confirmed.SessionToken, CancellationToken.None);
        RpcException denied = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ConnectAsync(host, "Owner"));
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> current = await ConnectAsync(
            host,
            confirmed.SessionToken);
        using GameSessionConnection newGame = games.Connect(CreateSessionGame());
        var logout = new Session.SessionClient(host.Channel);
        await logout.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        _ = games.IsCurrent(newGame);
    }


    [TestMethod]
    [DataRow(false)]
    public async Task
        Login_PreviousClientLeaves_RejectsResponseStreamMoveNextCancellationTokenNoneAsync(
        bool logsOut)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        if (logsOut)
        {
            var client = new Session.SessionClient(host.Channel);
            await client.LogoutAsync(
                new LogoutRequest(),
                CreateHeaders("Owner"),
                DateTime.UtcNow.AddSeconds(30));
            RpcException revoked = await ExceptionRecorder.RecordAsync<RpcException>(
                () => connection.ResponseStream.MoveNext(CancellationToken.None));
        }
        else
        {
            {
                await connection.RequestStream.CompleteAsync();
                Assert.IsFalse(await connection.ResponseStream.MoveNext(CancellationToken.None));
            }
        }

        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection oldGame = games.Connect(CreateSessionGame());
        LoginResponse pending = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        _ = games.IsCurrent(oldGame);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await sessions.ValidateSessionAsync("Owner", CancellationToken.None);
        _ = await sessions.ValidateSessionAsync(confirmed.SessionToken, CancellationToken.None);
        RpcException denied = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ConnectAsync(host, "Owner"));
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> current = await ConnectAsync(
            host,
            confirmed.SessionToken);
        using GameSessionConnection newGame = games.Connect(CreateSessionGame());
        var logout = new Session.SessionClient(host.Channel);
        await logout.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        _ = games.IsCurrent(newGame);
    }


    [TestMethod]
    [DataRow(false, "MatchesConfirmedResult")]
    [DataRow(true, "MatchesConfirmedResult")]
    [DataRow(false, "MatchesDeniedStatusCode")]
    [DataRow(true, "MatchesDeniedStatusCode")]
    public async Task Login_PreviousClientLeaves_MatchesExpectedValuesAsync(
        bool logsOut,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        if (logsOut)
        {
            var client = new Session.SessionClient(host.Channel);
            await client.LogoutAsync(
                new LogoutRequest(),
                CreateHeaders("Owner"),
                DateTime.UtcNow.AddSeconds(30));
            RpcException revoked = await ExceptionRecorder.RecordAsync<RpcException>(
                () => connection.ResponseStream.MoveNext(CancellationToken.None));
        }
        else
        {
            {
                await connection.RequestStream.CompleteAsync();
                _ = await connection.ResponseStream.MoveNext(CancellationToken.None);
            }
        }

        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection oldGame = games.Connect(CreateSessionGame());
        LoginResponse pending = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        observations["MatchesConfirmedResult"] = (
            (object? )(LoginResult.Success),
            (object? )(confirmed.Result));
        _ = games.IsCurrent(oldGame);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await sessions.ValidateSessionAsync("Owner", CancellationToken.None);
        _ = await sessions.ValidateSessionAsync(confirmed.SessionToken, CancellationToken.None);
        RpcException denied = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ConnectAsync(host, "Owner"));
        observations["MatchesDeniedStatusCode"] = (
            (object? )(StatusCode.Unauthenticated),
            (object? )(denied.StatusCode));
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> current = await ConnectAsync(
            host,
            confirmed.SessionToken);
        using GameSessionConnection newGame = games.Connect(CreateSessionGame());
        var logout = new Session.SessionClient(host.Channel);
        await logout.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        _ = games.IsCurrent(newGame);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(false, "AcceptsOldGameIsRevoked")]
    [DataRow(true, "AcceptsOldGameIsRevoked")]
    [DataRow(false, "AcceptsGamesIsCurrentNewGame")]
    [DataRow(true, "AcceptsGamesIsCurrentNewGame")]
    public async Task Login_PreviousClientLeaves_AcceptsExpectedConditionsAsync(
        bool logsOut,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        if (logsOut)
        {
            var client = new Session.SessionClient(host.Channel);
            await client.LogoutAsync(
                new LogoutRequest(),
                CreateHeaders("Owner"),
                DateTime.UtcNow.AddSeconds(30));
            RpcException revoked = await ExceptionRecorder.RecordAsync<RpcException>(
                () => connection.ResponseStream.MoveNext(CancellationToken.None));
        }
        else
        {
            {
                await connection.RequestStream.CompleteAsync();
                _ = await connection.ResponseStream.MoveNext(CancellationToken.None);
            }
        }

        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection oldGame = games.Connect(CreateSessionGame());
        LoginResponse pending = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        observations["AcceptsOldGameIsRevoked"] = oldGame.IsRevoked;
        _ = games.IsCurrent(oldGame);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await sessions.ValidateSessionAsync("Owner", CancellationToken.None);
        _ = await sessions.ValidateSessionAsync(confirmed.SessionToken, CancellationToken.None);
        RpcException denied = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ConnectAsync(host, "Owner"));
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> current = await ConnectAsync(
            host,
            confirmed.SessionToken);
        using GameSessionConnection newGame = games.Connect(CreateSessionGame());
        var logout = new Session.SessionClient(host.Channel);
        await logout.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        observations["AcceptsGamesIsCurrentNewGame"] = games.IsCurrent(newGame);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow(false, "RejectsGamesIsCurrentOldGame")]
    [DataRow(true, "RejectsGamesIsCurrentOldGame")]
    [DataRow(false, "RejectsNewGameIsRevoked")]
    [DataRow(true, "RejectsNewGameIsRevoked")]
    public async Task Login_PreviousClientLeaves_RejectsExpectedConditions6Async(
        bool logsOut,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        if (logsOut)
        {
            var client = new Session.SessionClient(host.Channel);
            await client.LogoutAsync(
                new LogoutRequest(),
                CreateHeaders("Owner"),
                DateTime.UtcNow.AddSeconds(30));
            RpcException revoked = await ExceptionRecorder.RecordAsync<RpcException>(
                () => connection.ResponseStream.MoveNext(CancellationToken.None));
        }
        else
        {
            {
                await connection.RequestStream.CompleteAsync();
                _ = await connection.ResponseStream.MoveNext(CancellationToken.None);
            }
        }

        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection oldGame = games.Connect(CreateSessionGame());
        LoginResponse pending = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        observations["RejectsGamesIsCurrentOldGame"] = games.IsCurrent(oldGame);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await sessions.ValidateSessionAsync("Owner", CancellationToken.None);
        _ = await sessions.ValidateSessionAsync(confirmed.SessionToken, CancellationToken.None);
        RpcException denied = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ConnectAsync(host, "Owner"));
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> current = await ConnectAsync(
            host,
            confirmed.SessionToken);
        using GameSessionConnection newGame = games.Connect(CreateSessionGame());
        var logout = new Session.SessionClient(host.Channel);
        await logout.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        observations["RejectsNewGameIsRevoked"] = newGame.IsRevoked;
        _ = games.IsCurrent(newGame);
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task
        Login_PreviousClientLeaves_OmitsValidateSessionAsyncOwnerCancellationTokenNone7Async(
        bool logsOut)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        if (logsOut)
        {
            var client = new Session.SessionClient(host.Channel);
            await client.LogoutAsync(
                new LogoutRequest(),
                CreateHeaders("Owner"),
                DateTime.UtcNow.AddSeconds(30));
            RpcException revoked = await ExceptionRecorder.RecordAsync<RpcException>(
                () => connection.ResponseStream.MoveNext(CancellationToken.None));
        }
        else
        {
            {
                await connection.RequestStream.CompleteAsync();
                _ = await connection.ResponseStream.MoveNext(CancellationToken.None);
            }
        }

        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection oldGame = games.Connect(CreateSessionGame());
        LoginResponse pending = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        _ = games.IsCurrent(oldGame);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        Assert.IsNull(await sessions.ValidateSessionAsync("Owner", CancellationToken.None));
        _ = await sessions.ValidateSessionAsync(confirmed.SessionToken, CancellationToken.None);
        RpcException denied = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ConnectAsync(host, "Owner"));
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> current = await ConnectAsync(
            host,
            confirmed.SessionToken);
        using GameSessionConnection newGame = games.Connect(CreateSessionGame());
        var logout = new Session.SessionClient(host.Channel);
        await logout.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        _ = games.IsCurrent(newGame);
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Login_PreviousClientLeaves_HasConfirmedSessionTokenCancellationTokenNoneAsync(
        bool logsOut)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        if (logsOut)
        {
            var client = new Session.SessionClient(host.Channel);
            await client.LogoutAsync(
                new LogoutRequest(),
                CreateHeaders("Owner"),
                DateTime.UtcNow.AddSeconds(30));
            RpcException revoked = await ExceptionRecorder.RecordAsync<RpcException>(
                () => connection.ResponseStream.MoveNext(CancellationToken.None));
        }
        else
        {
            {
                await connection.RequestStream.CompleteAsync();
                _ = await connection.ResponseStream.MoveNext(CancellationToken.None);
            }
        }

        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection oldGame = games.Connect(CreateSessionGame());
        LoginResponse pending = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        _ = games.IsCurrent(oldGame);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await sessions.ValidateSessionAsync("Owner", CancellationToken.None);
        Assert.IsNotNull(
            await sessions.ValidateSessionAsync(confirmed.SessionToken, CancellationToken.None));
        RpcException denied = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ConnectAsync(host, "Owner"));
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> current = await ConnectAsync(
            host,
            confirmed.SessionToken);
        using GameSessionConnection newGame = games.Connect(CreateSessionGame());
        var logout = new Session.SessionClient(host.Channel);
        await logout.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        _ = games.IsCurrent(newGame);
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Login_PreviousClientLeaves_ThrowsAsyncConnectAsyncHostOwner9Async(
        bool logsOut)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        if (logsOut)
        {
            var client = new Session.SessionClient(host.Channel);
            await client.LogoutAsync(
                new LogoutRequest(),
                CreateHeaders("Owner"),
                DateTime.UtcNow.AddSeconds(30));
            RpcException revoked = await ExceptionRecorder.RecordAsync<RpcException>(
                () => connection.ResponseStream.MoveNext(CancellationToken.None));
        }
        else
        {
            {
                await connection.RequestStream.CompleteAsync();
                _ = await connection.ResponseStream.MoveNext(CancellationToken.None);
            }
        }

        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection oldGame = games.Connect(CreateSessionGame());
        LoginResponse pending = await LoginAsync(host);
        LoginResponse confirmed = await VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        _ = games.IsCurrent(oldGame);
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await sessions.ValidateSessionAsync("Owner", CancellationToken.None);
        _ = await sessions.ValidateSessionAsync(confirmed.SessionToken, CancellationToken.None);
        RpcException denied = await Assert.ThrowsAsync<RpcException>(
            () => ConnectAsync(host, "Owner"));
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> current = await ConnectAsync(
            host,
            confirmed.SessionToken);
        using GameSessionConnection newGame = games.Connect(CreateSessionGame());
        var logout = new Session.SessionClient(host.Channel);
        await logout.LogoutAsync(
            new LogoutRequest(),
            CreateHeaders("Owner"),
            DateTime.UtcNow.AddSeconds(30));
        _ = games.IsCurrent(newGame);
    }


    [TestMethod]
    public async Task
        Connect_TransientDisconnect_RejectsResponseStreamMoveNextCancellationTokenNoneAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        {
            await connection.RequestStream.CompleteAsync();
            Assert.IsFalse(await connection.ResponseStream.MoveNext(CancellationToken.None));
        }

        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected = await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await LoginAsync(host);
    }


    [TestMethod]
    [DataRow("MatchesDeniedResult")]
    [DataRow("MatchesHostEmailCodesCount")]
    public async Task Connect_TransientDisconnect_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = await ConnectAsync(
            host,
            "Owner");
        {
            await connection.RequestStream.CompleteAsync();
            _ = await connection.ResponseStream.MoveNext(CancellationToken.None);
        }

        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected = await ConnectAsync(
            host,
            "Owner");
        LoginResponse denied = await LoginAsync(host);
        observations["MatchesDeniedResult"] = (
            (object? )(LoginResult.AlreadySignedIn),
            (object? )(denied.Result));
        observations["MatchesHostEmailCodesCount"] = (
            (object? )(0),
            (object? )(host.Email.Codes.Count));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        VerifyLoginCode_ConcurrentAttempts_AcceptsResultResultLoginResultSuccessAsync()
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
        _ = await context.Sessions.CountAsync(
            session => session.UserId == 1 && session.State == "Active");
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        int validTokens = 0;
        foreach (LoginResponse result in results)
        {
            if (await sessions.ValidateSessionAsync(
                result.SessionToken,
                CancellationToken.None)is not null)
            {
                validTokens++;
            }
        }
    }


    [TestMethod]
    [DataRow("MatchesUserIdSessionStateActive")]
    [DataRow("MatchesValidTokens")]
    public async Task VerifyLoginCode_ConcurrentAttempts_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse first = await LoginAsync(host);
        string firstCode = host.Email.Codes.Last();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        LoginResponse second = await LoginAsync(host);
        string secondCode = host.Email.Codes.Last();
        LoginResponse[] results = await Task.WhenAll(
            VerifyAsync(host, first.ChallengeToken, firstCode),
            VerifyAsync(host, second.ChallengeToken, secondCode));
        _ = results.All(result => result.Result == LoginResult.Success);
        await using AtariGoDbContext context = host.Database.CreateContext();
        observations["MatchesUserIdSessionStateActive"] = (
            (object? )(1),
            (object? )(await context.Sessions.CountAsync(
                session => session.UserId == 1 && session.State == "Active")));
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        int validTokens = 0;
        foreach (LoginResponse result in results)
        {
            if (await sessions.ValidateSessionAsync(
                result.SessionToken,
                CancellationToken.None)is not null)
            {
                validTokens++;
            }
        }

        observations["MatchesValidTokens"] = ((object? )(1), (object? )(validTokens));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesExceptionStatusCode")]
    [DataRow("MatchesResultResult")]
    public async Task VerifyLoginCode_OldSessionReconnectsConcurrently_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        Task<AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent>> connecting = ConnectAsync(
            host,
            "Owner");
        Task<LoginResponse> verifying = VerifyAsync(
            host,
            pending.ChallengeToken,
            host.Email.Codes.Last());
        AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent>? connection = null;
        try
        {
            connection = await connecting;
        }
        catch (RpcException exception)
        {
            observations["MatchesExceptionStatusCode"] = (
                (object? )(StatusCode.Unauthenticated),
                (object? )(exception.StatusCode));
        }

        using (connection)
        {
            LoginResponse result = await verifying;
            LoginResult expected = connection is null ? LoginResult.Success : LoginResult.AlreadySignedIn;
            observations["MatchesResultResult"] = ((object? )(expected), (object? )(result.Result));
        }

        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task VerifyLoginCode_WriteFails_ThrowsAsyncHostPendingChallengeTokenCodeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailSession ON dbo.Sessions AFTER INSERT AS
            THROW 51000, 'Simulated session write failure.', 1;
            """);
        await Assert.ThrowsAsync<RpcException>(
            () => VerifyAsync(host, pending.ChallengeToken, code));
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await sessions.ValidateSessionAsync("Owner", CancellationToken.None);
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailSession;");
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);
    }


    [TestMethod]
    public async Task
        VerifyLoginCode_WriteFails_HasValidateSessionAsyncOwnerCancellationTokenNoneAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailSession ON dbo.Sessions AFTER INSERT AS
            THROW 51000, 'Simulated session write failure.', 1;
            """);
        await ExceptionRecorder.RecordAsync<RpcException>(
            () => VerifyAsync(host, pending.ChallengeToken, code));
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        Assert.IsNotNull(await sessions.ValidateSessionAsync("Owner", CancellationToken.None));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailSession;");
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);
    }


    [TestMethod]
    public async Task VerifyLoginCode_WriteFails_MatchesConfirmedResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        LoginResponse pending = await LoginAsync(host);
        string code = host.Email.Codes.Last();
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailSession ON dbo.Sessions AFTER INSERT AS
            THROW 51000, 'Simulated session write failure.', 1;
            """);
        await ExceptionRecorder.RecordAsync<RpcException>(
            () => VerifyAsync(host, pending.ChallengeToken, code));
        using IServiceScope scope = host.Services.CreateScope();
        ISessionService sessions = scope.ServiceProvider.GetRequiredService<ISessionService>();
        _ = await sessions.ValidateSessionAsync("Owner", CancellationToken.None);
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailSession;");
        LoginResponse confirmed = await VerifyAsync(host, pending.ChallengeToken, code);
        Assert.AreEqual(LoginResult.Success, confirmed.Result);
    }


    private static async Task<(DateTime Expiration, string TokenHash)> PrepareRejectedSessionAsync(
        RecoveryTestHost host,
        string scenario)
    {
        await using AtariGoDbContext context = host.Database.CreateContext();
        StoredSession session = await context.Sessions.Include(row => row.User).SingleAsync(
            row => row.UserId == 1);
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
        ConnectAsync(
        RecoveryTestHost host,
        string token)
    {
        var client = new Session.SessionClient(host.Channel);
        AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection = client.Connect(
            CreateHeaders(token),
            deadline: DateTime.UtcNow.AddSeconds(30));
        try
        {
            await connection.RequestStream.WriteAsync(
                new SessionClientEvent { ClientConnected = new ClientConnected() });
            if (!await connection.ResponseStream.MoveNext(
                CancellationToken.None) || connection.ResponseStream.Current.FriendPresenceSnapshot is null)
            {
                throw new InvalidOperationException(
                    "The initial presence snapshot was not received.");
            }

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
            GameId = 1,
            CaptureGoal = 1,
            TurnTimeSeconds = 30,
            Player = new GameSessionParticipant("user:1", "Owner", "Black"),
            Opponent = new GameSessionParticipant("user:2", "Other", "White")
        };
    }


    private static Metadata CreateHeaders(string token)
    {
        return new Metadata
        {
            {
                "authorization",
                "Bearer " + token
            }
        };
    }
}