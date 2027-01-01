using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.GameLogic.Rules;
using AtariGo.Server.Data;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Persistence;
using AtariGo.Server.Features.Games.Application.Sessions;

namespace AtariGo.Server.Tests.Features.Games.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class GameCommandServiceUnitTests
{
    [TestMethod]
    public async Task ProcessAsync_InvalidActionId_RejectsWithoutDatabaseAsync()
    {
        using GameOperationGate operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        using GameSessionConnection connection = registry.Connect(new GameSessionDefinition
        {
            GameId = 1,
            CaptureGoal = 1,
            Player = new GameSessionParticipant("user:1", "Black",
                DatabaseValues.StoneColors.Black),
            Opponent = new GameSessionParticipant("user:2", "White",
                DatabaseValues.StoneColors.White)
        });
        using AtariGoDbContext context = new AtariGoDbContext(
            new DbContextOptionsBuilder<AtariGoDbContext>().Options);
        GameRulesEngine engine = new GameRulesEngine();
        GamePersistenceService store = new GamePersistenceService(context, TimeProvider.System,
            registry, new GameReplayService(engine), NullLogger<GamePersistenceService>.Instance);
        GameCommandService commands = new GameCommandService(store, new GameActionProcessor(engine),
            TimeProvider.System, registry);

        GameOperationResult result = await commands.ProcessAsync(connection,
            new GameActionCommand { ActionId = "invalid" }, () => true);

        Assert.AreEqual("InvalidAction", result.ActionResult?.Rejection);
    }
}
