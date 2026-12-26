using AtariGo.Server.Features.Games.Application.Sessions;

namespace AtariGo.Server.Features.Games.Application;

public interface IGameSessionCatalog
{
    Task<GameSessionDefinition?> FindForPlayerAsync(
        GameSessionPlayerRequest request,
        CancellationToken cancellationToken);
}
