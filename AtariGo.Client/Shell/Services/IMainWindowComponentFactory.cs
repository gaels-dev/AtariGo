using AtariGo.Client.Features.Matchmaking.Services;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Features.Sessions.Services;
using AtariGo.Client.Shared.Models;

namespace AtariGo.Client.Shell.Services;

public interface IMainWindowComponentFactory
{
    SessionConnectionController? CreateSessionConnection(ClientSessionContext sessionContext);

    RoomInvitationsViewModel? CreateIncomingRoomInvitations(ClientSessionContext sessionContext);

    IGuestIdentityClient? CreateGuestIdentityClient(ClientSessionContext sessionContext);
}
