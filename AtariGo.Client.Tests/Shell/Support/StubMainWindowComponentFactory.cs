using AtariGo.Client.Features.Matchmaking.Services;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Features.Sessions.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shell.Services;

namespace AtariGo.Client.Tests.Shell.Support;

internal sealed class StubMainWindowComponentFactory : IMainWindowComponentFactory
{
    public ISessionClient? SessionClient { get; init; }

    public RoomInvitationsViewModel? RoomInvitations { get; init; }

    public IGuestIdentityClient? GuestIdentityClient { get; init; }

    public ISessionClient? CreateSessionClient(ClientSessionContext sessionContext)
    {
        ArgumentNullException.ThrowIfNull(sessionContext);
        return SessionClient;
    }

    public RoomInvitationsViewModel? CreateIncomingRoomInvitations(
        ClientSessionContext sessionContext)
    {
        ArgumentNullException.ThrowIfNull(sessionContext);
        return RoomInvitations;
    }

    public IGuestIdentityClient? CreateGuestIdentityClient(ClientSessionContext sessionContext)
    {
        ArgumentNullException.ThrowIfNull(sessionContext);
        return GuestIdentityClient;
    }
}
