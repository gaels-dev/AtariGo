using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Features.Matchmaking.Transport;
using AtariGo.Server.Tests.Features.Moderation.Support;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Matchmaking.Support;

internal sealed class DirectMatchmakingTestContext : IDisposable
{
    private readonly GameOperationGate _operations = new();

    public DirectMatchmakingTestContext(TimeProvider? time = null)
    {
        Time = time ?? new ManualTimeProvider();
        Games = new GameSessionRegistry(Time, _operations);
        Guests = new GuestIdentityRegistry(Time, Games, NullLogger<GuestIdentityRegistry>.Instance);
        Queue = new InMemoryPublicMatchmakingQueue(Time);
        PublicMatchmakingService matchmaking = new PublicMatchmakingService(Queue, Lifecycle, Time);
        Service = new MatchmakingGrpcService(matchmaking, Guests, new TestRoomSessionService(),
            Sanctions, NullLogger<MatchmakingGrpcService>.Instance);
    }

    public TimeProvider Time { get; }

    public GameSessionRegistry Games { get; }

    public GuestIdentityRegistry Guests { get; }

    public InMemoryPublicMatchmakingQueue Queue { get; }

    public ControlledPublicGameLifecycleService Lifecycle { get; } = new();

    public AllowAllAccountSanctionService Sanctions { get; } = new();

    public MatchmakingGrpcService Service { get; }

    public MatchmakingTicket QueueGuest(IssuedGuestIdentity guest)
    {
        return Queue.Join(new MatchmakingPlayer
        {
            PlayerKey = GameSessionRules.CreateGuestKey(guest.Identity.GuestId),
            DisplayName = guest.Identity.DisplayName, GuestName = guest.Identity.DisplayName,
            GuestIdentityId = guest.Identity.GuestId
        }) ?? throw new InvalidOperationException("The test guest was already queued.");
    }

    public void Dispose()
    {
        _operations.Dispose();
    }
}
