using AtariGo.Server.Features.Sessions.Application;

namespace AtariGo.Server.Features.Games.Application.History;

public interface IGameHistoryService
{
    Task<IReadOnlyList<GameHistoryEntry>> ListGamesByPlayerAsync(
        SessionIdentity identity,
        CancellationToken cancellationToken);
}
