using AtariGo.Client.Shared.Models;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Rooms.Models;

public sealed record PrivateRoomNavigationContext(RoomSnapshot Room, bool IsHost)
{
    public int InvitationRecipientUserId
    {
        get; init;
    }
}
