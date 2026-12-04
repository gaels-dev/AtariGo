using AtariGo.Client.Services.Games;

namespace AtariGo.Client.Models;

public sealed record PublicMatchSearchContext(
    ClientSessionContext Player, Func<GameplaySession> CreateGameplaySession);
