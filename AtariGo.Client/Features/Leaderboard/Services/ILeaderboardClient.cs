using AtariGo.Contracts;

namespace AtariGo.Client.Features.Leaderboard.Services;

public interface ILeaderboardClient
{
    Task<GetTopPlayersResponse> GetTopPlayersAsync(
        int limit,
        CancellationToken cancellationToken = default);
}
