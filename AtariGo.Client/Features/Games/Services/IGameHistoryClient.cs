using AtariGo.Client.Features.Games.Models;

namespace AtariGo.Client.Features.Games.Services;

public interface IGameHistoryClient
{
    Task<GameHistoryQueryResult> ListGamesByPlayerAsync(CancellationToken cancellationToken);
}
