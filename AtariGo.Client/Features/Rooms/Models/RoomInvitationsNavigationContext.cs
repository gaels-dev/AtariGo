using System.Collections.ObjectModel;

using AtariGo.Client.Models;
using AtariGo.Client.ViewModels;

namespace AtariGo.Client.Features.Rooms.Models;

public sealed record RoomInvitationsNavigationContext(int RoomId)
{
    public const int IncomingRoomId = 0;

    public ObservableCollection<FriendItemViewModel> Friends { get; init; } = new();

    public int InvitationRecipientUserId
    {
        get; init;
    }
}
