namespace AtariGo.Server.Features.Leaderboard.Application;

public interface ILeaderboardService
{
    Task<IReadOnlyList<PlayerLeaderboardEntry>> GetTopPlayersAsync(
        int requestedLimit,
        CancellationToken cancellationToken);
}
