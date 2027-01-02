using AtariGo.GameLogic.Models;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Transitions;

namespace AtariGo.Server.Tests.Features.Games.Application.Transitions;

[TestClass]
[TestCategory("Unit")]
public sealed class GameConnectionRulesTests
{
    private const int TurnTimeSeconds = 30;
    private static readonly DateTime start = new DateTime(2026, 1, 1, 12, 0, 0,
        DateTimeKind.Utc);

    [TestMethod]
    [DataRow(StoneColor.Black)]
    [DataRow(StoneColor.White)]
    public void Reconnect_ExistingExpirations_PreservesPlayersCounter(StoneColor color)
    {
        GameRuntimeState playing = CreatePlaying() with
        {
            BlackExpiredTurns = GameRuntimeState.MaximumExpiredTurnsPerPlayer - 1,
            WhiteExpiredTurns = GameRuntimeState.MaximumExpiredTurnsPerPlayer - 1
        };
        GameRuntimeState paused = GameConnectionRules.Disconnect(playing, color, start);

        GameRuntimeState result = GameConnectionRules.Reconnect(paused, color, start);
        int expired = color == StoneColor.Black
            ? result.BlackExpiredTurns : result.WhiteExpiredTurns;

        Assert.AreEqual(GameRuntimeState.MaximumExpiredTurnsPerPlayer - 1, expired);
    }

    [TestMethod]
    public void Reconnect_BeforeGraceExpires_PreservesExpectedRestoredDeadlineUtc()
    {
        GameRuntimeState playing = CreatePlaying();
        DateTime disconnectedAt = start.AddSeconds(18);
        GameRuntimeState paused = GameConnectionRules.Disconnect(playing,
            StoneColor.Black, disconnectedAt);
        DateTime returnedAt = disconnectedAt.AddSeconds(5);
        GameRuntimeState restored = GameConnectionRules.Reconnect(paused,
            StoneColor.Black, returnedAt);

        Assert.AreEqual(returnedAt.AddSeconds(12), restored.DeadlineUtc);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void
    Reconnect_DisconnectedOpponent_PreservesPausedTurnTime(bool confirmationPending)
    {
        const long PendingVersion = 1;
        GameRuntimeState playing = CreatePlaying() with
        {
            PendingTurnVersion = confirmationPending ? PendingVersion : null
        };
        GameRuntimeState whiteLeft = GameConnectionRules.Disconnect(playing,
            StoneColor.White, start);
        GameRuntimeState bothLeft = GameConnectionRules.Disconnect(whiteLeft,
            StoneColor.Black, start.AddSeconds(5));
        DateTime returnedAt = start.AddSeconds(28);
        DateTime? expectedConfirmation = confirmationPending ? returnedAt.AddSeconds(
            GameRuntimeState.TurnConfirmationSeconds) : null;
        GameRuntimeState restored = GameConnectionRules.Reconnect(bothLeft,
            StoneColor.Black, returnedAt);

        Assert.AreEqual(bothLeft.PausedTurnRemainingMilliseconds,
            restored.PausedTurnRemainingMilliseconds);
    }

    [TestMethod]
    public void Resolve_OnePlayerGraceExpires_ReturnsWhiteWinner()
    {
        GameRuntimeState paused = GameConnectionRules.Disconnect(CreatePlaying(),
            StoneColor.Black, start);
        GameRuntimeState ended = GameConnectionRules.Resolve(paused, start.AddMilliseconds(
            GameRuntimeState.ReconnectionGraceMilliseconds),
            new GameConnectionPresence(false, true));

        Assert.AreEqual(StoneColor.White, ended.Board.Winner);
    }

    [TestMethod]
    public void Resolve_BothGracePeriodsExpire_ReturnsCancelledBothExpiredStatus()
    {
        GameRuntimeState blackLeft = GameConnectionRules.Disconnect(CreatePlaying(),
            StoneColor.Black, start);
        GameRuntimeState bothLeft = GameConnectionRules.Disconnect(blackLeft,
            StoneColor.White, start.AddSeconds(5));
        GameRuntimeState blackExpired = GameConnectionRules.Resolve(bothLeft,
            start.AddMilliseconds(GameRuntimeState.ReconnectionGraceMilliseconds),
            new GameConnectionPresence(false, false));
        GameRuntimeState bothExpired = GameConnectionRules.Resolve(blackExpired,
            start.AddSeconds(35), new GameConnectionPresence(false, false));

        Assert.AreEqual(GameRuntimeState.Cancelled, bothExpired.Status);
    }

    [TestMethod]
    public void Disconnect_AfterReconnect_PreservesExpectedSecondBlackReconnectDeadlineUtc()
    {
        GameRuntimeState first = GameConnectionRules.Disconnect(CreatePlaying(),
            StoneColor.Black, start);
        GameRuntimeState returned = GameConnectionRules.Reconnect(first,
            StoneColor.Black, start.AddSeconds(20));
        GameRuntimeState second = GameConnectionRules.Disconnect(returned,
            StoneColor.Black, start.AddSeconds(22));

        Assert.AreEqual(start.AddSeconds(52), second.BlackReconnectDeadlineUtc);
    }

    private static GameRuntimeState CreatePlaying()
    {
        return new GameRuntimeState
        {
            Status = GameRuntimeState.Playing,
            DeadlineUtc = start.AddSeconds(TurnTimeSeconds)
        };
    }
}
