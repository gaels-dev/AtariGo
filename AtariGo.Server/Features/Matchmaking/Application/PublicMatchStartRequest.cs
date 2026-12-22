using AtariGo.Server.Application.Games;
using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed record PublicMatchStartRequest(
    MatchmakingPlayer BlackPlayer,
    MatchmakingPlayer WhitePlayer,
    LobbyConfiguration Configuration)
{
    public PublicGameEntry? Entry { get; init; }
}
