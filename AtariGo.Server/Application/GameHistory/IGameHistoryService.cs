using AtariGo.Server.Features.Sessions.Application;

namespace AtariGo.Server.Application.GameHistory;

public interface IGameHistoryService
{
    Task<IReadOnlyList<GameHistoryEntry>> ListGamesByPlayerAsync(
        SessionIdentity identity,
        CancellationToken cancellationToken);
}
