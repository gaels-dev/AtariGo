using Grpc.Core;

using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Leaderboard.Services
{
    public sealed class GrpcLeaderboardClient : ILeaderboardClient
    {
        private readonly AtariGo.Contracts.Leaderboard.LeaderboardClient _client;

        public GrpcLeaderboardClient()
            : this(GrpcClientConnection.Shared.CallInvoker)
        {
        }

        public GrpcLeaderboardClient(CallInvoker callInvoker)
        {
            ArgumentNullException.ThrowIfNull(callInvoker);
            _client = new AtariGo.Contracts.Leaderboard.LeaderboardClient(callInvoker);
        }

        public Task<GetTopPlayersResponse> GetTopPlayersAsync(
            int limit,
            CancellationToken cancellationToken = default)
        {
            return GrpcCallPolicy.ExecuteAsync(() => _client.GetTopPlayersAsync(
                new GetTopPlayersRequest { Limit = limit },
                GrpcCallPolicy.CreateOptions(cancellationToken)).ResponseAsync);
        }
    }
}
