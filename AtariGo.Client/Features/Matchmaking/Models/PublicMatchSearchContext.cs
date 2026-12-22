using AtariGo.Client.Shared.Models;
using AtariGo.Client.Features.Games.Services;

namespace AtariGo.Client.Features.Matchmaking.Models;

public sealed record PublicMatchSearchContext(
    ClientSessionContext Player, Func<GameplaySession> CreateGameplaySession);
