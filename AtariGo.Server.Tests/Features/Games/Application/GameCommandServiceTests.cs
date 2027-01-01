using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.GameLogic.Models;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Application;

[TestClass]
[TestCategory("Integration")]
public sealed class GameCommandServiceTests
{

    [TestMethod]
    public async Task ProcessAsync_ValidMove_HasOneMovesCountAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands =
            scope.ServiceProvider.GetRequiredService<GameCommandService>();
        await commands.ProcessAsync(black, move, () => true);
        using AtariGoDbContext context = database.CreateContext();

        Assert.AreEqual(1, await context.Moves.CountAsync());
    }

    [TestMethod]
    public async Task
    ProcessAsync_ActionIdReusedForDifferentMove_ReturnsActionConflictRejectionAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands =
            scope.ServiceProvider.GetRequiredService<GameCommandService>();
        GameOperationResult result = await commands.ProcessAsync(black,
            move with { Column = 2 }, () => true);

        Assert.AreEqual("ActionConflict", result.ActionResult?.Rejection);
    }

    [TestMethod]
    public async Task ProcessAsync_FailedWrite_PreservesVersionAsync()
    {
        GameWriteFailureInterceptor interceptor = new GameWriteFailureInterceptor();
        await using GameplayTestDatabase database =
            await GameplayTestDatabase.CreateAsync(interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        Game before = await database.ReadAsync();
        interceptor.FailMoveWrite = true;
        await TestExceptionCapture.CaptureAsync<DbUpdateException>(
            () => database.Coordinator.ProcessAsync(black, move, CancellationToken.None));
        Game after = await database.ReadAsync();

        Assert.AreEqual(before.StateVersion, after.StateVersion);
    }

    [TestMethod]
    public async Task ProcessAsync_FailedWrite_CanRetryWithoutDuplicatingMoveAsync()
    {
        GameWriteFailureInterceptor interceptor = new GameWriteFailureInterceptor();
        await using GameplayTestDatabase database =
            await GameplayTestDatabase.CreateAsync(interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        interceptor.FailMoveWrite = true;
        await TestExceptionCapture.CaptureAsync<DbUpdateException>(
            () => database.Coordinator.ProcessAsync(black, move, CancellationToken.None));
        using AtariGoDbContext context = database.CreateContext();
        interceptor.FailMoveWrite = false;
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);

        Assert.AreEqual(1, await context.Moves.CountAsync());
    }
}
