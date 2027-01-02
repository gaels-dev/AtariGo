using AtariGo.GameLogic.Models;
using AtariGo.GameLogic.Rules;
using AtariGo.Server.Data;

namespace AtariGo.Server.Features.Games.Application.Transitions;

public static class GameClock
{
    public static GameRuntimeState Advance(GameRuntimeState runtime, DateTime now, int seconds)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        if (runtime.IsTerminal || runtime.PausedTurnRemainingMilliseconds.HasValue
            || now < runtime.DeadlineUtc)
        {
            return runtime;
        }
        if (runtime.Status == GameRuntimeState.Waiting)
        {
            return CancelWaiting(runtime);
        }
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
        while (!runtime.IsTerminal && runtime.DeadlineUtc <= now)
        {
            runtime = ExpireTurn(runtime, seconds);
        }
        return runtime;
    }

    private static GameRuntimeState ExpireTurn(GameRuntimeState runtime, int seconds)
    {
        bool blackTurn = runtime.Board.CurrentTurn == StoneColor.Black;
        int black = runtime.BlackExpiredTurns + (blackTurn ? 1 : 0);
        int white = runtime.WhiteExpiredTurns + (blackTurn ? 0 : 1);
        StoneColor opponent = GameRulesEngine.GetOpponent(runtime.Board.CurrentTurn);
        GameRuntimeState next = runtime with
        {
            BlackExpiredTurns = black,
            WhiteExpiredTurns = white,
            Board = runtime.Board with
            {
                CurrentTurn = opponent,
                TurnNumber = checked(runtime.Board.TurnNumber + 1)
            },
            DeadlineUtc = runtime.DeadlineUtc.AddSeconds(seconds)
        };
        if (Math.Max(black, white) < GameRuntimeState.MaximumExpiredTurnsPerPlayer)
        {
            return next;
        }
        return next with
        {
            Status = GameRuntimeState.Completed,
            Board = next.Board with { Winner = opponent },
            EndReason = DatabaseValues.GameEndReasons.TurnTimeoutLimit
        };
    }

    internal static GameRuntimeState CancelWaiting(GameRuntimeState runtime)
    {
        return runtime with
        {
            Status = GameRuntimeState.Cancelled,
            EndReason = "ConnectionTimeout"
        };
    }
}
