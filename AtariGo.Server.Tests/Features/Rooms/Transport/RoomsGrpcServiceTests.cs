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
    private const int DynamicPort = 0;
    private const int TestTimeoutSeconds = 10;

    [TestMethod]
    public async Task WatchRoom_OpponentJoins_PublishesSameSnapshotToBothClientsAsync()
    {
        // Arrange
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
        var watchRequest = new WatchRoomRequest { RoomId = created.Room.RoomId };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch =
            host.WatchRoom(watchRequest, hostOptions);
        await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);

        // Act
        JoinRoomResponse joined = await guest.JoinRoomAsync(new JoinRoomRequest
        {
            InvitationCode = created.Room.InvitationCode
        }, guestOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch =
            guest.WatchRoom(watchRequest, guestOptions);
        RoomSnapshot hostSnapshot = await ReadSnapshotAsync(
            hostWatch.ResponseStream, timeout.Token);
        RoomSnapshot guestSnapshot = await ReadSnapshotAsync(
            guestWatch.ResponseStream, timeout.Token);

        // Assert
        Assert.AreEqual(joined.Room, hostSnapshot);
        Assert.AreEqual(hostSnapshot, guestSnapshot);
    }

    [TestMethod]
    public async Task WatchRoom_OneHourElapsed_NotifiesBothPlayersOfExpirationAsync()
    {
        // Arrange
        var clock = new ManualTimeProvider();
        await using WebApplication app = await StartServerAsync(timeProvider: clock);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);
        JoinRoomResponse joined = await client.JoinRoomAsync(new JoinRoomRequest
        {
            InvitationCode = created.Room.InvitationCode
        }, guest);
        var request = new WatchRoomRequest { RoomId = joined.Room.RoomId };
        using var hostWatch = client.WatchRoom(request, host);
        using var guestWatch = client.WatchRoom(request, guest);
        await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        await ReadSnapshotAsync(guestWatch.ResponseStream, timeout.Token);
        IRoomsService rooms = app.Services.GetRequiredService<IRoomsService>();

        // Act
        clock.Advance(TimeSpan.FromHours(1));
        rooms.RemoveExpiredRoomsAndInvitations();
        RoomSnapshot hostRoom = await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        RoomSnapshot guestRoom = await ReadSnapshotAsync(guestWatch.ResponseStream, timeout.Token);

        // Assert
        Assert.AreEqual(RoomState.Closed, hostRoom.State);
        Assert.AreEqual(RoomNotice.RoomExpired, hostRoom.Notice);
        Assert.AreEqual(hostRoom, guestRoom);
        Assert.IsFalse(await hostWatch.ResponseStream.MoveNext(timeout.Token));
        Assert.IsFalse(await guestWatch.ResponseStream.MoveNext(timeout.Token));
    }

    [TestMethod]
    public async Task WatchRoom_HostLeaves_PublishesClosureAndEndsStreamAsync()
    {
        // Arrange
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CallOptions guest = CreateOptions("guest", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);
        JoinRoomResponse joined = await client.JoinRoomAsync(new JoinRoomRequest
        {
            InvitationCode = created.Room.InvitationCode
        }, guest);
        using AsyncServerStreamingCall<RoomSnapshot> watch = client.WatchRoom(
            new WatchRoomRequest { RoomId = joined.Room.RoomId }, guest);
        await ReadSnapshotAsync(watch.ResponseStream, timeout.Token);
        RoomSnapshot expected = joined.Room.Clone();
        expected.State = RoomState.Closed;
        expected.Notice = RoomNotice.HostClosedRoom;
        expected.Version++;

        // Act
        await client.LeaveRoomAsync(new LeaveRoomRequest { RoomId = joined.Room.RoomId }, host);
        RoomSnapshot closed = await ReadSnapshotAsync(watch.ResponseStream, timeout.Token);
        bool continues = await watch.ResponseStream.MoveNext(timeout.Token);

        // Assert
        Assert.AreEqual(expected, closed);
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
            CreateRoomRequest(),
            CreateOptions("host", timeout.Token));
        var request = new JoinRoomRequest
        {
            InvitationCode = created.Room.InvitationCode
        };
        Task<StatusCode> guest = JoinAndGetStatusAsync(
            client,
            request,
            CreateOptions("guest", timeout.Token));
        Task<StatusCode> other = JoinAndGetStatusAsync(
            client,
            request,
            CreateOptions("other", timeout.Token));
        StatusCode[] results = await Task.WhenAll(guest, other);

        Assert.AreSequenceEqual(
            new[] { StatusCode.OK, StatusCode.ResourceExhausted },
            results,
            Microsoft.VisualStudio.TestTools.UnitTesting.SequenceOrder.InAnyOrder);
    }

    [TestMethod]
    public async Task JoinRoom_UnknownCode_ReturnsNotFoundAsync()
    {
        // Arrange
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));

        // Act
        StatusCode status = await JoinAndGetStatusAsync(client,
            new JoinRoomRequest { InvitationCode = "invalid" },
            CreateOptions("guest", timeout.Token));

        // Assert
        Assert.AreEqual(StatusCode.NotFound, status);
    }

    [TestMethod]
    public async Task JoinRoom_GuessedRoomId_ReturnsPermissionDeniedAsync()
    {
        // Arrange
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), CreateOptions("host", timeout.Token));

        // Act
        StatusCode status = await JoinAndGetStatusAsync(client,
            new JoinRoomRequest { RoomId = created.Room.RoomId },
            CreateOptions("guest", timeout.Token));

        // Assert
        Assert.AreEqual(StatusCode.PermissionDenied, status);
    }

    [TestMethod]
    public async Task JoinRoom_UnauthenticatedCaller_ReturnsUnauthenticatedAsync()
    {
        // Arrange
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));

        // Act
        StatusCode status = await JoinAndGetStatusAsync(client,
            new JoinRoomRequest { InvitationCode = "AZ9Q2M" },
            CreateOptions("unknown", timeout.Token));

        // Assert
        Assert.AreEqual(StatusCode.Unauthenticated, status);
    }

    [TestMethod]
    public async Task CreatePrivateRoom_SuspendedAccount_ReturnsSpecificFailureCodeAsync()
    {
        // Arrange
        var sanctions = new AllowAllAccountSanctionService { IsSuspended = true };
        await using WebApplication app = await StartServerAsync(sanctions);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));

        // Act
        Task<CreatePrivateRoomResponse> creating = client.CreatePrivateRoomAsync(
            CreateRoomRequest(), CreateOptions("host", timeout.Token)).ResponseAsync;

        // Assert
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(() => creating);
        Assert.AreEqual(StatusCode.PermissionDenied, failure.StatusCode);
        Assert.AreEqual(GrpcFailureCodes.AccountSuspended,
            failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        Assert.AreEqual(sanctions.Suspension.Category,
            failure.Trailers.GetValue(GrpcFailureCodes.SuspensionCategoryTrailerKey));
        Assert.AreEqual(new DateTimeOffset(sanctions.Suspension.EndsAtUtc).ToUnixTimeSeconds()
                .ToString(System.Globalization.CultureInfo.InvariantCulture),
            failure.Trailers.GetValue(GrpcFailureCodes.SuspensionEndsAtTrailerKey));
    }

    [TestMethod]
    public async Task StartGame_SuspendedAfterJoining_ReturnsSuspensionExpiryAsync()
    {
        // Arrange
        var sanctions = new AllowAllAccountSanctionService();
        await using WebApplication app = await StartServerAsync(sanctions);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);
        JoinRoomResponse joined = await rooms.JoinRoomAsync(new JoinRoomRequest
        {
            InvitationCode = created.Room.InvitationCode
        }, CreateOptions("guest", timeout.Token));
        sanctions.IsSuspended = true;
        var lifecycle = (TestGameLifecycleService)app.Services
            .GetRequiredService<IGameLifecycleService>();
        lifecycle.StartFailure = RoomOperationStatus.AccountRestricted;
        string expected = new DateTimeOffset(sanctions.Suspension.EndsAtUtc).ToUnixTimeSeconds()
            .ToString(System.Globalization.CultureInfo.InvariantCulture);
        var games = new GameLifecycle.GameLifecycleClient(channel);

        // Act
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(() => games
            .StartGameAsync(new StartGameRequest
            {
                RoomId = joined.Room.RoomId, ExpectedRoomVersion = joined.Room.Version
            }, host).ResponseAsync);

        // Assert
        Assert.AreEqual(expected,
            failure.Trailers.GetValue(GrpcFailureCodes.SuspensionEndsAtTrailerKey));
    }

    [TestMethod]
    public async Task StartGame_TwoClients_ReceiveTheSameGameIdAsync()
    {
        // Arrange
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
        var watchRequest = new WatchRoomRequest { RoomId = joined.Room.RoomId };
        using AsyncServerStreamingCall<RoomSnapshot> hostWatch =
            host.WatchRoom(watchRequest, hostOptions);
        using AsyncServerStreamingCall<RoomSnapshot> guestWatch =
            guest.WatchRoom(watchRequest, guestOptions);
        await ReadSnapshotAsync(hostWatch.ResponseStream, timeout.Token);
        await ReadSnapshotAsync(guestWatch.ResponseStream, timeout.Token);

        // Act
        var request = new StartGameRequest
        {
            RoomId = joined.Room.RoomId,
            ExpectedRoomVersion = joined.Room.Version
        };
        using AsyncUnaryCall<StartGameResponse> start =
            lifecycle.StartGameAsync(request, hostOptions);
        await Task.WhenAll(ConfirmObservedStartAsync(hostWatch.ResponseStream, host, hostOptions),
            ConfirmObservedStartAsync(guestWatch.ResponseStream, guest, guestOptions));
        StartGameResponse started = await start;
        RoomSnapshot hostSnapshot = await ReadSnapshotAsync(
            hostWatch.ResponseStream, timeout.Token);
        RoomSnapshot guestSnapshot = await ReadSnapshotAsync(
            guestWatch.ResponseStream, timeout.Token);

        // Assert
        Assert.AreEqual(TestGameLifecycleService.SavedGameId, started.GameId);
        Assert.AreEqual(started.GameId, hostSnapshot.GameId);
        Assert.AreEqual(hostSnapshot, guestSnapshot);
        Assert.AreEqual(RoomState.Started, guestSnapshot.State);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_TwoClients_ReceiveConfirmedConfigurationAsync()
    {
        // Arrange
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
        var watch = new WatchRoomRequest { RoomId = joined.Room.RoomId };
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
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };

        // Act
        UpdateRoomConfigurationResponse confirmed = await client.UpdateRoomConfigurationAsync(
            update, host);
        RoomSnapshot observedByHost = await ReadSnapshotAsync(
            hostWatch.ResponseStream, timeout.Token);
        RoomSnapshot observedByGuest = await ReadSnapshotAsync(
            guestWatch.ResponseStream, timeout.Token);

        // Assert
        Assert.AreEqual(3, confirmed.Room.Configuration.CaptureGoal);
        Assert.AreEqual(joined.Room.Version + 1, confirmed.Room.Version);
        Assert.AreEqual(confirmed.Room, observedByHost);
        Assert.AreEqual(confirmed.Room, observedByGuest);
    }

    [TestMethod]
    public async Task CreatePrivateRoom_Retry_ReturnsExistingRoomAsync()
    {
        // Arrange
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);

        // Act
        CreatePrivateRoomResponse retried = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);

        // Assert
        Assert.AreEqual(created.Room, retried.Room);
    }

    [TestMethod]
    [DataRow("unknown", StatusCode.Unauthenticated)]
    [DataRow("guest", StatusCode.PermissionDenied)]
    [DataRow("other", StatusCode.PermissionDenied)]
    public async Task UpdateRoomConfiguration_InvalidIdentity_ReturnsControlledStatusAsync(
        string token, StatusCode expectedStatus)
    {
        // Arrange
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), CreateOptions("host", timeout.Token));
        var update = new UpdateRoomConfigurationRequest
        {
            RoomId = created.Room.RoomId,
            ExpectedVersion = created.Room.Version,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3, GameTimeSeconds = 600, TurnTimeSeconds = 30
            }
        };

        // Act
        Task<UpdateRoomConfigurationResponse> updating = client.UpdateRoomConfigurationAsync(
            update, CreateOptions(token, timeout.Token)).ResponseAsync;

        // Assert
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(() => updating);
        Assert.AreEqual(expectedStatus, failure.StatusCode);
    }

    [TestMethod]
    [DataRow(2)]
    [DataRow(null)]
    public async Task UpdateRoomConfiguration_InvalidConfiguration_ReturnsInvalidArgumentAsync(
        int? captureGoal)
    {
        // Arrange
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);
        var update = new UpdateRoomConfigurationRequest
        {
            RoomId = created.Room.RoomId,
            ExpectedVersion = created.Room.Version
        };
        if (captureGoal.HasValue)
        {
            update.Configuration = new RoomConfiguration
            {
                CaptureGoal = captureGoal.Value, GameTimeSeconds = 600, TurnTimeSeconds = 30
            };
        }

        // Act
        Task<UpdateRoomConfigurationResponse> updating = client.UpdateRoomConfigurationAsync(
            update, host).ResponseAsync;

        // Assert
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(() => updating);
        Assert.AreEqual(StatusCode.InvalidArgument, failure.StatusCode);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_StaleVersion_ReturnsAbortedAsync()
    {
        // Arrange
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CallOptions host = CreateOptions("host", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoomAsync(
            CreateRoomRequest(), host);
        var update = new UpdateRoomConfigurationRequest
        {
            RoomId = created.Room.RoomId,
            ExpectedVersion = 0,
            Configuration = CreateRoomRequest().Configuration
        };

        // Act
        Task<UpdateRoomConfigurationResponse> updating = client.UpdateRoomConfigurationAsync(
            update, host).ResponseAsync;

        // Assert
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(() => updating);
        Assert.AreEqual(StatusCode.Aborted, failure.StatusCode);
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
                CaptureGoal = 1,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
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
