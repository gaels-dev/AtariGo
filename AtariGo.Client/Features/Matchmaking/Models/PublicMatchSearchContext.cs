using AtariGo.Client.Models;
using AtariGo.Client.Services.Games;

namespace AtariGo.Client.Features.Matchmaking.Models;

public sealed record PublicMatchSearchContext(
    ClientSessionContext Player, Func<GameplaySession> CreateGameplaySession);
