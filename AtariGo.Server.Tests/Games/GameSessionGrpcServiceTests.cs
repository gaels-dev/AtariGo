using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Grpc.Core;
using Grpc.Net.Client;
using AtariGo.Contracts;
using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Matchmaking;
using AtariGo.Server.Configuration;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Services.Games;
using AtariGo.Server.Tests.Rooms;
using GameSessionSnapshot = AtariGo.Contracts.GameSessionSnapshot;
using ProtoChatRejectionReason = AtariGo.Contracts.ChatMessageRejectionReason;

namespace AtariGo.Server.Tests.Games;
[TestClass]
[TestCategory("Integration")]
public sealed class GameSessionGrpcServiceTests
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
    public async Task Connect_InvalidHeaders_ThrowsAsyncConnectTransportTransportCallAsync(
        string scenario,
        string expectedReason)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        var service = new GameSessionGrpcService(
            new GameSessionCatalog(context),
            database.Coordinator,
            identities,
            new TestRoomSessionService(),
            factory.CreateLogger<GameSessionGrpcService>());
        var call = new GameSessionTestCallContext("unused");
        var http = new DefaultHttpContext();
        http.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.10");
        call.UserState["TestHttpContext"] = http;
        call.RequestHeaders.Clear();
        SetInvalidAuthenticationHeaders(call.RequestHeaders, scenario);
        call.RequestHeaders.Add("x-forwarded-for", "203.0.113.5");
        var transport = new FailingGameSessionTransport(
            database.GameId,
            new InvalidOperationException("The rejected request must not enter the stream."));
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => service.Connect(transport, transport, call));
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
    }


    [TestMethod]
    [DataRow("missing", "registered credential is missing", "MatchesFailureStatusCode")]
    [DataRow("duplicate-user", "more than once", "MatchesFailureStatusCode")]
    [DataRow("duplicate-guest", "more than once", "MatchesFailureStatusCode")]
    [DataRow("mixed", "supplied together", "MatchesFailureStatusCode")]
    [DataRow("empty", "credential is empty", "MatchesFailureStatusCode")]
    [DataRow("empty-guest", "credential is empty", "MatchesFailureStatusCode")]
    [DataRow("scheme", "scheme is not Bearer", "MatchesFailureStatusCode")]
    [DataRow("spaces", "prohibited characters", "MatchesFailureStatusCode")]
    [DataRow("control", "prohibited characters", "MatchesFailureStatusCode")]
    [DataRow("nonAscii", "prohibited characters", "MatchesFailureStatusCode")]
    [DataRow("oversized", "permitted length", "MatchesFailureStatusCode")]
    [DataRow("combined", "combined values", "MatchesFailureStatusCode")]
    [DataRow("missing", "registered credential is missing", "MatchesFailureStatusDetail")]
    [DataRow("duplicate-user", "more than once", "MatchesFailureStatusDetail")]
    [DataRow("duplicate-guest", "more than once", "MatchesFailureStatusDetail")]
    [DataRow("mixed", "supplied together", "MatchesFailureStatusDetail")]
    [DataRow("empty", "credential is empty", "MatchesFailureStatusDetail")]
    [DataRow("empty-guest", "credential is empty", "MatchesFailureStatusDetail")]
    [DataRow("scheme", "scheme is not Bearer", "MatchesFailureStatusDetail")]
    [DataRow("spaces", "prohibited characters", "MatchesFailureStatusDetail")]
    [DataRow("control", "prohibited characters", "MatchesFailureStatusDetail")]
    [DataRow("nonAscii", "prohibited characters", "MatchesFailureStatusDetail")]
    [DataRow("oversized", "permitted length", "MatchesFailureStatusDetail")]
    [DataRow("combined", "combined values", "MatchesFailureStatusDetail")]
    [DataRow("missing", "registered credential is missing", "MatchesFailureTrailersCount")]
    [DataRow("duplicate-user", "more than once", "MatchesFailureTrailersCount")]
    [DataRow("duplicate-guest", "more than once", "MatchesFailureTrailersCount")]
    [DataRow("mixed", "supplied together", "MatchesFailureTrailersCount")]
    [DataRow("empty", "credential is empty", "MatchesFailureTrailersCount")]
    [DataRow("empty-guest", "credential is empty", "MatchesFailureTrailersCount")]
    [DataRow("scheme", "scheme is not Bearer", "MatchesFailureTrailersCount")]
    [DataRow("spaces", "prohibited characters", "MatchesFailureTrailersCount")]
    [DataRow("control", "prohibited characters", "MatchesFailureTrailersCount")]
    [DataRow("nonAscii", "prohibited characters", "MatchesFailureTrailersCount")]
    [DataRow("oversized", "permitted length", "MatchesFailureTrailersCount")]
    [DataRow("combined", "combined values", "MatchesFailureTrailersCount")]
    [DataRow("missing", "registered credential is missing", "MatchesLevel")]
    [DataRow("duplicate-user", "more than once", "MatchesLevel")]
    [DataRow("duplicate-guest", "more than once", "MatchesLevel")]
    [DataRow("mixed", "supplied together", "MatchesLevel")]
    [DataRow("empty", "credential is empty", "MatchesLevel")]
    [DataRow("empty-guest", "credential is empty", "MatchesLevel")]
    [DataRow("scheme", "scheme is not Bearer", "MatchesLevel")]
    [DataRow("spaces", "prohibited characters", "MatchesLevel")]
    [DataRow("control", "prohibited characters", "MatchesLevel")]
    [DataRow("nonAscii", "prohibited characters", "MatchesLevel")]
    [DataRow("oversized", "permitted length", "MatchesLevel")]
    [DataRow("combined", "combined values", "MatchesLevel")]
    public async Task Connect_InvalidHeaders_MatchesExpectedValuesAsync(
        string scenario,
        string expectedReason,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        var service = new GameSessionGrpcService(
            new GameSessionCatalog(context),
            database.Coordinator,
            identities,
            new TestRoomSessionService(),
            factory.CreateLogger<GameSessionGrpcService>());
        var call = new GameSessionTestCallContext("unused");
        var http = new DefaultHttpContext();
        http.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.10");
        call.UserState["TestHttpContext"] = http;
        call.RequestHeaders.Clear();
        SetInvalidAuthenticationHeaders(call.RequestHeaders, scenario);
        call.RequestHeaders.Add("x-forwarded-for", "203.0.113.5");
        var transport = new FailingGameSessionTransport(
            database.GameId,
            new InvalidOperationException("The rejected request must not enter the stream."));
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.Connect(transport, transport, call));
        observations["MatchesFailureStatusCode"] = (
            (object? )(StatusCode.Unauthenticated),
            (object? )(failure.StatusCode));
        observations["MatchesFailureStatusDetail"] = (
            (object? )("The access could not be validated. Sign in again."),
            (object? )(failure.Status.Detail));
        observations["MatchesFailureTrailersCount"] = (
            (object? )(0),
            (object? )(failure.Trailers.Count));
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
        observations["MatchesLevel"] = ((object? )(LogLevel.Warning), (object? )(level));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(
        "missing",
        "registered credential is missing",
        "AcceptsMessageContainsExpectedReasonStringComparison")]
    [DataRow(
        "duplicate-user",
        "more than once",
        "AcceptsMessageContainsExpectedReasonStringComparison")]
    [DataRow(
        "duplicate-guest",
        "more than once",
        "AcceptsMessageContainsExpectedReasonStringComparison")]
    [DataRow("mixed", "supplied together", "AcceptsMessageContainsExpectedReasonStringComparison")]
    [DataRow(
        "empty",
        "credential is empty",
        "AcceptsMessageContainsExpectedReasonStringComparison")]
    [DataRow(
        "empty-guest",
        "credential is empty",
        "AcceptsMessageContainsExpectedReasonStringComparison")]
    [DataRow(
        "scheme",
        "scheme is not Bearer",
        "AcceptsMessageContainsExpectedReasonStringComparison")]
    [DataRow(
        "spaces",
        "prohibited characters",
        "AcceptsMessageContainsExpectedReasonStringComparison")]
    [DataRow(
        "control",
        "prohibited characters",
        "AcceptsMessageContainsExpectedReasonStringComparison")]
    [DataRow(
        "nonAscii",
        "prohibited characters",
        "AcceptsMessageContainsExpectedReasonStringComparison")]
    [DataRow(
        "oversized",
        "permitted length",
        "AcceptsMessageContainsExpectedReasonStringComparison")]
    [DataRow("combined", "combined values", "AcceptsMessageContainsExpectedReasonStringComparison")]
    [DataRow(
        "missing",
        "registered credential is missing",
        "AcceptsContainsGameSessionConnectStringComparison")]
    [DataRow(
        "duplicate-user",
        "more than once",
        "AcceptsContainsGameSessionConnectStringComparison")]
    [DataRow(
        "duplicate-guest",
        "more than once",
        "AcceptsContainsGameSessionConnectStringComparison")]
    [DataRow("mixed", "supplied together", "AcceptsContainsGameSessionConnectStringComparison")]
    [DataRow("empty", "credential is empty", "AcceptsContainsGameSessionConnectStringComparison")]
    [DataRow(
        "empty-guest",
        "credential is empty",
        "AcceptsContainsGameSessionConnectStringComparison")]
    [DataRow("scheme", "scheme is not Bearer", "AcceptsContainsGameSessionConnectStringComparison")]
    [DataRow(
        "spaces",
        "prohibited characters",
        "AcceptsContainsGameSessionConnectStringComparison")]
    [DataRow(
        "control",
        "prohibited characters",
        "AcceptsContainsGameSessionConnectStringComparison")]
    [DataRow(
        "nonAscii",
        "prohibited characters",
        "AcceptsContainsGameSessionConnectStringComparison")]
    [DataRow("oversized", "permitted length", "AcceptsContainsGameSessionConnectStringComparison")]
    [DataRow("combined", "combined values", "AcceptsContainsGameSessionConnectStringComparison")]
    [DataRow(
        "missing",
        "registered credential is missing",
        "AcceptsMessageContainsStringComparison")]
    [DataRow("duplicate-user", "more than once", "AcceptsMessageContainsStringComparison")]
    [DataRow("duplicate-guest", "more than once", "AcceptsMessageContainsStringComparison")]
    [DataRow("mixed", "supplied together", "AcceptsMessageContainsStringComparison")]
    [DataRow("empty", "credential is empty", "AcceptsMessageContainsStringComparison")]
    [DataRow("empty-guest", "credential is empty", "AcceptsMessageContainsStringComparison")]
    [DataRow("scheme", "scheme is not Bearer", "AcceptsMessageContainsStringComparison")]
    [DataRow("spaces", "prohibited characters", "AcceptsMessageContainsStringComparison")]
    [DataRow("control", "prohibited characters", "AcceptsMessageContainsStringComparison")]
    [DataRow("nonAscii", "prohibited characters", "AcceptsMessageContainsStringComparison")]
    [DataRow("oversized", "permitted length", "AcceptsMessageContainsStringComparison")]
    [DataRow("combined", "combined values", "AcceptsMessageContainsStringComparison")]
    public async Task Connect_InvalidHeaders_AcceptsExpectedConditionsAsync(
        string scenario,
        string expectedReason,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        var service = new GameSessionGrpcService(
            new GameSessionCatalog(context),
            database.Coordinator,
            identities,
            new TestRoomSessionService(),
            factory.CreateLogger<GameSessionGrpcService>());
        var call = new GameSessionTestCallContext("unused");
        var http = new DefaultHttpContext();
        http.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.10");
        call.UserState["TestHttpContext"] = http;
        call.RequestHeaders.Clear();
        SetInvalidAuthenticationHeaders(call.RequestHeaders, scenario);
        call.RequestHeaders.Add("x-forwarded-for", "203.0.113.5");
        var transport = new FailingGameSessionTransport(
            database.GameId,
            new InvalidOperationException("The rejected request must not enter the stream."));
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.Connect(transport, transport, call));
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
        observations["AcceptsMessageContainsExpectedReasonStringComparison"] = message.Contains(
            expectedReason,
            StringComparison.Ordinal);
        observations["AcceptsContainsGameSessionConnectStringComparison"] = message.Contains(
            "GameSession.Connect",
            StringComparison.Ordinal);
        observations["AcceptsMessageContainsStringComparison"] = message.Contains(
            "192.0.2.10",
            StringComparison.Ordinal);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow(
        "missing",
        "registered credential is missing",
        "RejectsMessageContainsStringComparison")]
    [DataRow("duplicate-user", "more than once", "RejectsMessageContainsStringComparison")]
    [DataRow("duplicate-guest", "more than once", "RejectsMessageContainsStringComparison")]
    [DataRow("mixed", "supplied together", "RejectsMessageContainsStringComparison")]
    [DataRow("empty", "credential is empty", "RejectsMessageContainsStringComparison")]
    [DataRow("empty-guest", "credential is empty", "RejectsMessageContainsStringComparison")]
    [DataRow("scheme", "scheme is not Bearer", "RejectsMessageContainsStringComparison")]
    [DataRow("spaces", "prohibited characters", "RejectsMessageContainsStringComparison")]
    [DataRow("control", "prohibited characters", "RejectsMessageContainsStringComparison")]
    [DataRow("nonAscii", "prohibited characters", "RejectsMessageContainsStringComparison")]
    [DataRow("oversized", "permitted length", "RejectsMessageContainsStringComparison")]
    [DataRow("combined", "combined values", "RejectsMessageContainsStringComparison")]
    [DataRow(
        "missing",
        "registered credential is missing",
        "RejectsPRIVATETOKENMARKERStringComparison")]
    [DataRow("duplicate-user", "more than once", "RejectsPRIVATETOKENMARKERStringComparison")]
    [DataRow("duplicate-guest", "more than once", "RejectsPRIVATETOKENMARKERStringComparison")]
    [DataRow("mixed", "supplied together", "RejectsPRIVATETOKENMARKERStringComparison")]
    [DataRow("empty", "credential is empty", "RejectsPRIVATETOKENMARKERStringComparison")]
    [DataRow("empty-guest", "credential is empty", "RejectsPRIVATETOKENMARKERStringComparison")]
    [DataRow("scheme", "scheme is not Bearer", "RejectsPRIVATETOKENMARKERStringComparison")]
    [DataRow("spaces", "prohibited characters", "RejectsPRIVATETOKENMARKERStringComparison")]
    [DataRow("control", "prohibited characters", "RejectsPRIVATETOKENMARKERStringComparison")]
    [DataRow("nonAscii", "prohibited characters", "RejectsPRIVATETOKENMARKERStringComparison")]
    [DataRow("oversized", "permitted length", "RejectsPRIVATETOKENMARKERStringComparison")]
    [DataRow("combined", "combined values", "RejectsPRIVATETOKENMARKERStringComparison")]
    public async Task Connect_InvalidHeaders_RejectsExpectedConditionsAsync(
        string scenario,
        string expectedReason,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        var service = new GameSessionGrpcService(
            new GameSessionCatalog(context),
            database.Coordinator,
            identities,
            new TestRoomSessionService(),
            factory.CreateLogger<GameSessionGrpcService>());
        var call = new GameSessionTestCallContext("unused");
        var http = new DefaultHttpContext();
        http.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.10");
        call.UserState["TestHttpContext"] = http;
        call.RequestHeaders.Clear();
        SetInvalidAuthenticationHeaders(call.RequestHeaders, scenario);
        call.RequestHeaders.Add("x-forwarded-for", "203.0.113.5");
        var transport = new FailingGameSessionTransport(
            database.GameId,
            new InvalidOperationException("The rejected request must not enter the stream."));
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.Connect(transport, transport, call));
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
        observations["RejectsMessageContainsStringComparison"] = message.Contains(
            "203.0.113.5",
            StringComparison.Ordinal);
        observations["RejectsPRIVATETOKENMARKERStringComparison"] = message.Contains(
            "PRIVATE_TOKEN_MARKER",
            StringComparison.Ordinal);
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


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
    public async Task Connect_InvalidHeaders_OmitsExceptionAsync(
        string scenario,
        string expectedReason)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        var identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        var service = new GameSessionGrpcService(
            new GameSessionCatalog(context),
            database.Coordinator,
            identities,
            new TestRoomSessionService(),
            factory.CreateLogger<GameSessionGrpcService>());
        var call = new GameSessionTestCallContext("unused");
        var http = new DefaultHttpContext();
        http.Connection.RemoteIpAddress = IPAddress.Parse("192.0.2.10");
        call.UserState["TestHttpContext"] = http;
        call.RequestHeaders.Clear();
        SetInvalidAuthenticationHeaders(call.RequestHeaders, scenario);
        call.RequestHeaders.Add("x-forwarded-for", "203.0.113.5");
        var transport = new FailingGameSessionTransport(
            database.GameId,
            new InvalidOperationException("The rejected request must not enter the stream."));
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.Connect(transport, transport, call));
        (LogLevel level, string message, Exception? exception) = logs.Entries.Single();
        Assert.IsNull(exception);
    }


    [TestMethod]
    [DataRow(false, StatusCode.Unavailable)]
    [DataRow(true, StatusCode.Aborted)]
    public async Task Connect_StorageFailure_ThrowsAsyncConnectTransportTransportCallAsync(
        bool concurrency,
        StatusCode expectedStatus)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        var identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        var call = new GameSessionTestCallContext(identity.Credential);
        Exception databaseFailure = concurrency ? new DbUpdateConcurrencyException(
            "PRIVATE_STORAGE_VALUE") : new DbUpdateException("PRIVATE_STORAGE_VALUE");
        var transport = new FailingGameSessionTransport(database.GameId, databaseFailure);
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => service.Connect(transport, transport, call));
        if (!concurrency)
        {
        }
    }


    [TestMethod]
    [DataRow(false, StatusCode.Unavailable)]
    [DataRow(true, StatusCode.Aborted)]
    public async Task Connect_StorageFailure_MatchesFailureStatusCodeAsync(
        bool concurrency,
        StatusCode expectedStatus)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        var identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        var call = new GameSessionTestCallContext(identity.Credential);
        Exception databaseFailure = concurrency ? new DbUpdateConcurrencyException(
            "PRIVATE_STORAGE_VALUE") : new DbUpdateException("PRIVATE_STORAGE_VALUE");
        var transport = new FailingGameSessionTransport(database.GameId, databaseFailure);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.Connect(transport, transport, call));
        Assert.AreEqual(expectedStatus, failure.StatusCode);
        if (!concurrency)
        {
        }
    }


    [TestMethod]
    [DataRow(false, StatusCode.Unavailable)]
    [DataRow(true, StatusCode.Aborted)]
    public async Task Connect_StorageFailure_RejectsDetailContainsPRIVATEStringComparisonAsync(
        bool concurrency,
        StatusCode expectedStatus)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        var identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        var call = new GameSessionTestCallContext(identity.Credential);
        Exception databaseFailure = concurrency ? new DbUpdateConcurrencyException(
            "PRIVATE_STORAGE_VALUE") : new DbUpdateException("PRIVATE_STORAGE_VALUE");
        var transport = new FailingGameSessionTransport(database.GameId, databaseFailure);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.Connect(transport, transport, call));
        Assert.IsFalse(failure.Status.Detail.Contains("PRIVATE_", StringComparison.Ordinal));
        if (!concurrency)
        {
        }
    }


    [TestMethod]
    [DataRow(false, StatusCode.Unavailable)]
    public async Task
        Connect_StorageFailure_MatchesTrailersGetValueGrpcFailureCodesTrailerKey4Async(
        bool concurrency,
        StatusCode expectedStatus)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        var identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        var call = new GameSessionTestCallContext(identity.Credential);
        Exception databaseFailure = concurrency ? new DbUpdateConcurrencyException(
            "PRIVATE_STORAGE_VALUE") : new DbUpdateException("PRIVATE_STORAGE_VALUE");
        var transport = new FailingGameSessionTransport(database.GameId, databaseFailure);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.Connect(transport, transport, call));
        if (!concurrency)
        {
            Assert.AreEqual(
                GrpcFailureCodes.ServerUnavailable,
                failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        }
    }


    [TestMethod]
    public async Task Connect_MoveWriteFails_ThrowsAsyncBlackResponseStreamTimeoutTokenAsync()
    {
        using var logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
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
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        _ = await context.Moves.CountAsync();
        _ = logs.Entries.Any(
            entry => entry.Message.Contains("Database operation failed", StringComparison.Ordinal));
        _ = logs.Entries.Any(
            entry => entry.Message.Contains("PRIVATE_MOVE_VALUE", StringComparison.Ordinal));
    }


    [TestMethod]
    [DataRow("MatchesFailureStatusCode")]
    [DataRow("MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow("MatchesFailureStatusDetail")]
    [DataRow("MatchesContextMovesCountAsync")]
    public async Task Connect_MoveWriteFails_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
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
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        observations["MatchesFailureStatusCode"] = (
            (object? )(StatusCode.Unavailable),
            (object? )(failure.StatusCode));
        observations["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"] = (
            (object? )(GrpcFailureCodes.ServerUnavailable),
            (object? )(failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey)));
        observations["MatchesFailureStatusDetail"] = (
            (object? )(DatabaseConnectionSettings.OperationFailureMessage),
            (object? )(failure.Status.Detail));
        observations["MatchesContextMovesCountAsync"] = (
            (object? )(0),
            (object? )(await context.Moves.CountAsync()));
        _ = logs.Entries.Any(
            entry => entry.Message.Contains("Database operation failed", StringComparison.Ordinal));
        _ = logs.Entries.Any(
            entry => entry.Message.Contains("PRIVATE_MOVE_VALUE", StringComparison.Ordinal));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task Connect_MoveWriteFails_AcceptsDatabaseOperationFailedStringComparisonAsync()
    {
        using var logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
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
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        _ = await context.Moves.CountAsync();
        Assert.IsTrue(
            logs.Entries.Any(
                entry => entry.Message.Contains(
                    "Database operation failed",
                    StringComparison.Ordinal)));
        _ = logs.Entries.Any(
            entry => entry.Message.Contains("PRIVATE_MOVE_VALUE", StringComparison.Ordinal));
    }


    [TestMethod]
    public async Task Connect_MoveWriteFails_RejectsPRIVATEMOVEVALUEStringComparisonAsync()
    {
        using var logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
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
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        _ = await context.Moves.CountAsync();
        _ = logs.Entries.Any(
            entry => entry.Message.Contains("Database operation failed", StringComparison.Ordinal));
        Assert.IsFalse(
            logs.Entries.Any(
                entry => entry.Message.Contains("PRIVATE_MOVE_VALUE", StringComparison.Ordinal)));
    }


    [TestMethod]
    [DataRow("AcceptsWriteCompletionOrExpectedTransportFailure")]
    [DataRow("AcceptsRevoked")]
    public async Task Connect_RevokedGuest_AcceptsExpectedConditionsAsync(string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        RpcException? writeFailure = null;
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException failure)
        {
            writeFailure = failure;
        }

        observations["AcceptsWriteCompletionOrExpectedTransportFailure"] = writeFailure is null
            || writeFailure.StatusCode is StatusCode.Unauthenticated or StatusCode.Cancelled;
        RpcException rejected = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        Game stored = await host.Database.ReadAsync();
        using AtariGoDbContext context = host.Database.CreateContext();
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> retry = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await retry.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException reconnect = await ExceptionRecorder.RecordAsync<RpcException>(
            () => retry.ResponseStream.MoveNext(timeout.Token));
        observations["AcceptsRevoked"] = revoked;
        _ = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task Connect_RevokedGuest_ThrowsAsyncBlackResponseStreamTimeoutTokenAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException)
        {
        }

        RpcException rejected = await Assert.ThrowsAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        Game stored = await host.Database.ReadAsync();
        using AtariGoDbContext context = host.Database.CreateContext();
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> retry = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await retry.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException reconnect = await ExceptionRecorder.RecordAsync<RpcException>(
            () => retry.ResponseStream.MoveNext(timeout.Token));
        _ = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
    }


    [TestMethod]
    public async Task Connect_RevokedGuest_ThrowsAsyncResponseStreamMoveNextTimeoutToken3Async()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException)
        {
        }

        RpcException rejected = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        Game stored = await host.Database.ReadAsync();
        using AtariGoDbContext context = host.Database.CreateContext();
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> retry = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await retry.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException reconnect = await Assert.ThrowsAsync<RpcException>(
            () => retry.ResponseStream.MoveNext(timeout.Token));
        _ = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
    }


    [TestMethod]
    [DataRow("MatchesRejectedStatusCode")]
    [DataRow("MatchesReconnectStatusCode")]
    [DataRow("MatchesStoredStateVersion")]
    [DataRow("MatchesContextMovesCount")]
    public async Task Connect_RevokedGuest_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException)
        {
        }

        RpcException rejected = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        Game stored = await host.Database.ReadAsync();
        using AtariGoDbContext context = host.Database.CreateContext();
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> retry = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await retry.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException reconnect = await ExceptionRecorder.RecordAsync<RpcException>(
            () => retry.ResponseStream.MoveNext(timeout.Token));
        observations["MatchesRejectedStatusCode"] = (
            (object? )(StatusCode.Unauthenticated),
            (object? )(rejected.StatusCode));
        observations["MatchesReconnectStatusCode"] = (
            (object? )(StatusCode.Unauthenticated),
            (object? )(reconnect.StatusCode));
        observations["MatchesStoredStateVersion"] = (
            (object? )(start.Version),
            (object? )(stored.StateVersion));
        observations["MatchesContextMovesCount"] = (
            (object? )(0),
            (object? )(context.Moves.Count()));
        _ = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task Connect_RevokedGuest_OmitsTrailersGetValueGrpcFailureCodesTrailerKeyAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException)
        {
        }

        RpcException rejected = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        Game stored = await host.Database.ReadAsync();
        using AtariGoDbContext context = host.Database.CreateContext();
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> retry = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await retry.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException reconnect = await ExceptionRecorder.RecordAsync<RpcException>(
            () => retry.ResponseStream.MoveNext(timeout.Token));
        Assert.IsNull(rejected.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        _ = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
    }


    [TestMethod]
    public async Task Connect_RevokedGuest_RejectsRevokeAsyncHostBlackIdentityCredentialAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        bool revoked = await host.Guests.RevokeAsync(host.BlackIdentity.Credential);
        try
        {
            await SendMoveAsync(black, start.Version, (0, 1));
        }
        catch (RpcException)
        {
        }

        RpcException rejected = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ReadToEndAsync(black.ResponseStream, timeout.Token));
        Game stored = await host.Database.ReadAsync();
        using AtariGoDbContext context = host.Database.CreateContext();
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> retry = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await retry.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException reconnect = await ExceptionRecorder.RecordAsync<RpcException>(
            () => retry.ResponseStream.MoveNext(timeout.Token));
        Assert.IsFalse(await host.Guests.RevokeAsync(host.BlackIdentity.Credential));
    }


    [TestMethod]
    [DataRow("MatchesCellStoneGameStoneStateBlack")]
    [DataRow("MatchesCellStoneGameStoneStateWhite")]
    [DataRow("MatchesRowCellColumnStone")]
    [DataRow("MatchesRowCellColumnStone2")]
    [DataRow("MatchesRowCellColumnStone3")]
    [DataRow("MatchesRowCellColumnStone4")]
    [DataRow("MatchesBlackEndWinner")]
    [DataRow("MatchesBlackEndEndReason")]
    [DataRow("MatchesBlackEndBlackCaptures")]
    [DataRow("MatchesWhiteEndVersion")]
    [DataRow("MatchesBlackEndCellsStone")]
    public async Task Connect_TwoAuthenticatedClients_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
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
        {
        }

        {
        }

        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesCellStoneGameStoneStateBlack" => (
                (object? )(2),
                (object? )(start.Cells.Count(cell => cell.Stone == GameStoneState.Black))),
            "MatchesCellStoneGameStoneStateWhite" => (
                (object? )(2),
                (object? )(start.Cells.Count(cell => cell.Stone == GameStoneState.White))),
            "MatchesRowCellColumnStone" => (
                (object? )(GameStoneState.Black),
                (object? )(start.Cells.Single(cell => cell.Row == 4 && cell.Column == 4).Stone)),
            "MatchesRowCellColumnStone2" => (
                (object? )(GameStoneState.White),
                (object? )(start.Cells.Single(cell => cell.Row == 3 && cell.Column == 4).Stone)),
            "MatchesRowCellColumnStone3" => (
                (object? )(GameStoneState.White),
                (object? )(start.Cells.Single(cell => cell.Row == 4 && cell.Column == 5).Stone)),
            "MatchesRowCellColumnStone4" => (
                (object? )(GameStoneState.Black),
                (object? )(start.Cells.Single(cell => cell.Row == 3 && cell.Column == 5).Stone)),
            "MatchesBlackEndWinner" => (
                (object? )(GameStoneState.Black),
                (object? )(blackEnd.Winner)),
            "MatchesBlackEndEndReason" => (
                (object? )("CaptureGoal"),
                (object? )(blackEnd.EndReason)),
            "MatchesBlackEndBlackCaptures" => ((object? )(1), (object? )(blackEnd.BlackCaptures)),
            "MatchesWhiteEndVersion" => (
                (object? )(blackEnd.Version),
                (object? )(whiteEnd.Version)),
            "MatchesBlackEndCellsStone" => (
                (object? )(GameStoneState.Empty),
                (object? )(blackEnd.Cells[0].Stone)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesWhiteStartCellsToArray")]
    [DataRow("MatchesWhiteEndCellsToArray")]
    public async Task Connect_TwoAuthenticatedClients_MatchesExpectedValues2Async(
        string observationName)
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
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
        (
            global::System.Collections.ICollection? expectedObservation,
            global::System.Collections.ICollection? actualObservation) = observationName switch
        {
            "MatchesWhiteStartCellsToArray" => (
                (start.Cells.ToArray()).Cast<object?>().ToArray(),
                (whiteStart.Cells.ToArray()).Cast<object?>().ToArray()),
            "MatchesWhiteEndCellsToArray" => (
                (blackEnd.Cells.ToArray()).Cast<object?>().ToArray(),
                (whiteEnd.Cells.ToArray()).Cast<object?>().ToArray()),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        CollectionAssert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task Connect_WrongGuest_ThrowsAsyncResponseStreamMoveNextTimeoutTokenAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call = client.Connect(
            Options("not-a-credential", timeout.Token));
        await call.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException exception = await Assert.ThrowsAsync<RpcException>(
            () => call.ResponseStream.MoveNext(timeout.Token));
    }


    [TestMethod]
    public async Task Connect_WrongGuest_MatchesExceptionStatusCodeAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call = client.Connect(
            Options("not-a-credential", timeout.Token));
        await call.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException exception = await ExceptionRecorder.RecordAsync<RpcException>(
            () => call.ResponseStream.MoveNext(timeout.Token));
        Assert.AreEqual(StatusCode.Unauthenticated, exception.StatusCode);
    }


    [TestMethod]
    public async Task
        Connect_FirstEventIsNotJoin_ThrowsAsyncResponseStreamMoveNextTimeoutTokenAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await call.RequestStream.WriteAsync(
            new GameSessionClientEvent {
                SendChatMessage = new SendChatMessage { Text = "Hello" } });
        RpcException exception = await Assert.ThrowsAsync<RpcException>(
            () => call.ResponseStream.MoveNext(timeout.Token));
    }


    [TestMethod]
    public async Task Connect_FirstEventIsNotJoin_MatchesExceptionStatusCodeAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await call.RequestStream.WriteAsync(
            new GameSessionClientEvent {
                SendChatMessage = new SendChatMessage { Text = "Hello" } });
        RpcException exception = await ExceptionRecorder.RecordAsync<RpcException>(
            () => call.ResponseStream.MoveNext(timeout.Token));
        Assert.AreEqual(StatusCode.InvalidArgument, exception.StatusCode);
    }


    [TestMethod]
    public async Task
        Connect_TwoCredentialTypes_ThrowsAsyncResponseStreamMoveNextTimeoutTokenAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        Metadata headers = new Metadata
        {
            {
                "x-guest-credential",
                host.BlackIdentity.Credential
            },
            {
                "authorization",
                "Bearer host"
            }
        };
        CallOptions options = new CallOptions(headers, cancellationToken: timeout.Token);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call = client.Connect(
            options);
        await call.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException exception = await Assert.ThrowsAsync<RpcException>(
            () => call.ResponseStream.MoveNext(timeout.Token));
    }


    [TestMethod]
    public async Task Connect_TwoCredentialTypes_MatchesExceptionStatusCodeAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        Metadata headers = new Metadata
        {
            {
                "x-guest-credential",
                host.BlackIdentity.Credential
            },
            {
                "authorization",
                "Bearer host"
            }
        };
        CallOptions options = new CallOptions(headers, cancellationToken: timeout.Token);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call = client.Connect(
            options);
        await call.RequestStream.WriteAsync(Join(host.Database.GameId));
        RpcException exception = await ExceptionRecorder.RecordAsync<RpcException>(
            () => call.ResponseStream.MoveNext(timeout.Token));
        Assert.AreEqual(StatusCode.Unauthenticated, exception.StatusCode);
    }


    [TestMethod]
    [DataRow("MatchesRejectionReason")]
    [DataRow("MatchesPlayedCellsStone")]
    public async Task Connect_GuestChat_MatchesExpectedValuesAsync(string observationName)
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await call.RequestStream.WriteAsync(Join(host.Database.GameId));
        await ReadSnapshotAsync(call.ResponseStream, "Waiting", timeout.Token);
        await call.RequestStream.WriteAsync(
            new GameSessionClientEvent {
                SendChatMessage = new SendChatMessage { Text = "Hello" } });
        ChatMessageRejected rejection = await ReadChatRejectionAsync(
            call.ResponseStream,
            timeout.Token);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            call.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(call, start.Version, (0, 1));
        GameSessionSnapshot played = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesRejectionReason" => (
                (object? )(ProtoChatRejectionReason.GuestNotAllowed),
                (object? )(rejection.Reason)),
            "MatchesPlayedCellsStone" => (
                (object? )(GameStoneState.Black),
                (object? )(played.Cells[1].Stone)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        Connect_ReplacedConnection_ThrowsAsyncPreviousResponseStreamTimeoutTokenAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> previous = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await previous.RequestStream.WriteAsync(Join(host.Database.GameId));
        await ReadSnapshotAsync(previous.ResponseStream, "Waiting", timeout.Token);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> restored = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await restored.RequestStream.WriteAsync(Join(host.Database.GameId));
        await ReadSnapshotAsync(restored.ResponseStream, "Waiting", timeout.Token);
        RpcException replaced = await Assert.ThrowsAsync<RpcException>(
            () => ReadToEndAsync(previous.ResponseStream, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            restored.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(restored, start.Version, (0, 1));
        GameSessionSnapshot played = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
    }


    [TestMethod]
    [DataRow("MatchesReplacedStatusCode")]
    [DataRow("MatchesPlayedCellsStone")]
    [DataRow("MatchesPlayedStatus")]
    public async Task Connect_ReplacedConnection_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> previous = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await previous.RequestStream.WriteAsync(Join(host.Database.GameId));
        await ReadSnapshotAsync(previous.ResponseStream, "Waiting", timeout.Token);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> restored = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        await restored.RequestStream.WriteAsync(Join(host.Database.GameId));
        await ReadSnapshotAsync(restored.ResponseStream, "Waiting", timeout.Token);
        RpcException replaced = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ReadToEndAsync(previous.ResponseStream, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot start = await ReadSnapshotAsync(
            restored.ResponseStream,
            "InProgress",
            timeout.Token);
        await SendMoveAsync(restored, start.Version, (0, 1));
        GameSessionSnapshot played = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);
        observations["MatchesReplacedStatusCode"] = (
            (object? )(StatusCode.AlreadyExists),
            (object? )(replaced.StatusCode));
        observations["MatchesPlayedCellsStone"] = (
            (object? )(GameStoneState.Black),
            (object? )(played.Cells[1].Stone));
        observations["MatchesPlayedStatus"] = ((object? )("InProgress"), (object? )(played.Status));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        Connect_TransportFailure_ThrowsAsyncConnectTransportTransportCallContextAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential);
        FailingGameSessionTransport transport = new FailingGameSessionTransport(
            database.GameId,
            new IOException("Simulated read failure."));
        RpcException exception = await Assert.ThrowsAsync<RpcException>(
            () => service.Connect(transport, transport, callContext));
        Game progress = await database.ReadAsync();
        _ = progress.GamePlayers.All(player => player.Result == "Pending");
    }


    [TestMethod]
    [DataRow("MatchesExceptionStatusCode")]
    [DataRow("MatchesProgressState")]
    public async Task Connect_TransportFailure_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential);
        FailingGameSessionTransport transport = new FailingGameSessionTransport(
            database.GameId,
            new IOException("Simulated read failure."));
        RpcException exception = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.Connect(transport, transport, callContext));
        Game progress = await database.ReadAsync();
        observations["MatchesExceptionStatusCode"] = (
            (object? )(StatusCode.Unavailable),
            (object? )(exception.StatusCode));
        observations["MatchesProgressState"] = ((object? )("Waiting"), (object? )(progress.State));
        _ = progress.GamePlayers.All(player => player.Result == "Pending");
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("OmitsProgressEndReason")]
    [DataRow("OmitsProgressFinishedAt")]
    public async Task Connect_TransportFailure_OmitsExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, object?>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential);
        FailingGameSessionTransport transport = new FailingGameSessionTransport(
            database.GameId,
            new IOException("Simulated read failure."));
        RpcException exception = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.Connect(transport, transport, callContext));
        Game progress = await database.ReadAsync();
        observations["OmitsProgressEndReason"] = progress.EndReason;
        observations["OmitsProgressFinishedAt"] = progress.FinishedAt;
        _ = progress.GamePlayers.All(player => player.Result == "Pending");
        object? actualObservation = observations[observationName];
        Assert.IsNull(actualObservation);
    }


    [TestMethod]
    public async Task Connect_TransportFailure_AcceptsPlayerPlayerResultPendingAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential);
        FailingGameSessionTransport transport = new FailingGameSessionTransport(
            database.GameId,
            new IOException("Simulated read failure."));
        RpcException exception = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.Connect(transport, transport, callContext));
        Game progress = await database.ReadAsync();
        Assert.IsTrue(progress.GamePlayers.All(player => player.Result == "Pending"));
    }


    [TestMethod]
    public async Task Connect_BothTasksFail_ThrowsAsyncConnectTransportTransportCallContextAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential);
        FailingGameSessionTransport transport = new FailingGameSessionTransport(
            database.GameId,
            new RpcException(new Status(StatusCode.InvalidArgument, "Invalid event.")))
        {
            WriteFailure = new IOException("Simulated paired write failure.")
        };
        RpcException exception = await Assert.ThrowsAsync<RpcException>(
            () => service.Connect(transport, transport, callContext));
    }


    [TestMethod]
    public async Task Connect_BothTasksFail_MatchesExceptionStatusCodeAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential);
        FailingGameSessionTransport transport = new FailingGameSessionTransport(
            database.GameId,
            new RpcException(new Status(StatusCode.InvalidArgument, "Invalid event.")))
        {
            WriteFailure = new IOException("Simulated paired write failure.")
        };
        RpcException exception = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.Connect(transport, transport, callContext));
        Assert.AreEqual(StatusCode.InvalidArgument, exception.StatusCode);
    }


    [TestMethod]
    [DataRow("Operation", "Game session stream closed by client.", "MatchesEntryLevel")]
    [DataRow("Rpc", "Game session RPC cancelled by client.", "MatchesEntryLevel")]
    [DataRow("Transport", "Game session transport closed by client.", "MatchesEntryLevel")]
    [DataRow("Operation", "Game session stream closed by client.", "MatchesEntryMessage")]
    [DataRow("Rpc", "Game session RPC cancelled by client.", "MatchesEntryMessage")]
    [DataRow("Transport", "Game session transport closed by client.", "MatchesEntryMessage")]
    [DataRow("Operation", "Game session stream closed by client.", "MatchesEntryException")]
    [DataRow("Rpc", "Game session RPC cancelled by client.", "MatchesEntryException")]
    [DataRow("Transport", "Game session transport closed by client.", "MatchesEntryException")]
    [DataRow("Operation", "Game session stream closed by client.", "MatchesDatabaseReadAsyncState")]
    [DataRow("Rpc", "Game session RPC cancelled by client.", "MatchesDatabaseReadAsyncState")]
    [DataRow(
        "Transport",
        "Game session transport closed by client.",
        "MatchesDatabaseReadAsyncState")]
    public async Task Connect_RequestedCancellation_MatchesExpectedValuesAsync(
        string failureKind,
        string expectedMessage,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = LoggerFactory.Create(
            builder => builder.SetMinimumLevel(LogLevel.Debug).AddProvider(logs));
        GameSessionGrpcService service = new GameSessionGrpcService(
            new GameSessionCatalog(context),
            database.Coordinator,
            identities,
            new TestRoomSessionService(),
            loggerFactory.CreateLogger<GameSessionGrpcService>());
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential,
            cancellation.Token);
        Exception failure = CreateCancellationFailure(failureKind);
        FailingGameSessionTransport transport = new FailingGameSessionTransport(
            database.GameId,
            failure)
        {
            ReadFailureCallback = cancellation.Cancel
        };
        await service.Connect(transport, transport, callContext);
        (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single(
            log => log.Message.StartsWith(expectedMessage, StringComparison.Ordinal));
        observations["MatchesEntryLevel"] = ((object? )(LogLevel.Debug), (object? )(entry.Level));
        observations["MatchesEntryMessage"] = (
            (object? )(expectedMessage + " GameId: " + database.GameId),
            (object? )(entry.Message));
        observations["MatchesEntryException"] = (
            (object? )(failure is IOException ? failure : null),
            (object? )(entry.Exception));
        _ = logs.Entries.All(log => log.Level < LogLevel.Warning);
        _ = database.Registry.GetPresence(database.GameId).BlackConnected;
        observations["MatchesDatabaseReadAsyncState"] = (
            (object? )("Waiting"),
            (object? )((await database.ReadAsync()).State));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("Operation", "Game session stream closed by client.")]
    [DataRow("Rpc", "Game session RPC cancelled by client.")]
    [DataRow("Transport", "Game session transport closed by client.")]
    public async Task Connect_RequestedCancellation_AcceptsLogLevelLogLevelWarningAsync(
        string failureKind,
        string expectedMessage)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = LoggerFactory.Create(
            builder => builder.SetMinimumLevel(LogLevel.Debug).AddProvider(logs));
        GameSessionGrpcService service = new GameSessionGrpcService(
            new GameSessionCatalog(context),
            database.Coordinator,
            identities,
            new TestRoomSessionService(),
            loggerFactory.CreateLogger<GameSessionGrpcService>());
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential,
            cancellation.Token);
        Exception failure = CreateCancellationFailure(failureKind);
        FailingGameSessionTransport transport = new FailingGameSessionTransport(
            database.GameId,
            failure)
        {
            ReadFailureCallback = cancellation.Cancel
        };
        await service.Connect(transport, transport, callContext);
        (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single(
            log => log.Message.StartsWith(expectedMessage, StringComparison.Ordinal));
        Assert.IsTrue(logs.Entries.All(log => log.Level < LogLevel.Warning));
        _ = database.Registry.GetPresence(database.GameId).BlackConnected;
        _ = (await database.ReadAsync()).State;
    }


    [TestMethod]
    [DataRow("Operation", "Game session stream closed by client.")]
    [DataRow("Rpc", "Game session RPC cancelled by client.")]
    [DataRow("Transport", "Game session transport closed by client.")]
    public async Task
        Connect_RequestedCancellation_RejectsGetPresenceDatabaseGameIdBlackConnectedAsync(
        string failureKind,
        string expectedMessage)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameStreamLogProvider logs = new GameStreamLogProvider();
        using ILoggerFactory loggerFactory = LoggerFactory.Create(
            builder => builder.SetMinimumLevel(LogLevel.Debug).AddProvider(logs));
        GameSessionGrpcService service = new GameSessionGrpcService(
            new GameSessionCatalog(context),
            database.Coordinator,
            identities,
            new TestRoomSessionService(),
            loggerFactory.CreateLogger<GameSessionGrpcService>());
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential,
            cancellation.Token);
        Exception failure = CreateCancellationFailure(failureKind);
        FailingGameSessionTransport transport = new FailingGameSessionTransport(
            database.GameId,
            failure)
        {
            ReadFailureCallback = cancellation.Cancel
        };
        await service.Connect(transport, transport, callContext);
        (LogLevel Level, string Message, Exception? Exception) entry = logs.Entries.Single(
            log => log.Message.StartsWith(expectedMessage, StringComparison.Ordinal));
        _ = logs.Entries.All(log => log.Level < LogLevel.Warning);
        Assert.IsFalse(database.Registry.GetPresence(database.GameId).BlackConnected);
        _ = (await database.ReadAsync()).State;
    }


    [TestMethod]
    [DataRow(StatusCode.Cancelled, false)]
    [DataRow(StatusCode.InvalidArgument, false)]
    [DataRow(StatusCode.InvalidArgument, true)]
    public async Task Connect_OtherRpcFailure_ThrowsAsyncConnectTransportTransportCallContextAsync(
        StatusCode statusCode,
        bool cancelRequest)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential,
            cancellation.Token);
        RpcException failure = new RpcException(new Status(statusCode, "Simulated RPC failure."));
        FailingGameSessionTransport transport = new FailingGameSessionTransport(
            database.GameId,
            failure)
        {
            ReadFailureCallback = cancelRequest ? cancellation.Cancel : null
        };
        RpcException actual = await Assert.ThrowsAsync<RpcException>(
            () => service.Connect(transport, transport, callContext));
        _ = database.Registry.GetPresence(database.GameId).BlackConnected;
    }


    [TestMethod]
    [DataRow(StatusCode.Cancelled, false)]
    [DataRow(StatusCode.InvalidArgument, false)]
    [DataRow(StatusCode.InvalidArgument, true)]
    public async Task Connect_OtherRpcFailure_KeepsActualAsync(
        StatusCode statusCode,
        bool cancelRequest)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential,
            cancellation.Token);
        RpcException failure = new RpcException(new Status(statusCode, "Simulated RPC failure."));
        FailingGameSessionTransport transport = new FailingGameSessionTransport(
            database.GameId,
            failure)
        {
            ReadFailureCallback = cancelRequest ? cancellation.Cancel : null
        };
        RpcException actual = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.Connect(transport, transport, callContext));
        Assert.AreSame(failure, actual);
        _ = database.Registry.GetPresence(database.GameId).BlackConnected;
    }


    [TestMethod]
    [DataRow(StatusCode.Cancelled, false)]
    [DataRow(StatusCode.InvalidArgument, false)]
    [DataRow(StatusCode.InvalidArgument, true)]
    public async Task Connect_OtherRpcFailure_MatchesActualStatusCodeAsync(
        StatusCode statusCode,
        bool cancelRequest)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential,
            cancellation.Token);
        RpcException failure = new RpcException(new Status(statusCode, "Simulated RPC failure."));
        FailingGameSessionTransport transport = new FailingGameSessionTransport(
            database.GameId,
            failure)
        {
            ReadFailureCallback = cancelRequest ? cancellation.Cancel : null
        };
        RpcException actual = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.Connect(transport, transport, callContext));
        Assert.AreEqual(statusCode, actual.StatusCode);
        _ = database.Registry.GetPresence(database.GameId).BlackConnected;
    }


    [TestMethod]
    [DataRow(StatusCode.Cancelled, false)]
    [DataRow(StatusCode.InvalidArgument, false)]
    [DataRow(StatusCode.InvalidArgument, true)]
    public async Task Connect_OtherRpcFailure_RejectsGetPresenceDatabaseGameIdBlackConnectedAsync(
        StatusCode statusCode,
        bool cancelRequest)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(
            TimeProvider.System,
            database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential,
            cancellation.Token);
        RpcException failure = new RpcException(new Status(statusCode, "Simulated RPC failure."));
        FailingGameSessionTransport transport = new FailingGameSessionTransport(
            database.GameId,
            failure)
        {
            ReadFailureCallback = cancelRequest ? cancellation.Cancel : null
        };
        RpcException actual = await ExceptionRecorder.RecordAsync<RpcException>(
            () => service.Connect(transport, transport, callContext));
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
            string value = scenario == "duplicate-user" ? "Bearer PRIVATE_TOKEN_MARKER" : "PRIVATE_TOKEN_MARKER";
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
            ["empty"] = "Bearer ",
            ["empty-guest"] = "",
            ["scheme"] = "Basic PRIVATE_TOKEN_MARKER",
            ["spaces"] = "Bearer PRIVATE_TOKEN_MARKER X",
            ["control"] = "Bearer PRIVATE_TOKEN_MARKER\t",
            ["nonAscii"] = "Bearer PRIVATE_TOKEN_MARKERé",
            ["oversized"] = "Bearer " + new string ('A', 45),
            ["combined"] = "Bearer PRIVATE_TOKEN_MARKER,PRIVATE_TOKEN_MARKER"
        };
        headers.Add(
            scenario == "empty-guest" ? "x-guest-credential" : "authorization",
            values[scenario]);
    }


    private static Exception CreateCancellationFailure(string failureKind)
    {
        return failureKind switch
        {
            "Operation" => new OperationCanceledException("Simulated cancellation."),
            "Rpc" => new RpcException(new Status(StatusCode.Cancelled, "Simulated cancellation.")),
            "Transport" => new IOException("Simulated transport cancellation."),
            _ => throw new ArgumentOutOfRangeException(nameof(failureKind))};
    }


    private static GameSessionGrpcService CreateService(
        AtariGoDbContext context,
        GameplayTestDatabase database,
        IGuestIdentityRegistry identities)
    {
        return new GameSessionGrpcService(
            new GameSessionCatalog(context),
            database.Coordinator,
            identities,
            new TestRoomSessionService(),
            NullLogger<GameSessionGrpcService>.Instance);
    }


    private static async Task AssignGuestAsync(
        AtariGoDbContext context,
        IssuedGuestIdentity identity)
    {
        GamePlayer player = context.GamePlayers.Single(player => player.StoneColor == "Black");
        player.GuestIdentityId = identity.Identity.GuestId;
        await context.SaveChangesAsync();
    }


    private static async Task ReadToEndAsync(
        IAsyncStreamReader<GameSessionServerEvent> stream,
        CancellationToken cancellationToken)
    {
        while (await stream.MoveNext(cancellationToken))
        {
        }
    }


    private static CallOptions Options(string credential, CancellationToken cancellationToken)
    {
        return new CallOptions(
            new Metadata { { "x-guest-credential", credential } },
            cancellationToken: cancellationToken);
    }


    private static GameSessionClientEvent Join(long gameId)
    {
        return new GameSessionClientEvent
        {
            JoinGame = new JoinGame
            {
                GameId = gameId
            }
        };
    }


    private static Task SendMoveAsync(
        AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call,
        long version,
        (int Row, int Column) position)
    {
        return call.RequestStream.WriteAsync(
            new GameSessionClientEvent {
                SubmitMove = new SubmitGameMove {
                    ActionId = Guid.NewGuid().ToString("N"),
                    ExpectedVersion = version,
                    Row = position.Row,
                    Column = position.Column } });
    }


    private static async Task<GameSessionSnapshot> ConfirmTurnAsync(
        AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> call,
        GameSessionSnapshot pending,
        CancellationToken cancellationToken)
    {
        if (!pending.TurnConfirmationPending)
        {
            throw new InvalidOperationException("The snapshot does not request turn confirmation.");
        }

        await call.RequestStream.WriteAsync(
            new GameSessionClientEvent {
                AcknowledgeTurn = new AcknowledgeGameTurn {
                    Version = pending.TurnConfirmationVersion } });
        while (await call.ResponseStream.MoveNext(cancellationToken))
        {
            GameSessionSnapshot? snapshot = call.ResponseStream.Current.Snapshot;
            if (snapshot is not null && snapshot.Version > pending.Version && !snapshot.TurnConfirmationPending)
            {
                return snapshot;
            }
        }

        throw new InvalidOperationException("The turn confirmation was not received.");
    }


    private static async Task<GameSessionSnapshot> ReadSnapshotAsync(
        IAsyncStreamReader<GameSessionServerEvent> stream,
        string status,
        CancellationToken token)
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
        IAsyncStreamReader<GameSessionServerEvent> stream,
        int turn,
        CancellationToken token)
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
        IAsyncStreamReader<GameSessionServerEvent> stream,
        CancellationToken token)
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
