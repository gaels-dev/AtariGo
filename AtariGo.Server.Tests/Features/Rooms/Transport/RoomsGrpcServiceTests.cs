using System.Net;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;

using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Server.Tests.Features.Rooms.Support;
using AtariGo.Server.Tests.Support;
using AtariGo.Server.Tests.Features.Moderation.Support;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Contracts;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Application.Invitations;
using AtariGo.Server.Features.Rooms.Transport;
using AtariGo.Server.Features.Games.Transport;

namespace AtariGo.Server.Tests.Features.Rooms.Transport;

[TestClass]
[TestCategory("Integration")]
public sealed class RoomsGrpcServiceTests
{
    private const int DefaultCaptureGoal = 1;
    private const int GameTimeSeconds = 600;
    private const int TurnTimeSeconds = 30;
    private const int DynamicPort = 0;
    private const int TestTimeoutSeconds = 10;
    private static readonly TimeSpan roomLifetime = TimeSpan.FromHours(1);

    [TestMethod]
    public async Task WatchRoom_OpponentJoins_PreservesExpectedHostSnapshotAsync()
    {
        await using WebApplication app = await StartServerAsync();
        string address = app.Urls.Single();
        using GrpcChannel hostChannel = GrpcChannel.ForAddress(address);
        using GrpcChannel guestChannel = GrpcChannel.ForAddress(address);
        var host = new Contracts.Rooms.RoomsClient(hostChannel);
        var guest = new Contracts.Rooms.RoomsClient(guestChannel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions hostOptions = CreateOptions("host", timeout.Token);
        CallOptions guestOptions = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(), hostOptions);
        var watchRequest = new WatchRoomRequest
        {
            RoomId = created.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = host.WatchRoom(
            watchRequest, hostOptions);
        await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        JoinRoomResponse joined = await guest.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode }, guestOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = guest.WatchRoom(
            watchRequest, guestOptions);
        RoomSnapshot hostSnapshot = await ReadSnapshotAsync(hostWatch.ResponseStream,
            timeout.Token);
        RoomSnapshot guestSnapshot = await ReadSnapshotAsync(guestWatch.ResponseStream,
            timeout.Token);

        Assert.AreEqual(joined.Room, hostSnapshot);
    }

    [TestMethod]
    public async Task WatchRoom_OpponentJoins_PreservesExpectedGuestSnapshotAsync()
    {
        await using WebApplication app = await StartServerAsync();
        string address = app.Urls.Single();
        using GrpcChannel hostChannel = GrpcChannel.ForAddress(address);
        using GrpcChannel guestChannel = GrpcChannel.ForAddress(address);
        var host = new Contracts.Rooms.RoomsClient(hostChannel);
        var guest = new Contracts.Rooms.RoomsClient(guestChannel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions hostOptions = CreateOptions("host", timeout.Token);
        CallOptions guestOptions = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(), hostOptions);
        var watchRequest = new WatchRoomRequest
        {
            RoomId = created.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = host.WatchRoom(
            watchRequest, hostOptions);
        await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        JoinRoomResponse joined = await guest.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode }, guestOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = guest.WatchRoom(
            watchRequest, guestOptions);
        RoomSnapshot hostSnapshot = await ReadSnapshotAsync(hostWatch.ResponseStream,
            timeout.Token);
        RoomSnapshot guestSnapshot = await ReadSnapshotAsync(guestWatch.ResponseStream,
            timeout.Token);

        Assert.AreEqual(hostSnapshot, guestSnapshot);
    }

