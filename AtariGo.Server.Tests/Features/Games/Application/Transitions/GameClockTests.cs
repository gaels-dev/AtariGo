using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Transitions;

namespace AtariGo.Server.Tests.Features.Games.Application.Transitions;

[TestClass]
[TestCategory("Unit")]
public sealed class GameClockTests
{
    private const int TurnTimeSeconds = 30;
    private const int SkippedTurns = 2;
    private static readonly DateTime now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void Advance_ExpiredWaitingGame_CancelsGame()
    {
        GameRuntimeState runtime = GameRuntimeState.CreateInitial(1, now);

        GameRuntimeState result = GameClock.Advance(runtime,
            now.AddSeconds(GameRuntimeState.ConnectionGraceSeconds), TurnTimeSeconds);

        Assert.AreEqual(GameRuntimeState.Cancelled, result.Status);
    }

    [TestMethod]
    public void Advance_ElapsedTurns_AdvancesTurnNumber()
    {
        GameRuntimeState runtime = new GameRuntimeState
        {
            Status = GameRuntimeState.Playing, DeadlineUtc = now.AddSeconds(TurnTimeSeconds)
        };

        GameRuntimeState result = GameClock.Advance(runtime,
            now.AddSeconds(TurnTimeSeconds * SkippedTurns), TurnTimeSeconds);

        Assert.AreEqual(runtime.Board.TurnNumber + SkippedTurns, result.Board.TurnNumber);
    }

    [TestMethod]
    public void Advance_PausedTurn_PreservesRuntime()
    {
        GameRuntimeState runtime = new GameRuntimeState
        {
            Status = GameRuntimeState.Playing, DeadlineUtc = now,
            PausedTurnRemainingMilliseconds = (long)TimeSpan.FromSeconds(TurnTimeSeconds)
                .TotalMilliseconds
        };

        GameRuntimeState result = GameClock.Advance(runtime,
            now.AddSeconds(TurnTimeSeconds), TurnTimeSeconds);

        Assert.AreSame(runtime, result);
    }
}
