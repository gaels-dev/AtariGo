using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Features.Games.Application;

public interface IGameLifecycleService
{
    Task<RoomOperationResult> StartGameAsync(
        RoomStartRequest startRequest,
        CancellationToken cancellationToken);

    Task<long> StartPublicGameAsync(
        PublicMatchStartRequest request,
        CancellationToken cancellationToken);
}