    [TestMethod]
    public async Task WatchRoom_OneHourElapsed_ReturnsRoomExpiredHostRoomNoticeAsync()
    {
        var clock = new ManualTimeProvider();
        await using WebApplication app = await StartServerAsync(timeProvider: clock);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);
        JoinRoomResponse joined = await client.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode }, guest);
        var request = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using var hostWatch = client.WatchRoom(request, host);
        using var guestWatch = client.WatchRoom(request, guest);
        await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        await ReadSnapshotAsync(guestWatch.ResponseStream, timeout.Token);
        IRoomsService rooms = app.Services.GetRequiredService<IRoomsService>();
        clock.Advance(roomLifetime);
        rooms.RemoveExpiredRoomsAndInvitations();
        RoomSnapshot hostRoom = await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        RoomSnapshot guestRoom = await ReadSnapshotAsync(guestWatch.ResponseStream, timeout.Token);

        Assert.AreEqual(RoomNotice.RoomExpired, hostRoom.Notice);
    }

    [TestMethod]
    public async Task WatchRoom_OneHourElapsed_PreservesExpectedGuestRoomAsync()
    {
        var clock = new ManualTimeProvider();
        await using WebApplication app = await StartServerAsync(timeProvider: clock);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);
        JoinRoomResponse joined = await client.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode }, guest);
        var request = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using var hostWatch = client.WatchRoom(request, host);
        using var guestWatch = client.WatchRoom(request, guest);
        await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        await ReadSnapshotAsync(guestWatch.ResponseStream, timeout.Token);
        IRoomsService rooms = app.Services.GetRequiredService<IRoomsService>();
        clock.Advance(roomLifetime);
        rooms.RemoveExpiredRoomsAndInvitations();
        RoomSnapshot hostRoom = await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        RoomSnapshot guestRoom = await ReadSnapshotAsync(guestWatch.ResponseStream, timeout.Token);

        Assert.AreEqual(hostRoom, guestRoom);
    }

    [TestMethod]
    public async Task WatchRoom_OneHourElapsed_RejectsMoveNextAsync()
    {
        var clock = new ManualTimeProvider();
        await using WebApplication app = await StartServerAsync(timeProvider: clock);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);
        JoinRoomResponse joined = await client.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode }, guest);
        var request = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using var hostWatch = client.WatchRoom(request, host);
        using var guestWatch = client.WatchRoom(request, guest);
        await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        await ReadSnapshotAsync(guestWatch.ResponseStream, timeout.Token);
        IRoomsService rooms = app.Services.GetRequiredService<IRoomsService>();
        clock.Advance(roomLifetime);
        rooms.RemoveExpiredRoomsAndInvitations();
        RoomSnapshot hostRoom = await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        RoomSnapshot guestRoom = await ReadSnapshotAsync(guestWatch.ResponseStream, timeout.Token);

        Assert.IsFalse(await hostWatch.ResponseStream.MoveNext(timeout.Token));
        await guestWatch.ResponseStream.MoveNext(timeout.Token);
    }

    [TestMethod]
    public async Task WatchRoom_OneHourElapsed_RejectsMoveNextAfterRetryAsync()
    {
        var clock = new ManualTimeProvider();
        await using WebApplication app = await StartServerAsync(timeProvider: clock);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);
        JoinRoomResponse joined = await client.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode }, guest);
        var request = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using var hostWatch = client.WatchRoom(request, host);
        using var guestWatch = client.WatchRoom(request, guest);
        await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        await ReadSnapshotAsync(guestWatch.ResponseStream, timeout.Token);
        IRoomsService rooms = app.Services.GetRequiredService<IRoomsService>();
        clock.Advance(roomLifetime);
        rooms.RemoveExpiredRoomsAndInvitations();
        RoomSnapshot hostRoom = await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        RoomSnapshot guestRoom = await ReadSnapshotAsync(guestWatch.ResponseStream, timeout.Token);
        await hostWatch.ResponseStream.MoveNext(timeout.Token);

        Assert.IsFalse(await guestWatch.ResponseStream.MoveNext(timeout.Token));
    }

    [TestMethod]
    public async Task WatchRoom_HostLeaves_PreservesExpectedClosedAsync()
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);
        JoinRoomResponse joined = await client.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode }, guest);
        using AsyncServerStreamingCall<RoomSnapshot> watch = client.WatchRoom(
            new WatchRoomRequest { RoomId = joined.Room.RoomId }, guest);
        await ReadSnapshotAsync(watch.ResponseStream, timeout.Token);
        RoomSnapshot expected = joined.Room.Clone();
        expected.State = RoomState.Closed;
        expected.Notice = RoomNotice.HostClosedRoom;
        expected.Version++;
        await client.LeaveRoomAsync(new LeaveRoomRequest { RoomId = joined.Room.RoomId }, host);
        RoomSnapshot closed = await ReadSnapshotAsync(watch.ResponseStream, timeout.Token);
        bool continues = await watch.ResponseStream.MoveNext(timeout.Token);

        Assert.AreEqual(expected, closed);
    }

    [TestMethod]
    public async Task WatchRoom_HostLeaves_RejectsContinuesAsync()
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);
        JoinRoomResponse joined = await client.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode }, guest);
        using AsyncServerStreamingCall<RoomSnapshot> watch = client.WatchRoom(
            new WatchRoomRequest { RoomId = joined.Room.RoomId }, guest);
        await ReadSnapshotAsync(watch.ResponseStream, timeout.Token);
        RoomSnapshot expected = joined.Room.Clone();
        expected.State = RoomState.Closed;
        expected.Notice = RoomNotice.HostClosedRoom;
        expected.Version++;
        await client.LeaveRoomAsync(new LeaveRoomRequest { RoomId = joined.Room.RoomId }, host);
        RoomSnapshot closed = await ReadSnapshotAsync(watch.ResponseStream, timeout.Token);
        bool continues = await watch.ResponseStream.MoveNext(timeout.Token);

        Assert.IsFalse(continues);
    }

    [TestMethod]
    public async Task JoinRoom_ConcurrentRequests_AssignsExactlyOneOpponentAsync()
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), CreateOptions("host", timeout.Token));
        var request = new JoinRoomRequest
        {
            InvitationCode = created.Room.InvitationCode
        };
        Task<StatusCode> guest = JoinAndGetStatusAsync(client, request, CreateOptions(
            "guest", timeout.Token));
        Task<StatusCode> other = JoinAndGetStatusAsync(client, request, CreateOptions(
            "other", timeout.Token));
        StatusCode[] results = await Task.WhenAll(guest, other);

        Assert.AreSequenceEqual(new[] { StatusCode.OK, StatusCode.ResourceExhausted },
            results, Microsoft.VisualStudio.TestTools.UnitTesting.SequenceOrder.InAnyOrder);
    }

    [TestMethod]
    public async Task StartGame_TwoClients_PreservesExpectedHostSnapshotGameIdAsync()
    {
        await using WebApplication app = await StartServerAsync();
        string address = app.Urls.Single();
        using GrpcChannel hostChannel = GrpcChannel.ForAddress(address);
        using GrpcChannel guestChannel = GrpcChannel.ForAddress(address);
        var host = new Contracts.Rooms.RoomsClient(hostChannel);
        var guest = new Contracts.Rooms.RoomsClient(guestChannel);
        var lifecycle = new GameLifecycle.GameLifecycleClient(hostChannel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions hostOptions = CreateOptions("host", timeout.Token);
        CallOptions guestOptions = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(), hostOptions);
        JoinRoomResponse joined = await guest.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode }, guestOptions);
        var watchRequest = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = host.WatchRoom(
            watchRequest, hostOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = guest.WatchRoom(
            watchRequest, guestOptions);
        await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        await ReadSnapshotAsync(guestWatch.ResponseStream, timeout.Token);
        var request = new StartGameRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedRoomVersion = joined.Room.Version
        };
        using AsyncUnaryCall<StartGameResponse> start = lifecycle.StartGameAsync(request,
            hostOptions);
        await Task.WhenAll(ConfirmObservedStartAsync(hostWatch.ResponseStream, host,
            hostOptions), ConfirmObservedStartAsync(guestWatch.ResponseStream, guest,
                guestOptions));
        StartGameResponse started = await start;
        RoomSnapshot hostSnapshot = await ReadSnapshotAsync(hostWatch.ResponseStream,
            timeout.Token);
        RoomSnapshot guestSnapshot = await ReadSnapshotAsync(guestWatch.ResponseStream,
            timeout.Token);

        Assert.AreEqual(started.GameId, hostSnapshot.GameId);
    }

    [TestMethod]
    public async Task StartGame_TwoClients_PreservesExpectedGuestSnapshotAsync()
    {
        await using WebApplication app = await StartServerAsync();
        string address = app.Urls.Single();
        using GrpcChannel hostChannel = GrpcChannel.ForAddress(address);
        using GrpcChannel guestChannel = GrpcChannel.ForAddress(address);
        var host = new Contracts.Rooms.RoomsClient(hostChannel);
        var guest = new Contracts.Rooms.RoomsClient(guestChannel);
        var lifecycle = new GameLifecycle.GameLifecycleClient(hostChannel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions hostOptions = CreateOptions("host", timeout.Token);
        CallOptions guestOptions = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await host.CreatePrivateRoomAsync(
            CreateRoomRequest(), hostOptions);
        JoinRoomResponse joined = await guest.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode }, guestOptions);
        var watchRequest = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = host.WatchRoom(
            watchRequest, hostOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = guest.WatchRoom(
            watchRequest, guestOptions);
        await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        await ReadSnapshotAsync(guestWatch.ResponseStream, timeout.Token);
        var request = new StartGameRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedRoomVersion = joined.Room.Version
        };
        using AsyncUnaryCall<StartGameResponse> start = lifecycle.StartGameAsync(request,
            hostOptions);
        await Task.WhenAll(ConfirmObservedStartAsync(hostWatch.ResponseStream, host,
            hostOptions), ConfirmObservedStartAsync(guestWatch.ResponseStream, guest,
                guestOptions));
        StartGameResponse started = await start;
        RoomSnapshot hostSnapshot = await ReadSnapshotAsync(hostWatch.ResponseStream,
            timeout.Token);
        RoomSnapshot guestSnapshot = await ReadSnapshotAsync(guestWatch.ResponseStream,
            timeout.Token);

        RoomSnapshot expected = hostSnapshot.Clone();
        expected.GameId = TestGameLifecycleService.SavedGameId;
        expected.State = RoomState.Started;

        Assert.AreEqual(expected, guestSnapshot);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_TwoClients_PreservesExpectedObservedByHostAsync()
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);
        JoinRoomResponse joined = await client.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode }, guest);
        var watch = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = client.WatchRoom(watch, host);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = client.WatchRoom(watch, guest);
        await hostWatch.ResponseStream.MoveNext(timeout.Token);
        await guestWatch.ResponseStream.MoveNext(timeout.Token);
        var update = new UpdateRoomConfigurationRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedVersion = joined.Room.Version,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3,
                GameTimeSeconds = GameTimeSeconds,
                TurnTimeSeconds = TurnTimeSeconds
            }
        };
        UpdateRoomConfigurationResponse confirmed =
            await client.UpdateRoomConfigurationAsync(update, host);
        RoomSnapshot observedByHost = await ReadSnapshotAsync(hostWatch.ResponseStream,
            timeout.Token);
        RoomSnapshot observedByGuest = await ReadSnapshotAsync(guestWatch.ResponseStream,
            timeout.Token);

        Assert.AreEqual(confirmed.Room, observedByHost);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_TwoClients_PreservesExpectedObservedByGuestAsync()
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);
        JoinRoomResponse joined = await client.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode }, guest);
        var watch = new WatchRoomRequest
        {
            RoomId = joined.Room.RoomId
        };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch = client.WatchRoom(watch, host);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch = client.WatchRoom(watch, guest);
        await hostWatch.ResponseStream.MoveNext(timeout.Token);
        await guestWatch.ResponseStream.MoveNext(timeout.Token);
        var update = new UpdateRoomConfigurationRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedVersion = joined.Room.Version,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3,
                GameTimeSeconds = GameTimeSeconds,
                TurnTimeSeconds = TurnTimeSeconds
            }
        };
        UpdateRoomConfigurationResponse confirmed =
            await client.UpdateRoomConfigurationAsync(update, host);
        RoomSnapshot observedByHost = await ReadSnapshotAsync(hostWatch.ResponseStream,
            timeout.Token);
        RoomSnapshot observedByGuest = await ReadSnapshotAsync(guestWatch.ResponseStream,
            timeout.Token);

        Assert.AreEqual(confirmed.Room, observedByGuest);
    }

    private static async Task ConfirmObservedStartAsync(IAsyncStreamReader<RoomSnapshot> stream,
        Contracts.Rooms.RoomsClient client, CallOptions options)
    {
        RoomSnapshot room = await ReadSnapshotAsync(stream, options.CancellationToken);
        await client.ConfirmRoomStartAsync(new ConfirmRoomStartRequest
        {
            RoomId = room.RoomId,
            AttemptId = room.StartAttemptId
        }, options);
    }

    private static async Task<RoomSnapshot> ReadSnapshotAsync(
        IAsyncStreamReader<RoomSnapshot> stream, CancellationToken cancellationToken)
    {
        if (!await stream.MoveNext(cancellationToken))
        {
            throw new InvalidOperationException("The room stream ended before its next snapshot.");
        }
        return stream.Current;
    }

    private static async Task<WebApplication> StartServerAsync(
        IAccountSanctionService? sanctions = null, TimeProvider? timeProvider = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();
        builder.WebHost.ConfigureKestrel(ConfigureListener);
        builder.Services.AddGrpc();
        builder.Services.AddSingleton(timeProvider ?? TimeProvider.System);
        builder.Services.AddSingleton<IRoomInvitationNotifier, SessionConnectionRegistry>();
        builder.Services.AddSingleton<IRoomsService, RoomsService>();
        builder.Services.AddSingleton<ISessionService, TestRoomSessionService>();
        builder.Services.AddSingleton<IGameLifecycleService, TestGameLifecycleService>();
        builder.Services.AddSingleton<IAccountSanctionService>(
            sanctions ?? new AllowAllAccountSanctionService());

        WebApplication app = builder.Build();
        app.MapGrpcService<RoomsGrpcService>();
        app.MapGrpcService<GameLifecycleGrpcService>();
        await app.StartAsync();
        return app;
    }

    private static void ConfigureListener(KestrelServerOptions options)
    {
        options.Listen(IPAddress.Loopback, DynamicPort, listener =>
            listener.Protocols = HttpProtocols.Http2);
    }

    private static CreatePrivateRoomRequest CreateRoomRequest()
    {
        return new CreatePrivateRoomRequest
        {
            Configuration = new RoomConfiguration
            {
                CaptureGoal = DefaultCaptureGoal,
                GameTimeSeconds = GameTimeSeconds,
                TurnTimeSeconds = TurnTimeSeconds
            }
        };
    }

    private static CallOptions CreateOptions(string token, CancellationToken cancellationToken)
    {
        return new CallOptions(
            headers: new Metadata { { "authorization", $"Bearer {token}" } },
            cancellationToken: cancellationToken);
    }

    private static async Task<StatusCode> JoinAndGetStatusAsync(
        Contracts.Rooms.RoomsClient client,
        JoinRoomRequest request,
        CallOptions options)
    {
        StatusCode status = StatusCode.OK;
        try
        {
            await client.JoinRoomAsync(request, options);
        }
        catch (RpcException exception)
        {
            status = exception.StatusCode;
        }

        return status;
    }
}
