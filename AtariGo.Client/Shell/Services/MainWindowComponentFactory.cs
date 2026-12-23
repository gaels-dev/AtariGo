using AtariGo.Client.Features.Matchmaking.Services;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.Services;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Features.Sessions.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;

namespace AtariGo.Client.Shell.Services;

public sealed class MainWindowComponentFactory : IMainWindowComponentFactory
{
    private readonly INavigationService _navigationService;

    public MainWindowComponentFactory(INavigationService navigationService)
    {
        ArgumentNullException.ThrowIfNull(navigationService);
        _navigationService = navigationService;
    }

    public SessionConnectionController? CreateSessionConnection(ClientSessionContext sessionContext)
    {
        ArgumentNullException.ThrowIfNull(sessionContext);
        if (sessionContext.IsGuest || string.IsNullOrWhiteSpace(sessionContext.SessionToken))
        {
            return null;
        }

        return new SessionConnectionController(new GrpcSessionClient(sessionContext.SessionToken));
    }

    public RoomInvitationsViewModel? CreateIncomingRoomInvitations(
        ClientSessionContext sessionContext)
    {
        ArgumentNullException.ThrowIfNull(sessionContext);
        if (sessionContext.IsGuest || string.IsNullOrWhiteSpace(sessionContext.SessionToken))
        {
            return null;
        }

        return new RoomInvitationsViewModel(_navigationService,
            new GrpcRoomInvitationsClient(sessionContext.SessionToken),
            new RoomInvitationsNavigationContext(RoomInvitationsNavigationContext.IncomingRoomId));
    }

    public IGuestIdentityClient? CreateGuestIdentityClient(ClientSessionContext sessionContext)
    {
        ArgumentNullException.ThrowIfNull(sessionContext);
        if (!sessionContext.IsGuest || string.IsNullOrWhiteSpace(sessionContext.GuestCredential))
        {
            return null;
        }

        return new GrpcMatchmakingClient(guestCredential: sessionContext.GuestCredential);
    }
}
