using Microsoft.Extensions.Logging.Abstractions;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Features.Games.Transport;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Transport;
using AtariGo.Server.Tests.Features.Moderation.Support;
using AtariGo.Server.Tests.Features.Rooms.Support;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Rooms.Transport;

[TestClass]
[TestCategory("Unit")]
public sealed class RoomsGrpcServiceUnitTests
{
    private const int DefaultCaptureGoal = 1;
    private const int GameTimeSeconds = 600;
    private const int TurnTimeSeconds = 30;
    private const int UpdatedCaptureGoal = 3;
    private const int TestTimeoutSeconds = 10;

    [TestMethod]
    public async Task UpdateRoomConfiguration_ValidConfiguration_MapsUpdatedSnapshotAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        ServerCallContext host = RoomTransportTestContext.CreateCall("host");
        CreatePrivateRoomResponse created = await scenario.Service.CreatePrivateRoom(
            CreateRoomRequest(), host);
        RoomSnapshot expected = created.Room.Clone();
        expected.Configuration.CaptureGoal = UpdatedCaptureGoal;
        expected.Version++;
        UpdateRoomConfigurationRequest request = new UpdateRoomConfigurationRequest
        {
            RoomId = created.Room.RoomId, ExpectedVersion = created.Room.Version,
            Configuration = expected.Configuration.Clone()
        };

        UpdateRoomConfigurationResponse response = await scenario.Service.UpdateRoomConfiguration(
            request, host);

