using AtariGo.Client.Features.Games.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Games.Models;

public sealed record PublicMatchNavigationContext(
    PublicGameStarted Game,
    bool IsGuest,
    string PlayerName)
{
    public GameplaySession? PreparedSession { get; init; }
}
