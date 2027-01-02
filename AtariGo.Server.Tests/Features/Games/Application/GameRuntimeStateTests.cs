using AtariGo.GameLogic.Models;
using AtariGo.Server.Features.Games.Application;

namespace AtariGo.Server.Tests.Features.Games.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class GameRuntimeStateTests
{
    [TestMethod]
    [DataRow(StoneColor.Black)]
    [DataRow(StoneColor.White)]
    public void CreateInitial_NewGame_StartsWithoutExpiredTurns(StoneColor color)
    {
        DateTime now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        GameRuntimeState state = GameRuntimeState.CreateInitial(1, now);
        int expired = color == StoneColor.Black ? state.BlackExpiredTurns : state.WhiteExpiredTurns;

        Assert.AreEqual(0, expired);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    [DataRow(5)]
    public void CreateInitial_CaptureGoal_PreservesExpectedCaptureGoal(int captureGoal)
    {
        DateTime now = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        GameRuntimeState state = GameRuntimeState.CreateInitial(captureGoal, now);

        Assert.AreEqual(captureGoal, state.Board.CaptureGoal);
    }

    [TestMethod]
    [DataRow(1)]
    public void CreateInitial_CaptureGoal_ReturnsWaitingStateStatus(int captureGoal)
    {
        DateTime now = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        GameRuntimeState state = GameRuntimeState.CreateInitial(captureGoal, now);

        Assert.AreEqual(GameRuntimeState.Waiting, state.Status);
    }

    [TestMethod]
    public void CreateInitial_NewGame_SchedulesConnectionDeadline()
    {
        DateTime now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        GameRuntimeState state = GameRuntimeState.CreateInitial(1, now);

        Assert.AreEqual(now.AddSeconds(GameRuntimeState.ConnectionGraceSeconds), state.DeadlineUtc);
    }
}
