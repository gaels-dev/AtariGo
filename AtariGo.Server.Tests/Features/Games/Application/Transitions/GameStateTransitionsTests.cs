using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Transitions;

namespace AtariGo.Server.Tests.Features.Games.Application.Transitions;

[TestClass]
[TestCategory("Unit")]
public sealed class GameStateTransitionsTests
{

    [TestMethod]
    public void Start_WaitingGame_ReturnsPlayingPlayingStatus()
    {
        DateTime now = new DateTime(2026, 11, 14, 12, 0, 0, DateTimeKind.Utc);
        GameRuntimeState waiting = new GameRuntimeState
        {
            DeadlineUtc = now.AddSeconds(120)
        };
        GameRuntimeState playing = GameStateTransitions.Start(waiting, now, 30);

        Assert.AreEqual(GameRuntimeState.Playing, playing.Status);
    }

    [TestMethod]
    [DataRow(GameRuntimeState.Playing)]
    [DataRow(GameRuntimeState.Completed)]
    [DataRow(GameRuntimeState.Cancelled)]
    public void Start_GameIsNotWaiting_PreservesResultInstance(string status)
    {
        DateTime now = new DateTime(2026, 11, 14, 12, 0, 0, DateTimeKind.Utc);
        GameRuntimeState runtime = new GameRuntimeState
        {
            Status = status,
            DeadlineUtc = now.AddSeconds(10)
        };
        GameRuntimeState result = GameStateTransitions.Start(runtime, now, 30);

        Assert.AreSame(runtime, result);
    }
}
