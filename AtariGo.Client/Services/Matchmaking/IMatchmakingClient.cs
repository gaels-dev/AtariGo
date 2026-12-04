using AtariGo.Contracts;

namespace AtariGo.Client.Services.Matchmaking;

public interface IMatchmakingClient
{
    IAsyncEnumerable<MatchmakingEvent> SearchPublicMatchAsync(
        CancellationToken cancellationToken);
}
