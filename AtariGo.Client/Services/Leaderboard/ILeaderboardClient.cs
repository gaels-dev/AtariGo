using AtariGo.Contracts;

namespace AtariGo.Client.Services.Leaderboard;

public interface ILeaderboardClient
{
    Task<GetTopPlayersResponse> GetTopPlayersAsync(
        int limit,
        CancellationToken cancellationToken = default);
}
