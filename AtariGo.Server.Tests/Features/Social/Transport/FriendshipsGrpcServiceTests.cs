using Microsoft.EntityFrameworkCore;

using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Server.Tests.Features.Social.Support;
using AtariGo.Contracts;
using AtariGo.Server.Features.Social.Application.Friendships;
using AtariGo.Server.Data;

namespace AtariGo.Server.Tests.Features.Social.Transport;

[TestClass]
[TestCategory("Integration")]
public sealed class FriendshipsGrpcServiceTests
{
    private const int TestTimeoutSeconds = 10;

    [TestMethod]
    public async Task
    RemoveFriendship_TwoConnectedClients_ConfirmsHostResponseStreamMoveNextTimeoutTokenAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var sessions = new Session.SessionClient(channel);
        var friendships = new Friendships.FriendshipsClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host =
            sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());

        Assert.IsTrue(await host.ResponseStream.MoveNext(timeout.Token));
    }

    [TestMethod]
    public async Task
    RemoveFriendship_TwoConnectedClients_NotifiesFriendAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var sessions = new Session.SessionClient(channel);
        var friendships = new Friendships.FriendshipsClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host =
            sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest =
            sessions.Connect(
            Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());

        Assert.IsTrue(await guest.ResponseStream.MoveNext(timeout.Token));
    }

    [TestMethod]
    public async Task
    RemoveFriendship_TwoConnectedClients_NotifiesHostAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var sessions = new Session.SessionClient(channel);
        var friendships = new Friendships.FriendshipsClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host =
            sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest =
            sessions.Connect(
            Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        await guest.ResponseStream.MoveNext(timeout.Token);

        Assert.IsTrue(await host.ResponseStream.MoveNext(timeout.Token));
    }

    [TestMethod]
    public async Task RemoveFriendship_TwoConnectedClients_ReturnsRemovedRemovedStatusAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var sessions = new Session.SessionClient(channel);
        var friendships = new Friendships.FriendshipsClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host =
            sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest =
            sessions.Connect(
            Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        await guest.ResponseStream.MoveNext(timeout.Token);
        await host.ResponseStream.MoveNext(timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 },
            Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected =
            sessions.Connect(
            Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);

        Assert.AreEqual(RemoveFriendshipStatus.Removed, removed.Status);
    }

    [TestMethod]
    public async Task RemoveFriendship_TwoConnectedClients_ConfirmsHostReceivedAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var sessions = new Session.SessionClient(channel);
        var friendships = new Friendships.FriendshipsClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host =
            sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest =
            sessions.Connect(
            Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        await guest.ResponseStream.MoveNext(timeout.Token);
        await host.ResponseStream.MoveNext(timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 },
            Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected =
            sessions.Connect(
            Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);

        Assert.IsTrue(hostReceived);
    }

    [TestMethod]
    public async Task RemoveFriendship_TwoConnectedClients_ConfirmsGuestReceivedAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var sessions = new Session.SessionClient(channel);
        var friendships = new Friendships.FriendshipsClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host =
            sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest =
            sessions.Connect(
            Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        await guest.ResponseStream.MoveNext(timeout.Token);
        await host.ResponseStream.MoveNext(timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 },
            Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected =
            sessions.Connect(
            Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);

        Assert.IsTrue(guestReceived);
    }

    [TestMethod]
    public async Task
    RemoveFriendship_TwoConnectedClients_IdentifiesRemovedFriendForHostAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var sessions = new Session.SessionClient(channel);
        var friendships = new Friendships.FriendshipsClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host =
            sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest =
            sessions.Connect(
            Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        await guest.ResponseStream.MoveNext(timeout.Token);
        await host.ResponseStream.MoveNext(timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 },
            Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected =
            sessions.Connect(
            Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);

        Assert.AreEqual(2, host.ResponseStream.Current.FriendshipRemoved.FriendUserId);
    }

    [TestMethod]
    public async Task
    RemoveFriendship_TwoConnectedClients_IdentifiesRemovedFriendForGuestAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var sessions = new Session.SessionClient(channel);
        var friendships = new Friendships.FriendshipsClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host =
            sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest =
            sessions.Connect(
            Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        await guest.ResponseStream.MoveNext(timeout.Token);
        await host.ResponseStream.MoveNext(timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 },
            Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected =
            sessions.Connect(
            Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);

        Assert.AreEqual(1, guest.ResponseStream.Current.FriendshipRemoved.FriendUserId);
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
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host =
            sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest =
            sessions.Connect(
            Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        await guest.ResponseStream.MoveNext(timeout.Token);
        await host.ResponseStream.MoveNext(timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 },
            Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected =
            sessions.Connect(
            Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);

        Assert.IsFalse(await context.Friendships.AnyAsync());
    }

    [TestMethod]
    public async Task RemoveFriendship_TwoConnectedClients_ConfirmsReceivedSnapshotAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var sessions = new Session.SessionClient(channel);
        var friendships = new Friendships.FriendshipsClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host =
            sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest =
            sessions.Connect(
            Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        await guest.ResponseStream.MoveNext(timeout.Token);
        await host.ResponseStream.MoveNext(timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 },
            Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected =
            sessions.Connect(
            Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);
        await context.Friendships.AnyAsync();

        Assert.IsTrue(receivedSnapshot);
    }

    [TestMethod]
    public async Task
    RemoveFriendship_TwoConnectedClients_ReconnectsWithoutRemovedFriendAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext context = server.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var sessions = new Session.SessionClient(channel);
        var friendships = new Friendships.FriendshipsClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> host =
            sessions.Connect(
            Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest =
            sessions.Connect(
            Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        await guest.ResponseStream.MoveNext(timeout.Token);
        await host.ResponseStream.MoveNext(timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 },
            Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected =
            sessions.Connect(
            Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);
        await context.Friendships.AnyAsync();

        Assert.IsEmpty(reconnected.ResponseStream.Current.FriendPresenceSnapshot.Friends);
    }

    [TestMethod]
    public async Task RemoveFriendship_InvalidSessionOrTarget_ReturnsControlledGrpcStatusAsync()
    {
        // Arrange
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);

        // Act
        RpcException missingToken = await Assert.ThrowsAsync<RpcException>(() =>
            client.RemoveFriendshipAsync(new RemoveFriendshipRequest { FriendUserId = 2 })
                .ResponseAsync);
        RpcException invalidSession = await Assert.ThrowsAsync<RpcException>(() =>
            client.RemoveFriendshipAsync(new RemoveFriendshipRequest { FriendUserId = 2 },
                Options("invalid", CancellationToken.None)).ResponseAsync);
        RpcException self = await Assert.ThrowsAsync<RpcException>(() =>
            client.RemoveFriendshipAsync(new RemoveFriendshipRequest { FriendUserId = 1 },
                Options("host", CancellationToken.None)).ResponseAsync);

        // Assert
        Assert.AreEqual(StatusCode.Unauthenticated, missingToken.StatusCode);
        Assert.AreEqual(StatusCode.Unauthenticated, invalidSession.StatusCode);
        Assert.AreEqual(StatusCode.InvalidArgument, self.StatusCode);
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
    public async Task RemoveFriendship_Failure_ReturnsSafeStatusWithoutRepeatingAsync(
        string failureKind, StatusCode expectedStatus)
    {
        // Arrange
        var service = new FailingFriendshipsService(() => FailRemovalAsync(failureKind));
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            friendshipsService: service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);

        // Act
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(() =>
            client.RemoveFriendshipAsync(new RemoveFriendshipRequest { FriendUserId = 2 },
                Options("host", CancellationToken.None)).ResponseAsync);

        // Assert
        Assert.AreEqual(expectedStatus, failure.StatusCode);
        Assert.IsFalse(failure.Status.Detail.Contains("Private", StringComparison.Ordinal));
        Assert.AreEqual(1, service.InvocationCount);
    }

    [TestMethod]
    [DataRow(StatusCode.Cancelled)]
    [DataRow(StatusCode.PermissionDenied)]
    public async Task RemoveFriendship_GrpcFailure_PreservesOriginalStatusAsync(StatusCode status)
    {
        // Arrange
        var service = new FailingFriendshipsService(() =>
            throw new RpcException(new Status(status, "Controlled failure.")));
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            friendshipsService: service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);

        // Act
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(() =>
            client.RemoveFriendshipAsync(new RemoveFriendshipRequest { FriendUserId = 2 },
                Options("host", CancellationToken.None)).ResponseAsync);

        // Assert
        Assert.AreEqual(status, failure.StatusCode);
        Assert.AreEqual("Controlled failure.", failure.Status.Detail);
        Assert.AreEqual(1, service.InvocationCount);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public async Task RemoveFriendship_NonpositiveIdentifier_ReturnsInvalidArgumentAsync(
        int friendUserId)
    {
        // Arrange
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        var removal = new RemoveFriendshipRequest { FriendUserId = friendUserId };

        // Act
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(() =>
            client.RemoveFriendshipAsync(removal,
                Options("host", CancellationToken.None)).ResponseAsync);

        // Assert
        Assert.AreEqual(StatusCode.InvalidArgument, failure.StatusCode);
    }

    [TestMethod]
    public async Task RemoveFriendship_DeleteFails_PreservesPairAndReleasesCoordinatorAsync()
    {
        // Arrange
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
        var removal = new RemoveFriendshipRequest { FriendUserId = 2 };

        // Act
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(() =>
            client.RemoveFriendshipAsync(removal, Options("host", CancellationToken.None))
                .ResponseAsync);

        // Assert
        Assert.AreEqual(StatusCode.Unavailable, failure.StatusCode);
        Assert.IsFalse(failure.Status.Detail.Contains("Private", StringComparison.Ordinal));
        Assert.AreEqual(1, await context.Friendships.CountAsync());
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER RejectFriendshipDeletion;");
        RemoveFriendshipResponse retried = await client.RemoveFriendshipAsync(
            removal, Options("host", CancellationToken.None));
        Assert.AreEqual(RemoveFriendshipStatus.Removed, retried.Status);
        Assert.IsFalse(await context.Friendships.AnyAsync());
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
                throw new DbUpdateException("Private persistence detail.",
                    new FriendTestDatabaseException(true));
            case "conflict":
                throw new DbUpdateConcurrencyException("Private concurrency detail.");
            case "argument":
                throw new ArgumentException("Private dependency detail.", "configuration");
            case "range":
                throw new ArgumentOutOfRangeException(
                    "configuration", "Private dependency detail.");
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
        return new SessionClientEvent { ClientConnected = new ClientConnected() };
    }

    private static CallOptions Options(string token, CancellationToken cancellationToken)
    {
        return new CallOptions(new Metadata { { "authorization", $"Bearer {token}" } },
            DateTime.UtcNow.AddSeconds(TestTimeoutSeconds), cancellationToken);
    }
}
