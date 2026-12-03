namespace AtariGo.Server.Application.Games.Transitions;

public readonly record struct GameTurnConfirmationContext(
    long Version, DateTime NowUtc, int TurnTimeSeconds);
