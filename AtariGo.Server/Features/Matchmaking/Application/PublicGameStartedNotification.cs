using AtariGo.Server.Application.Rooms;

namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed record PublicGameStartedNotification(
    long GameId, string OpponentName, string StoneColor) : MatchmakingNotification
{
    public required LobbyConfiguration Configuration { get; init; }
}
