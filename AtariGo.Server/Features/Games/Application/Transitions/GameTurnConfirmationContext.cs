namespace AtariGo.Server.Features.Games.Application.Transitions;

public readonly record struct GameTurnConfirmationContext(
    long Version, DateTime NowUtc, int TurnTimeSeconds);
