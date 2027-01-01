using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;

namespace AtariGo.Server.Tests.Features.Games.Support;

internal sealed class FailingGameSessionCatalog : IGameSessionCatalog
{
    private readonly Exception _failure;

    public FailingGameSessionCatalog(Exception failure)
    {
        ArgumentNullException.ThrowIfNull(failure);
        _failure = failure;
    }

    public Task<GameSessionDefinition?> FindForPlayerAsync(
        GameSessionPlayerRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Task.FromException<GameSessionDefinition?>(_failure);
    }
}
