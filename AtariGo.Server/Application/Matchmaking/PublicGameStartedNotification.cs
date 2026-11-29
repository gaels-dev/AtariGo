using AtariGo.Server.Application.Rooms;

namespace AtariGo.Server.Application.Matchmaking;

public sealed record PublicGameStartedNotification(
    long GameId, string OpponentName, string StoneColor) : MatchmakingNotification
{
    public required LobbyConfiguration Configuration { get; init; }
}
