using AtariGo.Client.Models;

namespace AtariGo.Client.Services.Games;

public interface IGameHistoryClient
{
    Task<GameHistoryQueryResult> ListGamesByPlayerAsync(CancellationToken cancellationToken);
}
