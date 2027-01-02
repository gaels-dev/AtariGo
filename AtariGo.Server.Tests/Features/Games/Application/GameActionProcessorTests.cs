using AtariGo.GameLogic.Models;
using AtariGo.GameLogic.Rules;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Transitions;

namespace AtariGo.Server.Tests.Features.Games.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class GameActionProcessorTests
{
    private const int TurnTimeSeconds = 30;
    private const long CurrentVersion = 1;
    private static readonly DateTime now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void Apply_ValidMove_PreservesAccumulatedExpirations()
    {
        GameActionContext context = CreateContext();
        context.Runtime = context.Runtime with
        {
            BlackExpiredTurns = GameRuntimeState.MaximumExpiredTurnsPerPlayer - 1
        };
        var processor = new GameActionProcessor(new GameRulesEngine());

        processor.Apply(context);
        GameRuntimeState result = GameClock.Advance(context.Runtime,
            now.AddSeconds(TurnTimeSeconds * GameSessionRules.PlayerCount), TurnTimeSeconds);

        Assert.AreEqual(StoneColor.White, result.Board.Winner);
    }

    [TestMethod]
    public void Apply_ThirdExpiration_RejectsLateMove()
    {
        GameActionContext context = CreateContext();
        context.Runtime = context.Runtime with
        {
            BlackExpiredTurns = GameRuntimeState.MaximumExpiredTurnsPerPlayer - 1
        };
        context.Now = context.Runtime.DeadlineUtc;
        var processor = new GameActionProcessor(new GameRulesEngine());

        GameActionResult result = processor.Apply(context);

        Assert.AreEqual("Finished", result.Rejection);
    }

    [TestMethod]
    public void Apply_ValidMove_AcceptsAction()
    {
        GameActionContext context = CreateContext();
        GameActionProcessor processor = new GameActionProcessor(new GameRulesEngine());

        GameActionResult result = processor.Apply(context);

        Assert.IsTrue(result.IsAccepted);
    }

    [TestMethod]
    [DataRow("waiting", "Waiting")]
    [DataRow("completed", "Finished")]
    [DataRow("paused", "WaitingReconnect")]
    [DataRow("stale", "StaleVersion")]
    [DataRow("occupied", "Occupied")]
    [DataRow("deadline", "StaleVersion")]
    public void Apply_UnavailableMove_ReturnsRejection(string scenario, string expected)
    {
        GameActionContext context = CreateContext(scenario);
        GameActionProcessor processor = new GameActionProcessor(new GameRulesEngine());

        GameActionResult result = processor.Apply(context);

        Assert.AreEqual(expected, result.Rejection);
    }

    [TestMethod]
    public void Apply_Surrender_CompletesGame()
    {
        GameActionContext context = CreateContext();
        context = new GameActionContext
        {
            Game = context.Game, Player = context.Player, Runtime = context.Runtime, Now = now,
            Command = context.Command with { IsSurrender = true }
        };
        GameActionProcessor processor = new GameActionProcessor(new GameRulesEngine());

        processor.Apply(context);

        Assert.AreEqual(GameRuntimeState.Completed, context.Runtime.Status);
    }

    private static GameActionContext CreateContext(string scenario = "valid")
    {
        GameRuntimeState runtime = new GameRuntimeState
        {
            Status = GameRuntimeState.Playing, DeadlineUtc = now.AddSeconds(TurnTimeSeconds)
        };
        GameActionCommand command = new GameActionCommand
        {
            ActionId = Guid.NewGuid().ToString("N"), ExpectedVersion = CurrentVersion,
            Row = 0, Column = 1
        };
        switch (scenario)
        {
            case "waiting":
                runtime = runtime with { Status = GameRuntimeState.Waiting };
                break;
            case "completed":
                runtime = runtime with { Status = GameRuntimeState.Completed };
                break;
            case "paused":
                runtime = runtime with
                {
                    PausedTurnRemainingMilliseconds = (long)TimeSpan.FromSeconds(TurnTimeSeconds)
                        .TotalMilliseconds
                };
                break;
            case "stale":
                command = command with { ExpectedVersion = CurrentVersion + 1 };
                break;
            case "occupied":
                command = command with { Row = 4, Column = 4 };
                break;
        }
        return new GameActionContext
        {
            Game = new Game
            {
                StateVersion = CurrentVersion,
                GameConfiguration = new GameConfiguration { TurnTimeSeconds = TurnTimeSeconds }
            },
            Player = new GamePlayer { StoneColor = DatabaseValues.StoneColors.Black },
            Runtime = runtime, Command = command,
            Now = scenario == "deadline" ? runtime.DeadlineUtc : now
        };
    }
}
