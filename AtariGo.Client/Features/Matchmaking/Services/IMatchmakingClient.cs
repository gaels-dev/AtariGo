using AtariGo.Contracts;

namespace AtariGo.Client.Features.Matchmaking.Services;

public interface IMatchmakingClient
{
    IAsyncEnumerable<MatchmakingEvent> SearchPublicMatchAsync(
        CancellationToken cancellationToken);
}
