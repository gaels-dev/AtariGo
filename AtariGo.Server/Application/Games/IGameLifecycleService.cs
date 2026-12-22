using AtariGo.Server.Application.Rooms;
using AtariGo.Server.Features.Matchmaking.Application;

namespace AtariGo.Server.Application.Games;

public interface IGameLifecycleService
{
    Task<RoomOperationResult> StartGameAsync(
        RoomStartRequest startRequest,
        CancellationToken cancellationToken);

    Task<long> StartPublicGameAsync(
        PublicMatchStartRequest request,
        CancellationToken cancellationToken);
}
