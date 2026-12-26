

namespace AtariGo.Client.Features.Games.Services;

public interface IGameSessionClient
{
    Task<IGameSessionStream> ConnectAsync(
        long gameId,
        CancellationToken cancellationToken);
}
