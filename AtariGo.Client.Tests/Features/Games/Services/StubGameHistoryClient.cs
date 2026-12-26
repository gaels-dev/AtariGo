using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Games.Services;

namespace AtariGo.Client.Tests.Features.Games.Services;

public sealed class StubGameHistoryClient : IGameHistoryClient
{
    public Task<GameHistoryQueryResult> Response
    {
        get; set;
    } =
        Task.FromResult(new GameHistoryQueryResult());

    public CancellationToken RequestToken
    {
        get; private set;
    }

    public Task<GameHistoryQueryResult> ListGamesByPlayerAsync(CancellationToken cancellationToken)
    {
        RequestToken = cancellationToken;
        return Response;
    }
}