        Assert.AreEqual(expected, response.Room);
    }

    [TestMethod]
    public async Task JoinRoom_UnknownCode_ReturnsNotFoundAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            scenario.Service.JoinRoom(new JoinRoomRequest { InvitationCode = "invalid" },
                RoomTransportTestContext.CreateCall("guest")));

        Assert.AreEqual(StatusCode.NotFound, failure?.StatusCode);
    }

    [TestMethod]
    public async Task JoinRoom_GuessedRoomId_ReturnsPermissionDeniedAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        CreatePrivateRoomResponse room = await scenario.Service.CreatePrivateRoom(
            CreateRoomRequest(), RoomTransportTestContext.CreateCall("host"));

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            scenario.Service.JoinRoom(new JoinRoomRequest { RoomId = room.Room.RoomId },
                RoomTransportTestContext.CreateCall("guest")));

        Assert.AreEqual(StatusCode.PermissionDenied, failure?.StatusCode);
    }

    [TestMethod]
    public async Task JoinRoom_UnknownSession_ReturnsUnauthenticatedAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            scenario.Service.JoinRoom(new JoinRoomRequest { InvitationCode = "AZ9Q2M" },
                RoomTransportTestContext.CreateCall("unknown")));

        Assert.AreEqual(StatusCode.Unauthenticated, failure?.StatusCode);
    }

    [TestMethod]
    public async Task CreatePrivateRoom_SuspendedAccount_ReturnsPermissionDeniedStatusCodeAsync()
    {
        var sanctions = new AllowAllAccountSanctionService
        {
            IsSuspended = true
        };
        using RoomTransportTestContext scenario = new RoomTransportTestContext(sanctions);
        RoomsGrpcService client = scenario.Service;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        Task<CreatePrivateRoomResponse> creating = client.CreatePrivateRoom(
            CreateRoomRequest(), CreateCall("host", timeout.Token));
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => creating);

        Assert.AreEqual(StatusCode.PermissionDenied, failure?.StatusCode);
    }

    [TestMethod]
    public async Task CreatePrivateRoom_SuspendedAccount_ReturnsAccountSuspendedFailureCodeAsync()
    {
        var sanctions = new AllowAllAccountSanctionService
        {
            IsSuspended = true
        };
        using RoomTransportTestContext scenario = new RoomTransportTestContext(sanctions);
        RoomsGrpcService client = scenario.Service;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        Task<CreatePrivateRoomResponse> creating = client.CreatePrivateRoom(
            CreateRoomRequest(), CreateCall("host", timeout.Token));
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => creating);

        Assert.AreEqual(GrpcFailureCodes.AccountSuspended, failure?.Trailers.GetValue(
            GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    public async Task CreatePrivateRoom_SuspendedAccount_ReturnsSuspensionCategoryAsync()
    {
        var sanctions = new AllowAllAccountSanctionService
        {
            IsSuspended = true
        };
        using RoomTransportTestContext scenario = new RoomTransportTestContext(sanctions);
        RoomsGrpcService client = scenario.Service;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        Task<CreatePrivateRoomResponse> creating = client.CreatePrivateRoom(
            CreateRoomRequest(), CreateCall("host", timeout.Token));
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => creating);

        Assert.AreEqual(sanctions.Suspension.Category, failure?.Trailers.GetValue(
            GrpcFailureCodes.SuspensionCategoryTrailerKey));
    }

    [TestMethod]
    public async Task
    CreatePrivateRoom_SuspendedAccount_ReturnsSuspensionExpiryAsync()
    {
        var sanctions = new AllowAllAccountSanctionService
        {
            IsSuspended = true
        };
        using RoomTransportTestContext scenario = new RoomTransportTestContext(sanctions);
        RoomsGrpcService client = scenario.Service;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        Task<CreatePrivateRoomResponse> creating = client.CreatePrivateRoom(
            CreateRoomRequest(), CreateCall("host", timeout.Token));
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => creating);

        Assert.AreEqual(new DateTimeOffset(
            sanctions.Suspension.EndsAtUtc).ToUnixTimeSeconds().ToString(
                System.Globalization.CultureInfo.InvariantCulture),
                    failure?.Trailers.GetValue(GrpcFailureCodes.SuspensionEndsAtTrailerKey));
    }

    [TestMethod]
    public async Task StartGame_SuspendedAfterJoining_ReturnsSuspensionExpiryAsync()
    {
        var sanctions = new AllowAllAccountSanctionService();
        using RoomTransportTestContext scenario = new RoomTransportTestContext(sanctions);
        RoomsGrpcService rooms = scenario.Service;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        ServerCallContext host = CreateCall("host", timeout.Token);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoom(
            CreateRoomRequest(), host);
        JoinRoomResponse joined = await rooms.JoinRoom(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
                CreateCall("guest", timeout.Token));
        sanctions.IsSuspended = true;
        TestGameLifecycleService lifecycle = scenario.Lifecycle;
        lifecycle.StartFailure = RoomOperationStatus.AccountRestricted;
        string expected = new DateTimeOffset(
            sanctions.Suspension.EndsAtUtc).ToUnixTimeSeconds().ToString(
                System.Globalization.CultureInfo.InvariantCulture);
        GameLifecycleGrpcService games = scenario.GameService;
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => games.StartGame(
                new StartGameRequest { RoomId = joined.Room
                    .RoomId, ExpectedRoomVersion = joined.Room.Version }, host));

        Assert.AreEqual(expected, failure?.Trailers.GetValue(
            GrpcFailureCodes.SuspensionEndsAtTrailerKey));
    }

    [TestMethod]
    public async Task CreatePrivateRoom_Retry_ReturnsExistingRoomAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomsGrpcService client = scenario.Service;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        ServerCallContext host = CreateCall("host", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoom(
            CreateRoomRequest(), host);
        CreatePrivateRoomResponse retried = await client.CreatePrivateRoom(
            CreateRoomRequest(), host);

        Assert.AreEqual(created.Room, retried.Room);
    }

    [TestMethod]
    [DataRow("unknown", StatusCode.Unauthenticated)]
    [DataRow("guest", StatusCode.PermissionDenied)]
    [DataRow("other", StatusCode.PermissionDenied)]
    public async Task
    UpdateRoomConfiguration_InvalidIdentity_ReturnsExpectedStatusAsync(
        string token, StatusCode expectedStatus)
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomsGrpcService client = scenario.Service;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        CreatePrivateRoomResponse created = await client.CreatePrivateRoom(
            CreateRoomRequest(), CreateCall("host", timeout.Token));
        var update = new UpdateRoomConfigurationRequest
        {
            RoomId = created.Room.RoomId,
            ExpectedVersion = created.Room.Version,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3,
                GameTimeSeconds = GameTimeSeconds,
                TurnTimeSeconds = TurnTimeSeconds
            }
        };
        Task<UpdateRoomConfigurationResponse> updating =
            client.UpdateRoomConfiguration(update, CreateCall(token,
                timeout.Token));
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => updating);

        Assert.AreEqual(expectedStatus, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow(2)]
    [DataRow(null)]
    public async Task
    UpdateRoomConfiguration_InvalidConfiguration_ReturnsInvalidArgumentStatusCodeAsync(
        int? captureGoal)
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomsGrpcService client = scenario.Service;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        ServerCallContext host = CreateCall("host", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoom(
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
                CaptureGoal = captureGoal.Value,
                GameTimeSeconds = GameTimeSeconds,
                TurnTimeSeconds = TurnTimeSeconds
            };
        }

        Task<UpdateRoomConfigurationResponse> updating =
            client.UpdateRoomConfiguration(update, host);
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => updating);

        Assert.AreEqual(StatusCode.InvalidArgument, failure?.StatusCode);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_StaleVersion_ReturnsAbortedStatusCodeAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomsGrpcService client = scenario.Service;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        ServerCallContext host = CreateCall("host", timeout.Token);
        CreatePrivateRoomResponse created = await client.CreatePrivateRoom(
            CreateRoomRequest(), host);
        var update = new UpdateRoomConfigurationRequest
        {
            RoomId = created.Room.RoomId,
            ExpectedVersion = 0,
            Configuration = CreateRoomRequest().Configuration
        };
        Task<UpdateRoomConfigurationResponse> updating =
            client.UpdateRoomConfiguration(update, host);
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => updating);

        Assert.AreEqual(StatusCode.Aborted, failure?.StatusCode);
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

    private static ServerCallContext CreateCall(string token, CancellationToken cancellationToken)
    {
        return RoomTransportTestContext.CreateCall(token, cancellationToken);
    }
}
