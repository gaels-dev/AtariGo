using AtariGo.Client.Services;

namespace AtariGo.Client.Models;

public sealed record PublicMatchSearchContext(
    ClientSessionContext Player, Func<GameplaySession> CreateGameplaySession);
