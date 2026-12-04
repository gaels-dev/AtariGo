using Microsoft.EntityFrameworkCore;
using Grpc.Core;
using Grpc.Net.Client;
using AtariGo.Contracts;
using AtariGo.Server.Application.Friendships;
using AtariGo.Server.Data;

namespace AtariGo.Server.Tests.Friends;
[TestClass]
[TestCategory("Integration")]
public sealed class FriendshipsGrpcServiceTests
{
    private const int TestTimeoutSeconds = 10;

    [TestMethod]
    [DataRow("AcceptsResponseStreamMoveNextTimeoutToken")]
    [DataRow("AcceptsResponseStreamMoveNextTimeoutToken2")]
    [DataRow("AcceptsResponseStreamMoveNextTimeoutToken3")]
    [DataRow("AcceptsHostReceived")]
    [DataRow("AcceptsGuestReceived")]
    [DataRow("AcceptsReceivedSnapshot")]
    public async Task RemoveFriendship_TwoConnectedClients_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var sessions = new Session.SessionClient(channel);
        var friendships = new Friendships.FriendshipsClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host = sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        observations["AcceptsResponseStreamMoveNextTimeoutToken"] = await host.ResponseStream.MoveNext(
            timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest = sessions.Connect(
            Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        observations["AcceptsResponseStreamMoveNextTimeoutToken2"] = await guest.ResponseStream.MoveNext(
            timeout.Token);
        observations["AcceptsResponseStreamMoveNextTimeoutToken3"] = await host.ResponseStream.MoveNext(
            timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 },
            Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected = sessions.Connect(
            Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);
        observations["AcceptsHostReceived"] = hostReceived;
        observations["AcceptsGuestReceived"] = guestReceived;
        _ = await context.Friendships.AnyAsync();
        observations["AcceptsReceivedSnapshot"] = receivedSnapshot;
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesRemovedStatus")]
    [DataRow("MatchesResponseStreamCurrentFriendshipRemovedFriendUserId")]
    [DataRow("MatchesResponseStreamCurrentFriendshipRemovedFriendUserId2")]
    public async Task RemoveFriendship_TwoConnectedClients_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var sessions = new Session.SessionClient(channel);
        var friendships = new Friendships.FriendshipsClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host = sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        _ = await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest = sessions.Connect(
            Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        _ = await guest.ResponseStream.MoveNext(timeout.Token);
        _ = await host.ResponseStream.MoveNext(timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 },
            Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected = sessions.Connect(
            Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);
        observations["MatchesRemovedStatus"] = (
            (object? )(RemoveFriendshipStatus.Removed),
            (object? )(removed.Status));
        observations["MatchesResponseStreamCurrentFriendshipRemovedFriendUserId"] = (
            (object? )(2),
            (object? )(host.ResponseStream.Current.FriendshipRemoved.FriendUserId));
        observations["MatchesResponseStreamCurrentFriendshipRemovedFriendUserId2"] = (
            (object? )(1),
            (object? )(guest.ResponseStream.Current.FriendshipRemoved.FriendUserId));
        _ = await context.Friendships.AnyAsync();
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task RemoveFriendship_TwoConnectedClients_RejectsContextFriendshipsAnyAsyncAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var sessions = new Session.SessionClient(channel);
        var friendships = new Friendships.FriendshipsClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host = sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        _ = await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest = sessions.Connect(
            Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        _ = await guest.ResponseStream.MoveNext(timeout.Token);
        _ = await host.ResponseStream.MoveNext(timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 },
            Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected = sessions.Connect(
            Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);
        Assert.IsFalse(await context.Friendships.AnyAsync());
    }


    [TestMethod]
    public async Task RemoveFriendship_TwoConnectedClients_HasCountAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var sessions = new Session.SessionClient(channel);
        var friendships = new Friendships.FriendshipsClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host = sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        _ = await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest = sessions.Connect(
            Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        _ = await guest.ResponseStream.MoveNext(timeout.Token);
        _ = await host.ResponseStream.MoveNext(timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 },
            Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected = sessions.Connect(
            Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);
        _ = await context.Friendships.AnyAsync();
        Assert.HasCount(0, reconnected.ResponseStream.Current.FriendPresenceSnapshot.Friends);
    }


    [TestMethod]
    public async Task
        RemoveFriendship_InvalidSessionOrTarget_ThrowsAsyncNewRemoveFriendshipRequestFriendUserIdResponseAsyncAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        RpcException missingToken = await Assert.ThrowsAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 }).ResponseAsync);
        RpcException invalidSession = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 },
                Options("invalid", CancellationToken.None)).ResponseAsync);
        RpcException self = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 1 },
                Options("host", CancellationToken.None)).ResponseAsync);
    }


    [TestMethod]
    public async Task
        RemoveFriendship_InvalidSessionOrTarget_ThrowsAsyncInvalidCancellationTokenNoneResponseAsync2Async()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        RpcException missingToken = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 }).ResponseAsync);
        RpcException invalidSession = await Assert.ThrowsAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 },
                Options("invalid", CancellationToken.None)).ResponseAsync);
        RpcException self = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 1 },
                Options("host", CancellationToken.None)).ResponseAsync);
    }


    [TestMethod]
    public async Task
        RemoveFriendship_InvalidSessionOrTarget_ThrowsAsyncHostCancellationTokenNoneResponseAsync3Async()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        RpcException missingToken = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 }).ResponseAsync);
        RpcException invalidSession = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 },
                Options("invalid", CancellationToken.None)).ResponseAsync);
        RpcException self = await Assert.ThrowsAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 1 },
                Options("host", CancellationToken.None)).ResponseAsync);
    }


    [TestMethod]
    [DataRow("MatchesMissingTokenStatusCode")]
    [DataRow("MatchesInvalidSessionStatusCode")]
    [DataRow("MatchesSelfStatusCode")]
    public async Task RemoveFriendship_InvalidSessionOrTarget_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        RpcException missingToken = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 }).ResponseAsync);
        RpcException invalidSession = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 },
                Options("invalid", CancellationToken.None)).ResponseAsync);
        RpcException self = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 1 },
                Options("host", CancellationToken.None)).ResponseAsync);
        observations["MatchesMissingTokenStatusCode"] = (
            (object? )(StatusCode.Unauthenticated),
            (object? )(missingToken.StatusCode));
        observations["MatchesInvalidSessionStatusCode"] = (
            (object? )(StatusCode.Unauthenticated),
            (object? )(invalidSession.StatusCode));
        observations["MatchesSelfStatusCode"] = (
            (object? )(StatusCode.InvalidArgument),
            (object? )(self.StatusCode));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("read", StatusCode.Unavailable)]
    [DataRow("transientRead", StatusCode.Unavailable)]
    [DataRow("save", StatusCode.Unavailable)]
    [DataRow("transientSave", StatusCode.Unavailable)]
    [DataRow("conflict", StatusCode.Aborted)]
    [DataRow("argument", StatusCode.Unknown)]
    [DataRow("range", StatusCode.Unknown)]
    [DataRow("targetArgument", StatusCode.InvalidArgument)]
    [DataRow("targetRange", StatusCode.InvalidArgument)]
    public async Task
        RemoveFriendship_Failure_ThrowsExactlyAsyncHostCancellationTokenNoneResponseAsyncAsync(
        string failureKind,
        StatusCode expectedStatus)
    {
        var service = new FailingFriendshipsService(() => FailRemovalAsync(failureKind));
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            friendshipsService: service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 },
                Options("host", CancellationToken.None)).ResponseAsync);
    }


    [TestMethod]
    [DataRow("read", StatusCode.Unavailable, "MatchesFailureStatusCode")]
    [DataRow("transientRead", StatusCode.Unavailable, "MatchesFailureStatusCode")]
    [DataRow("save", StatusCode.Unavailable, "MatchesFailureStatusCode")]
    [DataRow("transientSave", StatusCode.Unavailable, "MatchesFailureStatusCode")]
    [DataRow("conflict", StatusCode.Aborted, "MatchesFailureStatusCode")]
    [DataRow("argument", StatusCode.Unknown, "MatchesFailureStatusCode")]
    [DataRow("range", StatusCode.Unknown, "MatchesFailureStatusCode")]
    [DataRow("targetArgument", StatusCode.InvalidArgument, "MatchesFailureStatusCode")]
    [DataRow("targetRange", StatusCode.InvalidArgument, "MatchesFailureStatusCode")]
    [DataRow("read", StatusCode.Unavailable, "MatchesServiceInvocationCount")]
    [DataRow("transientRead", StatusCode.Unavailable, "MatchesServiceInvocationCount")]
    [DataRow("save", StatusCode.Unavailable, "MatchesServiceInvocationCount")]
    [DataRow("transientSave", StatusCode.Unavailable, "MatchesServiceInvocationCount")]
    [DataRow("conflict", StatusCode.Aborted, "MatchesServiceInvocationCount")]
    [DataRow("argument", StatusCode.Unknown, "MatchesServiceInvocationCount")]
    [DataRow("range", StatusCode.Unknown, "MatchesServiceInvocationCount")]
    [DataRow("targetArgument", StatusCode.InvalidArgument, "MatchesServiceInvocationCount")]
    [DataRow("targetRange", StatusCode.InvalidArgument, "MatchesServiceInvocationCount")]
    public async Task RemoveFriendship_Failure_MatchesExpectedValuesAsync(
        string failureKind,
        StatusCode expectedStatus,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var service = new FailingFriendshipsService(() => FailRemovalAsync(failureKind));
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            friendshipsService: service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 },
                Options("host", CancellationToken.None)).ResponseAsync);
        observations["MatchesFailureStatusCode"] = (
            (object? )(expectedStatus),
            (object? )(failure.StatusCode));
        observations["MatchesServiceInvocationCount"] = (
            (object? )(1),
            (object? )(service.InvocationCount));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("read", StatusCode.Unavailable)]
    [DataRow("transientRead", StatusCode.Unavailable)]
    [DataRow("save", StatusCode.Unavailable)]
    [DataRow("transientSave", StatusCode.Unavailable)]
    [DataRow("conflict", StatusCode.Aborted)]
    [DataRow("argument", StatusCode.Unknown)]
    [DataRow("range", StatusCode.Unknown)]
    [DataRow("targetArgument", StatusCode.InvalidArgument)]
    [DataRow("targetRange", StatusCode.InvalidArgument)]
    public async Task RemoveFriendship_Failure_RejectsDetailContainsPrivateStringComparisonAsync(
        string failureKind,
        StatusCode expectedStatus)
    {
        var service = new FailingFriendshipsService(() => FailRemovalAsync(failureKind));
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            friendshipsService: service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 },
                Options("host", CancellationToken.None)).ResponseAsync);
        Assert.IsFalse(failure.Status.Detail.Contains("Private", StringComparison.Ordinal));
    }


    [TestMethod]
    [DataRow(StatusCode.Cancelled)]
    [DataRow(StatusCode.PermissionDenied)]
    public async Task
        RemoveFriendship_GrpcFailure_ThrowsExactlyAsyncHostCancellationTokenNoneResponseAsyncAsync(
        StatusCode status)
    {
        var service = new FailingFriendshipsService(
            () => throw new RpcException(new Status(status, "Controlled failure.")));
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            friendshipsService: service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 },
                Options("host", CancellationToken.None)).ResponseAsync);
    }


    [TestMethod]
    [DataRow(StatusCode.Cancelled, "MatchesFailureStatusCode")]
    [DataRow(StatusCode.PermissionDenied, "MatchesFailureStatusCode")]
    [DataRow(StatusCode.Cancelled, "MatchesFailureStatusDetail")]
    [DataRow(StatusCode.PermissionDenied, "MatchesFailureStatusDetail")]
    [DataRow(StatusCode.Cancelled, "MatchesServiceInvocationCount")]
    [DataRow(StatusCode.PermissionDenied, "MatchesServiceInvocationCount")]
    public async Task RemoveFriendship_GrpcFailure_MatchesExpectedValuesAsync(
        StatusCode status,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var service = new FailingFriendshipsService(
            () => throw new RpcException(new Status(status, "Controlled failure.")));
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            friendshipsService: service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 },
                Options("host", CancellationToken.None)).ResponseAsync);
        observations["MatchesFailureStatusCode"] = (
            (object? )(status),
            (object? )(failure.StatusCode));
        observations["MatchesFailureStatusDetail"] = (
            (object? )("Controlled failure."),
            (object? )(failure.Status.Detail));
        observations["MatchesServiceInvocationCount"] = (
            (object? )(1),
            (object? )(service.InvocationCount));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public async Task
        RemoveFriendship_NonpositiveIdentifier_ThrowsExactlyAsyncHostCancellationTokenNoneResponseAsyncAsync(
        int friendUserId)
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        var removal = new RemoveFriendshipRequest
        {
            FriendUserId = friendUserId
        };
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                removal,
                Options("host", CancellationToken.None)).ResponseAsync);
    }


    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public async Task RemoveFriendship_NonpositiveIdentifier_MatchesFailureStatusCodeAsync(
        int friendUserId)
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        var removal = new RemoveFriendshipRequest
        {
            FriendUserId = friendUserId
        };
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                removal,
                Options("host", CancellationToken.None)).ResponseAsync);
        Assert.AreEqual(StatusCode.InvalidArgument, failure.StatusCode);
    }


    [TestMethod]
    public async Task
        RemoveFriendship_DeleteFails_ThrowsExactlyAsyncHostCancellationTokenNoneResponseAsyncAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            INSERT INTO Friendships VALUES (1, 2, '2026-01-01');
            CREATE TRIGGER RejectFriendshipDeletion BEFORE DELETE ON Friendships
            BEGIN
                SELECT RAISE(ABORT, 'Private database detail.');
            END;
            """);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        var removal = new RemoveFriendshipRequest
        {
            FriendUserId = 2
        };
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                removal,
                Options("host", CancellationToken.None)).ResponseAsync);
        _ = await context.Friendships.CountAsync();
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER RejectFriendshipDeletion;");
        RemoveFriendshipResponse retried = await client.RemoveFriendshipAsync(
            removal,
            Options("host", CancellationToken.None));
        _ = await context.Friendships.AnyAsync();
    }


    [TestMethod]
    [DataRow("MatchesFailureStatusCode")]
    [DataRow("MatchesContextFriendshipsCountAsync")]
    [DataRow("MatchesRetriedStatus")]
    public async Task RemoveFriendship_DeleteFails_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            INSERT INTO Friendships VALUES (1, 2, '2026-01-01');
            CREATE TRIGGER RejectFriendshipDeletion BEFORE DELETE ON Friendships
            BEGIN
                SELECT RAISE(ABORT, 'Private database detail.');
            END;
            """);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        var removal = new RemoveFriendshipRequest
        {
            FriendUserId = 2
        };
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                removal,
                Options("host", CancellationToken.None)).ResponseAsync);
        observations["MatchesFailureStatusCode"] = (
            (object? )(StatusCode.Unavailable),
            (object? )(failure.StatusCode));
        observations["MatchesContextFriendshipsCountAsync"] = (
            (object? )(1),
            (object? )(await context.Friendships.CountAsync()));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER RejectFriendshipDeletion;");
        RemoveFriendshipResponse retried = await client.RemoveFriendshipAsync(
            removal,
            Options("host", CancellationToken.None));
        observations["MatchesRetriedStatus"] = (
            (object? )(RemoveFriendshipStatus.Removed),
            (object? )(retried.Status));
        _ = await context.Friendships.AnyAsync();
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("RejectsDetailContainsPrivateStringComparison")]
    [DataRow("RejectsContextFriendshipsAnyAsync")]
    public async Task RemoveFriendship_DeleteFails_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            INSERT INTO Friendships VALUES (1, 2, '2026-01-01');
            CREATE TRIGGER RejectFriendshipDeletion BEFORE DELETE ON Friendships
            BEGIN
                SELECT RAISE(ABORT, 'Private database detail.');
            END;
            """);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        var removal = new RemoveFriendshipRequest
        {
            FriendUserId = 2
        };
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                removal,
                Options("host", CancellationToken.None)).ResponseAsync);
        observations["RejectsDetailContainsPrivateStringComparison"] = failure.Status.Detail.Contains(
            "Private",
            StringComparison.Ordinal);
        _ = await context.Friendships.CountAsync();
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER RejectFriendshipDeletion;");
        RemoveFriendshipResponse retried = await client.RemoveFriendshipAsync(
            removal,
            Options("host", CancellationToken.None));
        observations["RejectsContextFriendshipsAnyAsync"] = await context.Friendships.AnyAsync();
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    private static Task<RemoveFriendshipResult?> FailRemovalAsync(string failureKind)
    {
        switch (failureKind)
        {
            case "read":
                throw new FriendTestDatabaseException(false);
            case "transientRead":
                throw new FriendTestDatabaseException(true);
            case "save":
                throw new DbUpdateException("Private persistence detail.");
            case "transientSave":
                throw new DbUpdateException(
                    "Private persistence detail.",
                    new FriendTestDatabaseException(true));
            case "conflict":
                throw new DbUpdateConcurrencyException("Private concurrency detail.");
            case "argument":
                throw new ArgumentException("Private dependency detail.", "configuration");
            case "range":
                throw new ArgumentOutOfRangeException(
                    "configuration",
                    "Private dependency detail.");
            case "targetArgument":
                throw new ArgumentException("Private argument detail.", "friendUserId");
            case "targetRange":
                throw new ArgumentOutOfRangeException("friendUserId", "Private argument detail.");
            default:
                throw new ArgumentOutOfRangeException(nameof(failureKind));
        }
    }


    private static SessionClientEvent Connected()
    {
        return new SessionClientEvent
        {
            ClientConnected = new ClientConnected()
        };
    }


    private static CallOptions Options(string token, CancellationToken cancellationToken)
    {
        return new CallOptions(
            new Metadata { { "authorization", $"Bearer {token}" } },
            DateTime.UtcNow.AddSeconds(TestTimeoutSeconds),
            cancellationToken);
    }
}