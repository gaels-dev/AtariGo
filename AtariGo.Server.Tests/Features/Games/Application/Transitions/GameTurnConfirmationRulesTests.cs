using AtariGo.GameLogic.Models;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Transitions;

namespace AtariGo.Server.Tests.Features.Games.Application.Transitions;

[TestClass]
[TestCategory("Unit")]
public sealed class GameTurnConfirmationRulesTests
{
    private const int TurnTimeSeconds = 30;
    private const long Version = 1;
    private static readonly DateTime now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void Begin_NewTurn_RecordsPendingVersion()
    {
        GameRuntimeState state = new GameRuntimeState { Status = GameRuntimeState.Playing };
        GameTurnConfirmationContext confirmation = new GameTurnConfirmationContext(
            Version, now, TurnTimeSeconds);

        GameRuntimeState result = GameTurnConfirmationRules.Begin(state, confirmation);

        Assert.AreEqual(Version, result.PendingTurnVersion);
    }

    [TestMethod]
    public void Acknowledge_CurrentPlayer_ResumesTurnDeadline()
    {
        GameTurnConfirmationContext confirmation = new GameTurnConfirmationContext(
            Version, now, TurnTimeSeconds);
        GameRuntimeState pending = GameTurnConfirmationRules.Begin(
            new GameRuntimeState { Status = GameRuntimeState.Playing }, confirmation);

        GameRuntimeState result = GameTurnConfirmationRules.Acknowledge(pending,
            StoneColor.Black, confirmation);

        Assert.AreEqual(now.AddSeconds(TurnTimeSeconds), result.DeadlineUtc);
    }

    [TestMethod]
    public void Expire_MissingAcknowledgement_StartsReconnectGrace()
    {
        GameRuntimeState pending = GameTurnConfirmationRules.Begin(
            new GameRuntimeState { Status = GameRuntimeState.Playing },
            new GameTurnConfirmationContext(Version, now, TurnTimeSeconds));

        GameRuntimeState result = GameTurnConfirmationRules.Expire(pending,
            now.AddSeconds(GameRuntimeState.TurnConfirmationSeconds));

        Assert.IsNotNull(result.BlackReconnectDeadlineUtc);
    }
}
