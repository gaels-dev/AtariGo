using AtariGo.GameLogic.Models;

namespace AtariGo.Server.Features.Games.Application.Transitions;

public static class GameTurnConfirmationRules
{
    public static GameRuntimeState Begin(GameRuntimeState state,
        GameTurnConfirmationContext confirmation)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(confirmation.TurnTimeSeconds);
        DateTime deadline = confirmation.NowUtc.AddSeconds(
            GameRuntimeState.TurnConfirmationSeconds);
        TimeSpan turnDuration = TimeSpan.FromSeconds(confirmation.TurnTimeSeconds);
        return state with
        {
            PausedTurnRemainingMilliseconds = (long)turnDuration.TotalMilliseconds,
            PendingTurnVersion = confirmation.Version,
            TurnConfirmationDeadlineUtc = deadline,
            DeadlineUtc = deadline
        };
    }

    public static GameRuntimeState Expire(GameRuntimeState state, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.TurnConfirmationDeadlineUtc is not DateTime deadline
            || deadline > now || !state.PendingTurnVersion.HasValue)
        {
            return state;
        }
        GameRuntimeState waiting = state with { TurnConfirmationDeadlineUtc = null };
        return GameConnectionRules.Disconnect(waiting, state.Board.CurrentTurn, deadline);
    }

    public static GameRuntimeState Acknowledge(GameRuntimeState state, StoneColor color,
        GameTurnConfirmationContext confirmation)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Status != GameRuntimeState.Playing
            || state.PendingTurnVersion != confirmation.Version || state.Board.CurrentTurn != color)
        {
            return state;
        }
        DateTime now = confirmation.NowUtc;
        GameRuntimeState current = Expire(state, now);
        current = GameConnectionRules.Reconnect(current, color, now);
        DateTime? ownDeadline = color == StoneColor.Black
            ? current.BlackReconnectDeadlineUtc : current.WhiteReconnectDeadlineUtc;
        if (ownDeadline.HasValue)
        {
            return current;
        }
        DateTime? otherDeadline = color == StoneColor.Black
            ? current.WhiteReconnectDeadlineUtc : current.BlackReconnectDeadlineUtc;
        return current with
        {
            PendingTurnVersion = null,
            TurnConfirmationDeadlineUtc = null,
            PausedTurnRemainingMilliseconds = otherDeadline.HasValue
                ? current.PausedTurnRemainingMilliseconds : null,
            DeadlineUtc = otherDeadline ?? now.AddSeconds(confirmation.TurnTimeSeconds)
        };
    }
}
