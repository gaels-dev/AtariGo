using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Features.Leaderboard.Application;
using AtariGo.Server.Infrastructure.Configuration;

namespace AtariGo.Server.Features.Leaderboard.Transport;

public sealed class LeaderboardGrpcService : AtariGo.Contracts.Leaderboard.LeaderboardBase
{
    private readonly ILeaderboardService _leaderboardService;

    private readonly ILogger<LeaderboardGrpcService> _logger;

    public LeaderboardGrpcService(ILeaderboardService leaderboardService,
        ILogger<LeaderboardGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
        ArgumentNullException.ThrowIfNull(leaderboardService);
        _leaderboardService = leaderboardService;
    }

    private static GetTopPlayersResponse CreateResponse(
        IReadOnlyList<PlayerLeaderboardEntry> players)
    {
        var response = new GetTopPlayersResponse();
        for (int index = 0; index < players.Count; index++)
        {
            response.Entries.Add(new LeaderboardEntry
            {
                Position = index + 1,
                UserName = players[index].UserName,
                Wins = players[index].Wins,
                AvatarId = players[index].AvatarId
            });
        }

        return response;
    }

    public override async Task<GetTopPlayersResponse> GetTopPlayers(
        GetTopPlayersRequest request,
        ServerCallContext context)
    {
        try
        {
            IReadOnlyList<PlayerLeaderboardEntry> players =
                await _leaderboardService.GetTopPlayersAsync(
                    request.Limit,
                    context.CancellationToken);

            return CreateResponse(players);
        }
        catch (Exception exception)
            when (DatabaseConnectionSettings.IsOperationFailure(exception))
        {
            DatabaseConnectionSettings.ReportOperationFailure(exception, _logger, context.Method);
            throw new RpcException(new Status(StatusCode.Unavailable,
                DatabaseConnectionSettings.OperationFailureMessage), new Metadata
                {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable }
                });
        }
    }
}
