using AtariGo.GameLogic.Models;
using AtariGo.GameLogic.Rules;
using AtariGo.Server.Data;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Transitions;

namespace AtariGo.Server.Tests.Features.Games.Application.Transitions;

[TestClass]
[TestCategory("Unit")]
public sealed class GameClockTests
{
    private const int TurnTimeSeconds = 30;
    private const int SkippedTurns = 2;
    private static readonly TimeSpan overdueInterval = TimeSpan.FromHours(1);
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
            BlackExpiredTurns = GameRuntimeState.MaximumExpiredTurnsPerPlayer - 1,
            PausedTurnRemainingMilliseconds = (long)TimeSpan.FromSeconds(TurnTimeSeconds)
                .TotalMilliseconds
        };

        GameRuntimeState result = GameClock.Advance(runtime,
            now.AddSeconds(TurnTimeSeconds), TurnTimeSeconds);

        Assert.AreSame(runtime, result);
    }

    [TestMethod]
    public void Advance_BeforeDeadline_PreservesRuntime()
    {
        GameRuntimeState runtime = CreatePlaying(StoneColor.Black);

        GameRuntimeState result = GameClock.Advance(runtime, now, TurnTimeSeconds);

        Assert.AreSame(runtime, result);
    }

    [TestMethod]
    [DataRow(StoneColor.Black)]
    [DataRow(StoneColor.White)]
    public void Advance_ExpiredTurn_IncrementsActivePlayersCounter(StoneColor color)
    {
        GameRuntimeState runtime = CreatePlaying(color);

        GameRuntimeState result = GameClock.Advance(runtime, runtime.DeadlineUtc, TurnTimeSeconds);
        int expired = color == StoneColor.Black
            ? result.BlackExpiredTurns : result.WhiteExpiredTurns;

        Assert.AreEqual(1, expired);
    }

    [TestMethod]
    [DataRow(StoneColor.Black)]
    [DataRow(StoneColor.White)]
    public void Advance_ExpiredTurn_PreservesOpponentsCounter(StoneColor color)
    {
        GameRuntimeState runtime = CreatePlaying(color);

        GameRuntimeState result = GameClock.Advance(runtime, runtime.DeadlineUtc, TurnTimeSeconds);
        int expired = color == StoneColor.Black
            ? result.WhiteExpiredTurns : result.BlackExpiredTurns;

        Assert.AreEqual(0, expired);
    }

    [TestMethod]
    public void Advance_BothPlayersBelowLimit_KeepsGameInProgress()
    {
        GameRuntimeState runtime = CreatePlaying(StoneColor.Black);
        int turns = (GameRuntimeState.MaximumExpiredTurnsPerPlayer - 1)
            * GameSessionRules.PlayerCount;

        GameRuntimeState result = GameClock.Advance(runtime,
            now.AddSeconds(turns * TurnTimeSeconds), TurnTimeSeconds);

        Assert.AreEqual(GameRuntimeState.Playing, result.Status);
    }

    [TestMethod]
    [DataRow(StoneColor.Black)]
    [DataRow(StoneColor.White)]
    public void Advance_ThirdExpiration_AwardsVictoryToOpponent(StoneColor color)
    {
        GameRuntimeState runtime = CreatePlaying(color) with
        {
            BlackExpiredTurns = GameRuntimeState.MaximumExpiredTurnsPerPlayer - 1,
            WhiteExpiredTurns = GameRuntimeState.MaximumExpiredTurnsPerPlayer - 1
        };

        GameRuntimeState result = GameClock.Advance(runtime, runtime.DeadlineUtc, TurnTimeSeconds);

        Assert.AreEqual(GameRulesEngine.GetOpponent(color), result.Board.Winner);
    }

    [TestMethod]
    public void Advance_ThirdExpiration_RecordsTimeoutLimitReason()
    {
        GameRuntimeState runtime = CreatePlaying(StoneColor.Black) with
        {
            BlackExpiredTurns = GameRuntimeState.MaximumExpiredTurnsPerPlayer - 1
        };

        GameRuntimeState result = GameClock.Advance(runtime, runtime.DeadlineUtc, TurnTimeSeconds);

        Assert.AreEqual(DatabaseValues.GameEndReasons.TurnTimeoutLimit, result.EndReason);
    }

    [TestMethod]
    [DataRow(StoneColor.Black)]
    [DataRow(StoneColor.White)]
    public void Advance_ManyOverdueTurns_FirstPlayerToReachLimitLoses(StoneColor first)
    {
        GameRuntimeState runtime = CreatePlaying(first);

        GameRuntimeState result = GameClock.Advance(runtime, now.Add(overdueInterval),
            TurnTimeSeconds);

        Assert.AreEqual(GameRulesEngine.GetOpponent(first), result.Board.Winner);
    }

    [TestMethod]
    public void Advance_ManyOverdueTurns_DoesNotCountAfterGameEnds()
    {
        GameRuntimeState runtime = CreatePlaying(StoneColor.Black);

        GameRuntimeState result = GameClock.Advance(runtime, now.Add(overdueInterval),
            TurnTimeSeconds);

        Assert.AreEqual(GameRuntimeState.MaximumExpiredTurnsPerPlayer - 1,
            result.WhiteExpiredTurns);
    }

    [TestMethod]
    public void Advance_CompletedGame_DoesNotChangeResult()
    {
        GameRuntimeState runtime = CreatePlaying(StoneColor.Black) with
        {
            Status = GameRuntimeState.Completed,
            Board = new GameState { Winner = StoneColor.White }
        };

        GameRuntimeState result = GameClock.Advance(runtime, now.Add(overdueInterval),
            TurnTimeSeconds);

        Assert.AreSame(runtime, result);
    }

    private static GameRuntimeState CreatePlaying(StoneColor color)
    {
        return new GameRuntimeState
        {
            Status = GameRuntimeState.Playing,
            DeadlineUtc = now.AddSeconds(TurnTimeSeconds),
            Board = new GameState { CurrentTurn = color }
        };
    }
}
