using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Games.Transitions;

namespace AtariGo.Server.Tests.Games;
[TestClass]
[TestCategory("Unit")]
public sealed class GameStateTransitionsTests
{
    [TestMethod]
    [DataRow("MatchesPlayingStatus")]
    [DataRow("MatchesPlayingDeadlineUtc")]
    [DataRow("MatchesWaitingStatus")]
    public void Start_WaitingGame_MatchesExpectedValues(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        DateTime now = new DateTime(2026, 11, 14, 12, 0, 0, DateTimeKind.Utc);
        GameRuntimeState waiting = new GameRuntimeState
        {
            DeadlineUtc = now.AddSeconds(120)
        };
        GameRuntimeState playing = GameStateTransitions.Start(waiting, now, 30);
        observations["MatchesPlayingStatus"] = (
            (object? )(GameRuntimeState.Playing),
            (object? )(playing.Status));
        observations["MatchesPlayingDeadlineUtc"] = (
            (object? )(now.AddSeconds(30)),
            (object? )(playing.DeadlineUtc));
        observations["MatchesWaitingStatus"] = (
            (object? )(GameRuntimeState.Waiting),
            (object? )(waiting.Status));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void Start_WaitingGame_KeepsPlayingBoard()
    {
        DateTime now = new DateTime(2026, 11, 14, 12, 0, 0, DateTimeKind.Utc);
        GameRuntimeState waiting = new GameRuntimeState
        {
            DeadlineUtc = now.AddSeconds(120)
        };
        GameRuntimeState playing = GameStateTransitions.Start(waiting, now, 30);
        _ = now.AddSeconds(30);
        Assert.AreSame(waiting.Board, playing.Board);
    }


    [TestMethod]
    [DataRow(GameRuntimeState.Playing)]
    [DataRow(GameRuntimeState.Completed)]
    [DataRow(GameRuntimeState.Cancelled)]
    public void Start_GameIsNotWaiting_KeepsResult(string status)
    {
        DateTime now = new DateTime(2026, 11, 14, 12, 0, 0, DateTimeKind.Utc);
        GameRuntimeState runtime = new GameRuntimeState
        {
            Status = status,
            DeadlineUtc = now.AddSeconds(10)
        };
        GameRuntimeState result = GameStateTransitions.Start(runtime, now, 30);
        Assert.AreSame(runtime, result);
        _ = now.AddSeconds(10);
    }


    [TestMethod]
    [DataRow(GameRuntimeState.Playing)]
    [DataRow(GameRuntimeState.Completed)]
    [DataRow(GameRuntimeState.Cancelled)]
    public void Start_GameIsNotWaiting_MatchesResultDeadlineUtc(string status)
    {
        DateTime now = new DateTime(2026, 11, 14, 12, 0, 0, DateTimeKind.Utc);
        GameRuntimeState runtime = new GameRuntimeState
        {
            Status = status,
            DeadlineUtc = now.AddSeconds(10)
        };
        GameRuntimeState result = GameStateTransitions.Start(runtime, now, 30);
        Assert.AreEqual(now.AddSeconds(10), result.DeadlineUtc);
    }
}