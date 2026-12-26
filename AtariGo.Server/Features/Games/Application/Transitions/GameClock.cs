using AtariGo.GameLogic.Models;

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
        long elapsedTicks = now.Ticks - runtime.DeadlineUtc.Ticks;
        long periodTicks = TimeSpan.FromSeconds(seconds).Ticks;
        long skipped = elapsedTicks / periodTicks + 1;
        StoneColor turn = runtime.Board.CurrentTurn;
        const int PlayersPerCycle = 2;
        if (skipped % PlayersPerCycle != 0)
        {
            turn = turn == StoneColor.Black ? StoneColor.White : StoneColor.Black;
        }
        return runtime with
        {
            Board = runtime.Board with
            {
                CurrentTurn = turn,
                TurnNumber = checked(runtime.Board.TurnNumber + (int)skipped)
            },
            DeadlineUtc = runtime.DeadlineUtc.AddTicks(skipped * periodTicks)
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
