

namespace AtariGo.Client.Services.Games;

public interface IGameSessionClient
{
    Task<IGameSessionStream> ConnectAsync(
        long gameId,
        CancellationToken cancellationToken);
}
