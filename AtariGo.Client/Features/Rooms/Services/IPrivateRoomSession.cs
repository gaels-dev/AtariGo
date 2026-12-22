using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Rooms.Services;

public interface IPrivateRoomSession : IDisposable
{
    event Action<PrivateRoomSessionUpdate>? Updated;

    RoomSnapshot Room
    {
        get;
    }

    Task WatchAsync(CancellationToken cancellationToken);

    Task StartGameAsync(int captureGoal, CancellationToken cancellationToken);

    Task<bool> LeaveAsync(CancellationToken cancellationToken);
}
