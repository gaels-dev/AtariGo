using Microsoft.Extensions.Logging.Abstractions;

using Grpc.Core;

using AtariGo.Server.Features.Games.Transport;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Transport;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Tests.Features.Authentication.Transport;
using AtariGo.Server.Tests.Features.Moderation.Support;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Rooms.Support;

internal sealed class RoomTransportTestContext : IDisposable
{
    public RoomTransportTestContext(AllowAllAccountSanctionService? sanctions = null)
    {
        Sanctions = sanctions ?? new AllowAllAccountSanctionService();
        Rooms = new RoomsService(Time, Connections, NullLogger<RoomsService>.Instance);
        TestRoomSessionService sessions = new TestRoomSessionService();
        Service = new RoomsGrpcService(Rooms, sessions, Sanctions,
            NullLogger<RoomsGrpcService>.Instance);
        Lifecycle = new TestGameLifecycleService(Rooms);
        GameService = new GameLifecycleGrpcService(Lifecycle, sessions, Sanctions,
            NullLogger<GameLifecycleGrpcService>.Instance);
        Invitations = new RoomInvitationServiceStub(Rooms);
        InvitationService = new RoomInvitationsGrpcService(sessions, Invitations, Rooms,
            Sanctions, NullLogger<RoomInvitationsGrpcService>.Instance);
    }

    public ManualTimeProvider Time { get; } = new ManualTimeProvider();

    public SessionConnectionRegistry Connections { get; } = new SessionConnectionRegistry();

    public RoomsService Rooms { get; }

    public RoomsGrpcService Service { get; }

    public TestGameLifecycleService Lifecycle { get; }

    public GameLifecycleGrpcService GameService { get; }

    public AllowAllAccountSanctionService Sanctions { get; }

    public RoomInvitationServiceStub Invitations { get; }

    public RoomInvitationsGrpcService InvitationService { get; }

    public static ServerCallContext CreateCall(string token,
        CancellationToken cancellationToken = default)
    {
        AuthenticationTestCallContext call = new AuthenticationTestCallContext(cancellationToken);
        call.RequestHeaders.Add("authorization", $"Bearer {token}");
        return call;
    }

    public void Dispose()
    {
        Connections.Dispose();
    }
}
