using AtariGo.Client.Shared.Models;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Rooms.Models;

public sealed record PrivateRoomSessionUpdate(
    RoomSnapshot Room,
    bool IsSynchronized,
    ClientFailureReason Failure)
{
    public bool IsStartRecovery
    {
        get; init;
    }

    public bool ReturnToLobby { get; init; }
}
