using Microsoft.EntityFrameworkCore;

using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Server.Tests.Features.Social.Support;
using AtariGo.Contracts;
using AtariGo.Server.Features.Social.Application.Friendships;
using AtariGo.Server.Data;

using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Social.Transport;

[TestClass]
[TestCategory("Integration")]
public sealed class FriendshipsGrpcServiceTests
{
    private const int TestTimeoutSeconds = 10;

    [TestMethod]
    public async Task RemoveFriendship_TwoConnectedClients_IdentifiesRemovedFriendForHostAsync()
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
            sessions.Connect(Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest =
            sessions.Connect(Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        await guest.ResponseStream.MoveNext(timeout.Token);
        await host.ResponseStream.MoveNext(timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 }, Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected =
            sessions.Connect(Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);
        Assert.AreEqual(2, host.ResponseStream.Current.FriendshipRemoved.FriendUserId);
    }

    [TestMethod]
    public async Task RemoveFriendship_TwoConnectedClients_IdentifiesRemovedFriendForGuestAsync()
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
            sessions.Connect(Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest =
            sessions.Connect(Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        await guest.ResponseStream.MoveNext(timeout.Token);
        await host.ResponseStream.MoveNext(timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 }, Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected =
            sessions.Connect(Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);
        Assert.AreEqual(1, guest.ResponseStream.Current.FriendshipRemoved.FriendUserId);
    }

    [TestMethod]
    public async Task RemoveFriendship_TwoConnectedClients_ReconnectsWithoutRemovedFriendAsync()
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
            sessions.Connect(Options("host", timeout.Token));
        await host.RequestStream.WriteAsync(Connected());
        await host.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> guest =
            sessions.Connect(Options("guest", timeout.Token));
        await guest.RequestStream.WriteAsync(Connected());
        await guest.ResponseStream.MoveNext(timeout.Token);
        await host.ResponseStream.MoveNext(timeout.Token);
        RemoveFriendshipResponse removed = await friendships.RemoveFriendshipAsync(
            new RemoveFriendshipRequest { FriendUserId = 2 }, Options("host", timeout.Token));
        bool hostReceived = await host.ResponseStream.MoveNext(timeout.Token);
        bool guestReceived = await guest.ResponseStream.MoveNext(timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnected =
            sessions.Connect(Options("host", timeout.Token));
        await reconnected.RequestStream.WriteAsync(Connected());
        bool receivedSnapshot = await reconnected.ResponseStream.MoveNext(timeout.Token);
        Assert.IsEmpty(reconnected.ResponseStream.Current.FriendPresenceSnapshot.Friends);
    }

    [TestMethod]
    [DataRow("argument", StatusCode.Unknown)]
    [DataRow("range", StatusCode.Unknown)]
    public async Task RemoveFriendship_Failure_PreservesExpectedStatusCodeAsync(
        string failureKind, StatusCode expectedStatus)
    {
        var service = new FailingFriendshipsService(() => FailRemovalAsync(failureKind));
        await using SocialTransportTestHost server = await SocialTransportTestHost.StartAsync(
            friendshipsService: service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 }, Options("host",
                    CancellationToken.None)).ResponseAsync);

        Assert.AreEqual(expectedStatus, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow("argument", StatusCode.Unknown)]
    [DataRow("range", StatusCode.Unknown)]
    public async Task RemoveFriendship_Failure_RejectsDetailContainingPrivateAsync(
        string failureKind, StatusCode expectedStatus)
    {
        var service = new FailingFriendshipsService(() => FailRemovalAsync(failureKind));
        await using SocialTransportTestHost server = await SocialTransportTestHost.StartAsync(
            friendshipsService: service);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var client = new Friendships.FriendshipsClient(channel);
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.RemoveFriendshipAsync(
                new RemoveFriendshipRequest { FriendUserId = 2 }, Options("host",
                    CancellationToken.None)).ResponseAsync);

        Assert.IsFalse(failure?.Status.Detail.Contains("Private", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task RemoveFriendship_DeleteFails_ReturnsUnavailableStatusCodeAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.RemoveFriendshipAsync(removal, Options("host",
                CancellationToken.None)).ResponseAsync);

        Assert.AreEqual(StatusCode.Unavailable, failure?.StatusCode);
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER RejectFriendshipDeletion;");
        RemoveFriendshipResponse retried = await client.RemoveFriendshipAsync(removal,
            Options("host", CancellationToken.None));
    }

    [TestMethod]
    public async Task RemoveFriendship_DeleteFails_HasOneFriendshipsCountAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.RemoveFriendshipAsync(removal, Options("host",
                CancellationToken.None)).ResponseAsync);

        Assert.AreEqual(1, await context.Friendships.CountAsync());
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER RejectFriendshipDeletion;");
        RemoveFriendshipResponse retried = await client.RemoveFriendshipAsync(removal,
            Options("host", CancellationToken.None));
    }

    [TestMethod]
    public async Task RemoveFriendship_DeleteFails_RejectsFriendshipsCountAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.RemoveFriendshipAsync(removal, Options("host",
                CancellationToken.None)).ResponseAsync);
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER RejectFriendshipDeletion;");
        RemoveFriendshipResponse retried = await client.RemoveFriendshipAsync(removal,
            Options("host", CancellationToken.None));

        Assert.IsFalse(await context.Friendships.AnyAsync());
    }

    private static Task<RemoveFriendshipResult?> FailRemovalAsync(string failureKind)
    {
        return Task.FromException<RemoveFriendshipResult?>(SocialTestFailures.Create(failureKind));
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
