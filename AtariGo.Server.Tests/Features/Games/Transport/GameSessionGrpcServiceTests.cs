using System.Net;

using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Server.Tests.Support;
using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Contracts;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Features.Games.Transport;

using GameSessionSnapshot = AtariGo.Contracts.GameSessionSnapshot;
using ProtoChatRejectionReason = AtariGo.Contracts.ChatMessageRejectionReason;

namespace AtariGo.Server.Tests.Features.Games.Transport;

[TestClass]
[TestCategory("Integration")]
public sealed partial class GameSessionGrpcServiceTests
{
    [TestMethod]
    [DataRow("missing", "registered credential is missing")]
    [DataRow("duplicate-user", "more than once")]
    [DataRow("duplicate-guest", "more than once")]
    [DataRow("mixed", "supplied together")]
    [DataRow("empty", "credential is empty")]
    [DataRow("empty-guest", "credential is empty")]
    [DataRow("scheme", "scheme is not Bearer")]
    [DataRow("spaces", "prohibited characters")]
    [DataRow("control", "prohibited characters")]
    [DataRow("nonAscii", "prohibited characters")]
    [DataRow("oversized", "permitted length")]
    [DataRow("combined", "combined values")]
    public async Task Connect_InvalidHeaders_RejectsWithPrivateDiagnosticAsync(
        string scenario, string expectedReason)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var identities = new GuestIdentityRegistry(
            TimeProvider.System, database.Registry, NullLogger<GuestIdentityRegistry>.Instance);
        var service = new GameSessionGrpcService(new GameSessionCatalog(context),
            database.Coordinator, identities, new TestRoomSessionService(),
            factory.CreateLogger<GameSessionGrpcService>());
        var call = new GameSessionTestCallContext("unused");
        var http = new DefaultHttpContext();
        http.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.10");
        call.UserState["TestHttpContext"] = http;
        call.RequestHeaders.Clear();
        SetInvalidAuthenticationHeaders(call.RequestHeaders, scenario);
        call.RequestHeaders.Add("x-forwarded-for", "203.0.113.5");
        var transport = new FailingGameSessionTransport(database.GameId,
            new InvalidOperationException("The rejected request must not enter the stream."));
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => service.Connect(transport, transport, call));
        Assert.AreEqual(StatusCode.Unauthenticated, failure.StatusCode);
        Assert.AreEqual("The access could not be validated. Sign in again.", failure.Status.Detail);
        Assert.AreEqual(0, failure.Trailers.Count);
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
        Assert.AreEqual(LogLevel.Warning, level);
        Assert.IsTrue(message.Contains(expectedReason, StringComparison.Ordinal));
        Assert.IsTrue(message.Contains("GameSession.Connect", StringComparison.Ordinal));
        Assert.IsTrue(message.Contains("192.0.2.10", StringComparison.Ordinal));
        Assert.IsFalse(message.Contains("203.0.113.5", StringComparison.Ordinal));
        Assert.IsFalse(message.Contains("PRIVATE_TOKEN_MARKER", StringComparison.Ordinal));
        Assert.IsNull(exception);
    }

    [TestMethod]
    [DataRow(false, StatusCode.Unavailable)]
    [DataRow(true, StatusCode.Aborted)]
    public async Task Connect_StorageFailure_ReturnsControlledStatusAsync(
        bool concurrency, StatusCode expectedStatus)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        var identities = new GuestIdentityRegistry(
            TimeProvider.System, database.Registry, NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        var call = new GameSessionTestCallContext(identity.Credential);
        Exception databaseFailure = concurrency
            ? new DbUpdateConcurrencyException("PRIVATE_STORAGE_VALUE")
            : new DbUpdateException("PRIVATE_STORAGE_VALUE");
        var transport = new FailingGameSessionTransport(database.GameId, databaseFailure);
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => service.Connect(transport, transport, call));
        Assert.AreEqual(expectedStatus, failure.StatusCode);
        Assert.IsFalse(failure.Status.Detail.Contains("PRIVATE_", StringComparison.Ordinal));
        if (!concurrency)
        {
            Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
                failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        }
    }

    [TestMethod]
    public async Task Connect_MoveWriteFails_ThrowsRpcExceptionAsync()
    {
        using var logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER RejectMove BEFORE INSERT ON Moves BEGIN
                SELECT RAISE(ABORT, 'PRIVATE_MOVE_VALUE');
            END;
            """);
        await SendMoveAsync(black, start.Version, (0, 1));

        await Assert.ThrowsAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
    }

    [TestMethod]
    public async Task Connect_MoveWriteFails_ReturnsUnavailableFailureStatusCodeAsync()
    {
        using var logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER RejectMove BEFORE INSERT ON Moves BEGIN
                SELECT RAISE(ABORT, 'PRIVATE_MOVE_VALUE');
            END;
            """);
        await SendMoveAsync(black, start.Version, (0, 1));
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));

        Assert.AreEqual(StatusCode.Unavailable, failure?.StatusCode);
    }

    [TestMethod]
    public async Task
    Connect_MoveWriteFails_ReturnsUnavailableTrailerAsync()
    {
        using var logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER RejectMove BEFORE INSERT ON Moves BEGIN
                SELECT RAISE(ABORT, 'PRIVATE_MOVE_VALUE');
            END;
            """);
        await SendMoveAsync(black, start.Version, (0, 1));
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));

        Assert.AreEqual(
            GrpcFailureCodes.ServerUnavailable,
            failure?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    public async Task
    Connect_MoveWriteFails_ReturnsOperationFailureMessageFailureStatusDetailAsync()
    {
        using var logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER RejectMove BEFORE INSERT ON Moves BEGIN
                SELECT RAISE(ABORT, 'PRIVATE_MOVE_VALUE');
            END;
            """);
        await SendMoveAsync(black, start.Version, (0, 1));
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));

        Assert.AreEqual(DatabaseConnectionSettings.OperationFailureMessage, failure?.Status.Detail);
    }

    [TestMethod]
    public async Task Connect_MoveWriteFails_PreservesExpectedContextMovesCountAsyncAsync()
    {
        using var logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER RejectMove BEFORE INSERT ON Moves BEGIN
                SELECT RAISE(ABORT, 'PRIVATE_MOVE_VALUE');
            END;
            """);
        await SendMoveAsync(black, start.Version, (0, 1));
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));

        Assert.AreEqual(0, await context.Moves.CountAsync());
    }

    [TestMethod]
    public async Task
    Connect_MoveWriteFails_LogsDatabaseFailureAsync()
    {
        using var logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER RejectMove BEFORE INSERT ON Moves BEGIN
                SELECT RAISE(ABORT, 'PRIVATE_MOVE_VALUE');
            END;
            """);
        await SendMoveAsync(black, start.Version, (0, 1));
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));

        Assert.Contains(
            entry => entry.Message.Contains("Database operation failed", StringComparison.Ordinal),
            logs.Entries);
    }

    [TestMethod]
    public async Task
    Connect_MoveWriteFails_OmitsPrivateDatabaseDetailFromLogsAsync()
    {
        using var logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER RejectMove BEFORE INSERT ON Moves BEGIN
                SELECT RAISE(ABORT, 'PRIVATE_MOVE_VALUE');
            END;
            """);
        await SendMoveAsync(black, start.Version, (0, 1));
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));

        Assert.DoesNotContain(
            entry => entry.Message.Contains("PRIVATE_MOVE_VALUE", StringComparison.Ordinal),
            logs.Entries);
    }

    [TestMethod]
    public async Task Connect_RevokedGuest_ConfirmsMoveFailureIsNullMoveFailureStatusCodeIsStAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        RpcException? moveFailure = null;
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException failure)
        {
            moveFailure = failure;
        }

        Assert.IsTrue(
            moveFailure is null || moveFailure.StatusCode is StatusCode
                .Unauthenticated or StatusCode.Cancelled);
    }

    [TestMethod]
    public async Task Connect_RevokedGuest_ThrowsRpcExceptionAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        RpcException? moveFailure = null;
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException failure)
        {
            moveFailure = failure;
        }

        await Assert.ThrowsAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
    }

    [TestMethod]
    public async Task Connect_RevokedGuest_ThrowsRpcExceptionAfterRetryAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        RpcException? moveFailure = null;
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException failure)
        {
            moveFailure = failure;
        }

        RpcException? rejected = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        Game stored = await host.Database.ReadAsync();
        using AtariGoDbContext context = host.Database.CreateContext();
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> retry =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await retry.RequestStream.WriteAsync(Join(host.Database.GameId));

        await Assert.ThrowsAsync<RpcException>(() => retry.ResponseStream.MoveNext(timeout.Token));
    }

    [TestMethod]
    public async Task Connect_RevokedGuest_ConfirmsRevokedAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        RpcException? moveFailure = null;
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException failure)
        {
            moveFailure = failure;
        }

        RpcException? rejected = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        Game stored = await host.Database.ReadAsync();
        using AtariGoDbContext context = host.Database.CreateContext();
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> retry =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await retry.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException? reconnect = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => retry.ResponseStream.MoveNext(timeout.Token));

        Assert.IsTrue(revoked);
    }

    [TestMethod]
    public async Task Connect_RevokedGuest_ReturnsUnauthenticatedRejectedStatusCodeAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        RpcException? moveFailure = null;
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException failure)
        {
            moveFailure = failure;
        }

        RpcException? rejected = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        Game stored = await host.Database.ReadAsync();
        using AtariGoDbContext context = host.Database.CreateContext();
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> retry =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await retry.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException? reconnect = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => retry.ResponseStream.MoveNext(timeout.Token));

        Assert.AreEqual(StatusCode.Unauthenticated, rejected?.StatusCode);
    }

    [TestMethod]
    public async Task
    Connect_RevokedGuest_LeavesRejectedTrailersGetValueGrpcFailureCodesTrUnsetAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        RpcException? moveFailure = null;
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException failure)
        {
            moveFailure = failure;
        }

        RpcException? rejected = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        Game stored = await host.Database.ReadAsync();
        using AtariGoDbContext context = host.Database.CreateContext();
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> retry =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await retry.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException? reconnect = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => retry.ResponseStream.MoveNext(timeout.Token));

        Assert.IsNull(rejected?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    public async Task Connect_RevokedGuest_ReturnsUnauthenticatedReconnectStatusCodeAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        RpcException? moveFailure = null;
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException failure)
        {
            moveFailure = failure;
        }

        RpcException? rejected = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        Game stored = await host.Database.ReadAsync();
        using AtariGoDbContext context = host.Database.CreateContext();
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> retry =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await retry.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException? reconnect = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => retry.ResponseStream.MoveNext(timeout.Token));

        Assert.AreEqual(StatusCode.Unauthenticated, reconnect?.StatusCode);
    }

    [TestMethod]
    public async Task Connect_RevokedGuest_PreservesExpectedStoredStateVersionAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        RpcException? moveFailure = null;
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException failure)
        {
            moveFailure = failure;
        }

        RpcException? rejected = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        Game stored = await host.Database.ReadAsync();
        using AtariGoDbContext context = host.Database.CreateContext();
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> retry =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await retry.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException? reconnect = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => retry.ResponseStream.MoveNext(timeout.Token));

        Assert.AreEqual(start.Version, stored.StateVersion);
    }

    [TestMethod]
    public async Task Connect_RevokedGuest_PreservesExpectedContextMovesCountAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        RpcException? moveFailure = null;
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException failure)
        {
            moveFailure = failure;
        }

        RpcException? rejected = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        Game stored = await host.Database.ReadAsync();
        using AtariGoDbContext context = host.Database.CreateContext();
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> retry =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await retry.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException? reconnect = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => retry.ResponseStream.MoveNext(timeout.Token));

        Assert.AreEqual(0, context.Moves.Count());
    }

    [TestMethod]
    public async Task Connect_RevokedGuest_RejectsHostGuestsRevokeAsyncHostBlackIdentityCredAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        RpcException? moveFailure = null;
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException failure)
        {
            moveFailure = failure;
        }

        RpcException? rejected = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        Game stored = await host.Database.ReadAsync();
        using AtariGoDbContext context = host.Database.CreateContext();
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> retry =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await retry.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException? reconnect = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => retry.ResponseStream.MoveNext(timeout.Token));

        Assert.IsFalse(await host.Guests.RevokeAsync(host.BlackIdentity.Credential));
    }

    [TestMethod]
    public async Task
    Connect_TwoAuthenticatedClients_StartsWithTwoBlackStonesAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        GameSessionSnapshot whiteStart = await ReadSnapshotAsync(
            white.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(black, start.Version, (0, 1));
        GameSessionSnapshot first = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        GameSessionSnapshot whiteTurn = await ConfirmTurnAsync(white, first, timeout.Token);
        await SendMoveAsync(white, whiteTurn.Version, (0, 0));
        GameSessionSnapshot second = await ReadBoardAsync(black.ResponseStream, 3, timeout.Token);
        GameSessionSnapshot blackTurn = await ConfirmTurnAsync(black, second, timeout.Token);
        await SendMoveAsync(black, blackTurn.Version, (1, 0));
        GameSessionSnapshot blackEnd = await ReadSnapshotAsync(
            black.ResponseStream,
            "Completed",
            timeout.Token);
        GameSessionSnapshot whiteEnd = await ReadSnapshotAsync(
            white.ResponseStream,
            "Completed",
            timeout.Token);

        Assert.AreEqual(2, start.Cells.Count(cell => cell.Stone == GameStoneState.Black));
    }

    [TestMethod]
    public async Task
    Connect_TwoAuthenticatedClients_StartsWithTwoWhiteStonesAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        GameSessionSnapshot whiteStart = await ReadSnapshotAsync(
            white.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(black, start.Version, (0, 1));
        GameSessionSnapshot first = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        GameSessionSnapshot whiteTurn = await ConfirmTurnAsync(white, first, timeout.Token);
        await SendMoveAsync(white, whiteTurn.Version, (0, 0));
        GameSessionSnapshot second = await ReadBoardAsync(black.ResponseStream, 3, timeout.Token);
        GameSessionSnapshot blackTurn = await ConfirmTurnAsync(black, second, timeout.Token);
        await SendMoveAsync(black, blackTurn.Version, (1, 0));
        GameSessionSnapshot blackEnd = await ReadSnapshotAsync(
            black.ResponseStream,
            "Completed",
            timeout.Token);
        GameSessionSnapshot whiteEnd = await ReadSnapshotAsync(
            white.ResponseStream,
            "Completed",
            timeout.Token);

        Assert.AreEqual(2, start.Cells.Count(cell => cell.Stone == GameStoneState.White));
    }

    [TestMethod]
    public async Task
    Connect_TwoAuthenticatedClients_PlacesBlackStoneAtRow4Column4Async()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        GameSessionSnapshot whiteStart = await ReadSnapshotAsync(
            white.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(black, start.Version, (0, 1));
        GameSessionSnapshot first = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        GameSessionSnapshot whiteTurn = await ConfirmTurnAsync(white, first, timeout.Token);
        await SendMoveAsync(white, whiteTurn.Version, (0, 0));
        GameSessionSnapshot second = await ReadBoardAsync(black.ResponseStream, 3, timeout.Token);
        GameSessionSnapshot blackTurn = await ConfirmTurnAsync(black, second, timeout.Token);
        await SendMoveAsync(black, blackTurn.Version, (1, 0));
        GameSessionSnapshot blackEnd = await ReadSnapshotAsync(
            black.ResponseStream,
            "Completed",
            timeout.Token);
        GameSessionSnapshot whiteEnd = await ReadSnapshotAsync(
            white.ResponseStream,
            "Completed",
            timeout.Token);

        Assert.AreEqual(
            GameStoneState.Black,
            start.Cells.Single(cell => cell.Row == 4 && cell.Column == 4).Stone);
    }

    [TestMethod]
    public async Task
    Connect_TwoAuthenticatedClients_PlacesWhiteStoneAtRow3Column4Async()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        GameSessionSnapshot whiteStart = await ReadSnapshotAsync(
            white.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(black, start.Version, (0, 1));
        GameSessionSnapshot first = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        GameSessionSnapshot whiteTurn = await ConfirmTurnAsync(white, first, timeout.Token);
        await SendMoveAsync(white, whiteTurn.Version, (0, 0));
        GameSessionSnapshot second = await ReadBoardAsync(black.ResponseStream, 3, timeout.Token);
        GameSessionSnapshot blackTurn = await ConfirmTurnAsync(black, second, timeout.Token);
        await SendMoveAsync(black, blackTurn.Version, (1, 0));
        GameSessionSnapshot blackEnd = await ReadSnapshotAsync(
            black.ResponseStream,
            "Completed",
            timeout.Token);
        GameSessionSnapshot whiteEnd = await ReadSnapshotAsync(
            white.ResponseStream,
            "Completed",
            timeout.Token);

        Assert.AreEqual(
            GameStoneState.White,
            start.Cells.Single(cell => cell.Row == 3 && cell.Column == 4).Stone);
    }

    [TestMethod]
    public async Task
    Connect_TwoAuthenticatedClients_PlacesWhiteStoneAtRow4Column5Async()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        GameSessionSnapshot whiteStart = await ReadSnapshotAsync(
            white.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(black, start.Version, (0, 1));
        GameSessionSnapshot first = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        GameSessionSnapshot whiteTurn = await ConfirmTurnAsync(white, first, timeout.Token);
        await SendMoveAsync(white, whiteTurn.Version, (0, 0));
        GameSessionSnapshot second = await ReadBoardAsync(black.ResponseStream, 3, timeout.Token);
        GameSessionSnapshot blackTurn = await ConfirmTurnAsync(black, second, timeout.Token);
        await SendMoveAsync(black, blackTurn.Version, (1, 0));
        GameSessionSnapshot blackEnd = await ReadSnapshotAsync(
            black.ResponseStream,
            "Completed",
            timeout.Token);
        GameSessionSnapshot whiteEnd = await ReadSnapshotAsync(
            white.ResponseStream,
            "Completed",
            timeout.Token);

        Assert.AreEqual(
            GameStoneState.White,
            start.Cells.Single(cell => cell.Row == 4 && cell.Column == 5).Stone);
    }

    [TestMethod]
    public async Task
    Connect_TwoAuthenticatedClients_PlacesBlackStoneAtRow3Column5Async()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        GameSessionSnapshot whiteStart = await ReadSnapshotAsync(
            white.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(black, start.Version, (0, 1));
        GameSessionSnapshot first = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        GameSessionSnapshot whiteTurn = await ConfirmTurnAsync(white, first, timeout.Token);
        await SendMoveAsync(white, whiteTurn.Version, (0, 0));
        GameSessionSnapshot second = await ReadBoardAsync(black.ResponseStream, 3, timeout.Token);
        GameSessionSnapshot blackTurn = await ConfirmTurnAsync(black, second, timeout.Token);
        await SendMoveAsync(black, blackTurn.Version, (1, 0));
        GameSessionSnapshot blackEnd = await ReadSnapshotAsync(
            black.ResponseStream,
            "Completed",
            timeout.Token);
        GameSessionSnapshot whiteEnd = await ReadSnapshotAsync(
            white.ResponseStream,
            "Completed",
            timeout.Token);

        Assert.AreEqual(
            GameStoneState.Black,
            start.Cells.Single(cell => cell.Row == 3 && cell.Column == 5).Stone);
    }

    [TestMethod]
    public async Task Connect_TwoAuthenticatedClients_PreservesWhiteStartCellsSequenceAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        GameSessionSnapshot whiteStart = await ReadSnapshotAsync(
            white.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(black, start.Version, (0, 1));
        GameSessionSnapshot first = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        GameSessionSnapshot whiteTurn = await ConfirmTurnAsync(white, first, timeout.Token);
        await SendMoveAsync(white, whiteTurn.Version, (0, 0));
        GameSessionSnapshot second = await ReadBoardAsync(black.ResponseStream, 3, timeout.Token);
        GameSessionSnapshot blackTurn = await ConfirmTurnAsync(black, second, timeout.Token);
        await SendMoveAsync(black, blackTurn.Version, (1, 0));
        GameSessionSnapshot blackEnd = await ReadSnapshotAsync(
            black.ResponseStream,
            "Completed",
            timeout.Token);
        GameSessionSnapshot whiteEnd = await ReadSnapshotAsync(
            white.ResponseStream,
            "Completed",
            timeout.Token);

        Assert.AreSequenceEqual(start.Cells.ToArray(), whiteStart.Cells.ToArray());
    }

    [TestMethod]
    public async Task Connect_TwoAuthenticatedClients_ReturnsBlackBlackEndWinnerAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        GameSessionSnapshot whiteStart = await ReadSnapshotAsync(
            white.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(black, start.Version, (0, 1));
        GameSessionSnapshot first = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        GameSessionSnapshot whiteTurn = await ConfirmTurnAsync(white, first, timeout.Token);
        await SendMoveAsync(white, whiteTurn.Version, (0, 0));
        GameSessionSnapshot second = await ReadBoardAsync(black.ResponseStream, 3, timeout.Token);
        GameSessionSnapshot blackTurn = await ConfirmTurnAsync(black, second, timeout.Token);
        await SendMoveAsync(black, blackTurn.Version, (1, 0));
        GameSessionSnapshot blackEnd = await ReadSnapshotAsync(
            black.ResponseStream,
            "Completed",
            timeout.Token);
        GameSessionSnapshot whiteEnd = await ReadSnapshotAsync(
            white.ResponseStream,
            "Completed",
            timeout.Token);

        Assert.AreEqual(GameStoneState.Black, blackEnd.Winner);
    }

    [TestMethod]
    public async Task Connect_TwoAuthenticatedClients_ReturnsCaptureGoalBlackEndEndReasonAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        GameSessionSnapshot whiteStart = await ReadSnapshotAsync(
            white.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(black, start.Version, (0, 1));
        GameSessionSnapshot first = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        GameSessionSnapshot whiteTurn = await ConfirmTurnAsync(white, first, timeout.Token);
        await SendMoveAsync(white, whiteTurn.Version, (0, 0));
        GameSessionSnapshot second = await ReadBoardAsync(black.ResponseStream, 3, timeout.Token);
        GameSessionSnapshot blackTurn = await ConfirmTurnAsync(black, second, timeout.Token);
        await SendMoveAsync(black, blackTurn.Version, (1, 0));
        GameSessionSnapshot blackEnd = await ReadSnapshotAsync(
            black.ResponseStream,
            "Completed",
            timeout.Token);
        GameSessionSnapshot whiteEnd = await ReadSnapshotAsync(
            white.ResponseStream,
            "Completed",
            timeout.Token);

        Assert.AreEqual("CaptureGoal", blackEnd.EndReason);
    }

    [TestMethod]
    public async Task Connect_TwoAuthenticatedClients_PreservesExpectedBlackEndBlackCapturesAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        GameSessionSnapshot whiteStart = await ReadSnapshotAsync(
            white.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(black, start.Version, (0, 1));
        GameSessionSnapshot first = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        GameSessionSnapshot whiteTurn = await ConfirmTurnAsync(white, first, timeout.Token);
        await SendMoveAsync(white, whiteTurn.Version, (0, 0));
        GameSessionSnapshot second = await ReadBoardAsync(black.ResponseStream, 3, timeout.Token);
        GameSessionSnapshot blackTurn = await ConfirmTurnAsync(black, second, timeout.Token);
        await SendMoveAsync(black, blackTurn.Version, (1, 0));
        GameSessionSnapshot blackEnd = await ReadSnapshotAsync(
            black.ResponseStream,
            "Completed",
            timeout.Token);
        GameSessionSnapshot whiteEnd = await ReadSnapshotAsync(
            white.ResponseStream,
            "Completed",
            timeout.Token);

        Assert.AreEqual(1, blackEnd.BlackCaptures);
    }

    [TestMethod]
    public async Task Connect_TwoAuthenticatedClients_PreservesExpectedWhiteEndVersionAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        GameSessionSnapshot whiteStart = await ReadSnapshotAsync(
            white.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(black, start.Version, (0, 1));
        GameSessionSnapshot first = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        GameSessionSnapshot whiteTurn = await ConfirmTurnAsync(white, first, timeout.Token);
        await SendMoveAsync(white, whiteTurn.Version, (0, 0));
        GameSessionSnapshot second = await ReadBoardAsync(black.ResponseStream, 3, timeout.Token);
        GameSessionSnapshot blackTurn = await ConfirmTurnAsync(black, second, timeout.Token);
        await SendMoveAsync(black, blackTurn.Version, (1, 0));
        GameSessionSnapshot blackEnd = await ReadSnapshotAsync(
            black.ResponseStream,
            "Completed",
            timeout.Token);
        GameSessionSnapshot whiteEnd = await ReadSnapshotAsync(
            white.ResponseStream,
            "Completed",
            timeout.Token);

        Assert.AreEqual(blackEnd.Version, whiteEnd.Version);
    }

    [TestMethod]
    public async Task Connect_TwoAuthenticatedClients_PreservesWhiteEndCellsSequenceAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        GameSessionSnapshot whiteStart = await ReadSnapshotAsync(
            white.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(black, start.Version, (0, 1));
        GameSessionSnapshot first = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        GameSessionSnapshot whiteTurn = await ConfirmTurnAsync(white, first, timeout.Token);
        await SendMoveAsync(white, whiteTurn.Version, (0, 0));
        GameSessionSnapshot second = await ReadBoardAsync(black.ResponseStream, 3, timeout.Token);
        GameSessionSnapshot blackTurn = await ConfirmTurnAsync(black, second, timeout.Token);
        await SendMoveAsync(black, blackTurn.Version, (1, 0));
        GameSessionSnapshot blackEnd = await ReadSnapshotAsync(
            black.ResponseStream,
            "Completed",
            timeout.Token);
        GameSessionSnapshot whiteEnd = await ReadSnapshotAsync(
            white.ResponseStream,
            "Completed",
            timeout.Token);

        Assert.AreSequenceEqual(blackEnd.Cells.ToArray(), whiteEnd.Cells.ToArray());
    }

    [TestMethod]
    public async Task Connect_TwoAuthenticatedClients_ReturnsEmptyBlackEndCellsFirstStoneAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        GameSessionSnapshot whiteStart = await ReadSnapshotAsync(
            white.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(black, start.Version, (0, 1));
        GameSessionSnapshot first = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        GameSessionSnapshot whiteTurn = await ConfirmTurnAsync(white, first, timeout.Token);
        await SendMoveAsync(white, whiteTurn.Version, (0, 0));
        GameSessionSnapshot second = await ReadBoardAsync(black.ResponseStream, 3, timeout.Token);
        GameSessionSnapshot blackTurn = await ConfirmTurnAsync(black, second, timeout.Token);
        await SendMoveAsync(black, blackTurn.Version, (1, 0));
        GameSessionSnapshot blackEnd = await ReadSnapshotAsync(
            black.ResponseStream,
            "Completed",
            timeout.Token);
        GameSessionSnapshot whiteEnd = await ReadSnapshotAsync(
            white.ResponseStream,
            "Completed",
            timeout.Token);

        Assert.AreEqual(GameStoneState.Empty, blackEnd.Cells[0].Stone);
    }

    [TestMethod]
    public async Task Connect_WrongGuest_CannotJoinAnotherPlayersGameAsync()
    {
        // Arrange
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call =
            client.Connect(Options("not-a-credential", timeout.Token));
        // Act
        await call.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException exception = await Assert.ThrowsAsync<RpcException>(
            () => call.ResponseStream.MoveNext(timeout.Token));
        // Assert
        Assert.AreEqual(StatusCode.Unauthenticated, exception.StatusCode);
    }

    [TestMethod]
    public async Task Connect_FirstEventIsNotJoin_RejectsInvalidArgumentAsync()
    {
        // Arrange
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call =
            client.Connect(Options(host.BlackIdentity.Credential, timeout.Token));

        // Act
        await call.RequestStream.WriteAsync(new GameSessionClientEvent
        {
            SendChatMessage = new SendChatMessage { Text = "Hello" }
        });
        RpcException exception = await Assert.ThrowsAsync<RpcException>(
            () => call.ResponseStream.MoveNext(timeout.Token));

        // Assert
        Assert.AreEqual(StatusCode.InvalidArgument, exception.StatusCode);
    }

    [TestMethod]
    public async Task Connect_TwoCredentialTypes_RejectsUnauthenticatedAsync()
    {
        // Arrange
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        Metadata headers = new Metadata
        {
            { "x-guest-credential", host.BlackIdentity.Credential },
            { "authorization", "Bearer host" }
        };
        CallOptions options = new CallOptions(headers, cancellationToken: timeout.Token);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call =
            client.Connect(options);

        // Act
        await call.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException exception = await Assert.ThrowsAsync<RpcException>(
            () => call.ResponseStream.MoveNext(timeout.Token));

        // Assert
        Assert.AreEqual(StatusCode.Unauthenticated, exception.StatusCode);
    }

    [TestMethod]
    public async Task Connect_GuestChat_RejectsMessageWithoutClosingGameAsync()
    {
        // Arrange
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call =
            client.Connect(Options(host.BlackIdentity.Credential, timeout.Token));
        await call.RequestStream.WriteAsync(Join(host.Database.GameId));
        await ReadSnapshotAsync(call.ResponseStream, "Waiting", timeout.Token);

        // Act
        await call.RequestStream.WriteAsync(new GameSessionClientEvent
        {
            SendChatMessage = new SendChatMessage { Text = "Hello" }
        });
        ChatMessageRejected rejection = await ReadChatRejectionAsync(
            call.ResponseStream, timeout.Token);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(Options(host.WhiteIdentity.Credential, timeout.Token));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(call.ResponseStream,
            "InProgress", timeout.Token);
        await SendMoveAsync(call, start.Version, (0, 1));
        GameSessionSnapshot played = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);

        // Assert
        Assert.AreEqual(ProtoChatRejectionReason.GuestNotAllowed,
            rejection.Reason);
        Assert.AreEqual(GameStoneState.Black, played.Cells[1].Stone);
    }

    [TestMethod]
    public async Task Connect_ReplacedConnection_ReportsReplacementAndKeepsNewStreamUsableAsync()
    {
        // Arrange
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> previous =
            client.Connect(Options(host.BlackIdentity.Credential, timeout.Token));
        await previous.RequestStream.WriteAsync(Join(host.Database.GameId));
        await ReadSnapshotAsync(previous.ResponseStream, "Waiting", timeout.Token);
        // Act
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> restored =
            client.Connect(Options(host.BlackIdentity.Credential, timeout.Token));
        await restored.RequestStream.WriteAsync(Join(host.Database.GameId));
        await ReadSnapshotAsync(restored.ResponseStream, "Waiting", timeout.Token);
        RpcException replaced = await Assert.ThrowsAsync<RpcException>(
            () => ReadToEndAsync(previous.ResponseStream, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(Options(host.WhiteIdentity.Credential, timeout.Token));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(restored.ResponseStream,
            "InProgress", timeout.Token);
        await SendMoveAsync(restored, start.Version, (0, 1));
        GameSessionSnapshot played = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        // Assert
        Assert.AreEqual(StatusCode.AlreadyExists, replaced.StatusCode);
        Assert.AreEqual(GameStoneState.Black, played.Cells[1].Stone);
        Assert.AreEqual("InProgress", played.Status);
    }

    [TestMethod]
    public async Task Connect_TransportFailure_ReportsUnavailableWithoutChangingResultAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System, database.Registry, NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential);
        FailingGameSessionTransport transport = new FailingGameSessionTransport(database.GameId,
            new IOException("Simulated read failure."));
        // Act
        RpcException exception = await Assert.ThrowsAsync<RpcException>(
            () => service.Connect(transport, transport, callContext));
        Game progress = await database.ReadAsync();
        // Assert
        Assert.AreEqual(StatusCode.Unavailable, exception.StatusCode);
        Assert.AreEqual("Waiting", progress.State);
        Assert.IsNull(progress.EndReason);
        Assert.IsNull(progress.FinishedAt);
        Assert.IsTrue(progress.GamePlayers.All(player => player.Result == "Pending"));
    }

    [TestMethod]
    public async Task Connect_BothTasksFail_PreservesFirstFailureDuringCleanupAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System, database.Registry, NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential);
        FailingGameSessionTransport transport = new FailingGameSessionTransport(database.GameId,
            new RpcException(new Status(StatusCode.InvalidArgument, "Invalid event.")))
        {
            WriteFailure = new IOException("Simulated paired write failure.")
        };
        // Act
        RpcException exception = await Assert.ThrowsAsync<RpcException>(
            () => service.Connect(transport, transport, callContext));
        // Assert
        Assert.AreEqual(StatusCode.InvalidArgument, exception.StatusCode);
    }

    [TestMethod]
    [DataRow("Operation", "Game session stream closed by client.")]
    [DataRow("Rpc", "Game session RPC cancelled by client.")]
    [DataRow("Transport", "Game session transport closed by client.")]
    public async Task Connect_RequestedCancellation_LogsCauseAndDisconnectsAsync(
        string failureKind, string expectedMessage)
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System, database.Registry, NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = LoggerFactory.Create(
            builder => builder.SetMinimumLevel(LogLevel.Debug).AddProvider(logs));
        GameSessionGrpcService service = new GameSessionGrpcService(new GameSessionCatalog(context),
            database.Coordinator, identities, new TestRoomSessionService(),
            loggerFactory.CreateLogger<GameSessionGrpcService>());
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential, cancellation.Token);
        Exception failure = CreateCancellationFailure(failureKind);
        FailingGameSessionTransport transport = new FailingGameSessionTransport(database.GameId,
            failure) { ReadFailureCallback = cancellation.Cancel };

        // Act
        await service.Connect(transport, transport, callContext);

        // Assert
        (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single(
            log => log.Message.StartsWith(expectedMessage, StringComparison.Ordinal));
        Assert.AreEqual(LogLevel.Debug, entry.Level);
        Assert.AreEqual(expectedMessage + " GameId: " + database.GameId, entry.Message);
        Assert.AreEqual(failure is IOException ? failure : null, entry.Exception);
        Assert.IsTrue(logs.Entries.All(log => log.Level < LogLevel.Warning));
        Assert.IsFalse(database.Registry.GetPresence(database.GameId).BlackConnected);
        Assert.AreEqual("Waiting", (await database.ReadAsync()).State);
    }

    [TestMethod]
    [DataRow(StatusCode.Cancelled, false)]
    [DataRow(StatusCode.InvalidArgument, false)]
    [DataRow(StatusCode.InvalidArgument, true)]
    public async Task Connect_OtherRpcFailure_PreservesStatusAndDisconnectsAsync(
        StatusCode statusCode, bool cancelRequest)
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System, database.Registry, NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential, cancellation.Token);
        RpcException failure = new RpcException(new Status(statusCode, "Simulated RPC failure."));
        FailingGameSessionTransport transport = new FailingGameSessionTransport(database.GameId,
            failure) { ReadFailureCallback = cancelRequest ? cancellation.Cancel : null };

        // Act
        RpcException actual = await Assert.ThrowsAsync<RpcException>(
            () => service.Connect(transport, transport, callContext));

        // Assert
        Assert.AreSame(failure, actual);
        Assert.AreEqual(statusCode, actual.StatusCode);
        Assert.IsFalse(database.Registry.GetPresence(database.GameId).BlackConnected);
    }

    private static void SetInvalidAuthenticationHeaders(Metadata headers, string scenario)
    {
        if (scenario == "missing")
        {
            return;
        }
        if (scenario is "duplicate-user" or "duplicate-guest")
        {
            string key = scenario == "duplicate-user" ? "authorization" : "x-guest-credential";
            string value = scenario == "duplicate-user"
                ? "Bearer PRIVATE_TOKEN_MARKER" : "PRIVATE_TOKEN_MARKER";
            headers.Add(key, value);
            headers.Add(key, value);
            return;
        }
        if (scenario == "mixed")
        {
            headers.Add("authorization", "Bearer PRIVATE_TOKEN_MARKER");
            headers.Add("x-guest-credential", "PRIVATE_TOKEN_MARKER");
            return;
        }
        var values = new Dictionary<string, string>
        {
            ["empty"] = "Bearer ", ["empty-guest"] = "",
            ["scheme"] = "Basic PRIVATE_TOKEN_MARKER",
            ["spaces"] = "Bearer PRIVATE_TOKEN_MARKER X",
            ["control"] = "Bearer PRIVATE_TOKEN_MARKER\t",
            ["nonAscii"] = "Bearer PRIVATE_TOKEN_MARKERé",
            ["oversized"] = "Bearer " + new string('A', 45),
            ["combined"] = "Bearer PRIVATE_TOKEN_MARKER,PRIVATE_TOKEN_MARKER"
        };
        headers.Add(scenario == "empty-guest" ? "x-guest-credential" : "authorization",
            values[scenario]);
    }

    private static Exception CreateCancellationFailure(string failureKind)
    {
        return failureKind switch
        {
            "Operation" => new OperationCanceledException("Simulated cancellation."),
            "Rpc" => new RpcException(new Status(StatusCode.Cancelled, "Simulated cancellation.")),
            "Transport" => new IOException("Simulated transport cancellation."),
            _ => throw new ArgumentOutOfRangeException(nameof(failureKind))
        };
    }

    private static GameSessionGrpcService CreateService(AtariGoDbContext context,
        GameplayTestDatabase database, IGuestIdentityRegistry identities)
    {
        return new GameSessionGrpcService(new GameSessionCatalog(context), database.Coordinator,
            identities, new TestRoomSessionService(), NullLogger<GameSessionGrpcService>.Instance);
    }

    private static async Task AssignGuestAsync(AtariGoDbContext context,
        IssuedGuestIdentity identity)
    {
        GamePlayer player = context.GamePlayers.Single(player => player.StoneColor == "Black");
        player.GuestIdentityId = identity.Identity.GuestId;
        await context.SaveChangesAsync();
    }

    private static async Task ReadToEndAsync(IAsyncStreamReader<GameSessionServerEvent> stream,
        CancellationToken cancellationToken)
    {
        while (await stream.MoveNext(cancellationToken))
        {
            // Drain any snapshot queued before the connection was replaced.
        }
    }

    private static CallOptions Options(string credential, CancellationToken cancellationToken)
    {
        return new CallOptions(new Metadata { { "x-guest-credential", credential } },
            cancellationToken: cancellationToken);
    }

    private static GameSessionClientEvent Join(long gameId)
    {
        return new GameSessionClientEvent { JoinGame = new JoinGame { GameId = gameId } };
    }

    private static Task SendMoveAsync(
        AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call,
        long version, (int Row, int Column) position)
    {
        return call.RequestStream.WriteAsync(new GameSessionClientEvent
        {
            SubmitMove = new SubmitGameMove
            {
                ActionId = Guid.NewGuid().ToString("N"),
                ExpectedVersion = version,
                Row = position.Row,
                Column = position.Column
            }
        });
    }

    private static async Task<GameSessionSnapshot> ConfirmTurnAsync(
        AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call,
        GameSessionSnapshot pending, CancellationToken cancellationToken)
    {
        await call.RequestStream.WriteAsync(new GameSessionClientEvent
        {
            AcknowledgeTurn = new AcknowledgeGameTurn
            {
                Version = pending.TurnConfirmationVersion
            }
        });
        while (await call.ResponseStream.MoveNext(cancellationToken))
        {
            GameSessionSnapshot? snapshot = call.ResponseStream.Current.Snapshot;
            if (snapshot is not null && snapshot.Version > pending.Version
                && !snapshot.TurnConfirmationPending)
            {
                return snapshot;
            }
        }
        throw new InvalidOperationException("The turn confirmation was not received.");
    }

    private static async Task<GameSessionSnapshot> ReadSnapshotAsync(
        IAsyncStreamReader<GameSessionServerEvent> stream, string status, CancellationToken token)
    {
        while (await stream.MoveNext(token))
        {
            if (stream.Current.Snapshot?.Status == status)
            {
                return stream.Current.Snapshot;
            }
        }
        throw new InvalidOperationException("The expected snapshot was not received.");
    }

    private static async Task<GameSessionSnapshot> ReadBoardAsync(
        IAsyncStreamReader<GameSessionServerEvent> stream, int turn, CancellationToken token)
    {
        while (await stream.MoveNext(token))
        {
            if (stream.Current.Snapshot?.TurnNumber == turn)
            {
                return stream.Current.Snapshot;
            }
        }
        throw new InvalidOperationException("The expected move was not received.");
    }

    private static async Task<ChatMessageRejected> ReadChatRejectionAsync(
        IAsyncStreamReader<GameSessionServerEvent> stream, CancellationToken token)
    {
        while (await stream.MoveNext(token))
        {
            if (stream.Current.ChatMessageRejected is ChatMessageRejected rejection)
            {
                return rejection;
            }
        }
        throw new InvalidOperationException("The expected chat rejection was not received.");
    }
}
