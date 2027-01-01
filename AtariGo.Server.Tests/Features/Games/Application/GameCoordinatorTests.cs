using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.GameLogic.Models;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Features.Games.Application;

[TestClass]
[TestCategory("Integration")]
public sealed class GameCoordinatorTests
{
    private const int OperationTimeoutSeconds = 5;

    [TestMethod]
    public async Task
    AdvanceAsync_UnconfirmedTurn_ExpiresReconnectGraceAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        database.Time.Advance(TimeSpan.FromSeconds(GameRuntimeState.TurnConfirmationSeconds));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        database.Time.Advance(TimeSpan.FromMilliseconds(
            GameRuntimeState.ReconnectionGraceMilliseconds));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game finished = await database.ReadAsync();

        Assert.AreEqual("DisconnectionTimeout", finished.EndReason);
    }

    [TestMethod]
    public async Task AdvanceAsync_DisconnectedPlayerExpires_AwardsOpponentWinAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        await database.Coordinator.DisconnectAsync(black);
        database.Time.Advance(TimeSpan.FromMilliseconds(
            GameRuntimeState.ReconnectionGraceMilliseconds));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game game = await database.ReadAsync();

        Assert.AreEqual("Won", game.GamePlayers.Single(
            player => player.StoneColor == "White").Result);
    }

    [TestMethod]
    public async Task
    AdvanceAsync_BothPlayersExpire_CancelsGameAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        await database.Coordinator.DisconnectAsync(black);
        database.Time.Advance(TimeSpan.FromSeconds(5));
        await database.Coordinator.DisconnectAsync(white);
        database.Time.Advance(TimeSpan.FromSeconds(25));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        database.Time.Advance(TimeSpan.FromSeconds(5));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game cancelled = await database.ReadAsync();

        Assert.AreEqual("BothDisconnected", cancelled.EndReason);
    }

    [TestMethod]
    public async Task ProcessAsync_RepeatedAction_ReturnsOriginalResultAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        GameActionResult repeated = await ReadResultAsync(black);

        Assert.AreEqual(result, repeated);
    }

    [TestMethod]
    public async Task ConnectAsync_ReconnectedPlayer_RecoversBoardAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        await PlayAsync(database, black, new BoardPosition(0, 1));
        await database.Coordinator.DisconnectAsync(black);
        await database.Coordinator.DisconnectAsync(white);
        database.Time.Advance(TimeSpan.FromSeconds(5));
        GameSessionConnection restored = await database.ConnectAsync("White");
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(OperationTimeoutSeconds));
        GameSessionDelivery delivery = await restored.Events.ReadAsync(timeout.Token);

        Assert.AreEqual("Black", delivery.Snapshot!.Cells[1].Stone);
    }

    [TestMethod]
    public async Task ProcessAsync_Surrender_PersistsPlayerResultAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand command = new GameActionCommand
        {
            ActionId = Guid.NewGuid().ToString("N"),
            IsSurrender = true
        };
        await database.Coordinator.ProcessAsync(black, command, CancellationToken.None);
        Game progress = await database.ReadAsync();

        Assert.AreEqual("Surrendered", progress.GamePlayers.Single(
            player => player.StoneColor == "Black").Result);
    }

    [TestMethod]
    public async Task ProcessAsync_ConcurrentSameTurn_PersistsOneMoveAsync()
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database =
            await GameplayTestDatabase.CreateAsync(interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand first = await database.CreateMoveAsync(new BoardPosition(0, 0));
        GameActionCommand second = await database.CreateMoveAsync(new BoardPosition(0, 1));
        TaskCompletionSource entered = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        interceptor.LookupAsyncCallback = () => PauseLookupAsync(entered, release.Task);
        Task firstRequest = database.Coordinator.ProcessAsync(black, first, CancellationToken.None);
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(OperationTimeoutSeconds));
            Task secondRequest = database.Coordinator.ProcessAsync(black, second,
                CancellationToken.None);
            release.SetResult();
            await Task.WhenAll(firstRequest, secondRequest).WaitAsync(
                TimeSpan.FromSeconds(OperationTimeoutSeconds));
        }
        finally
        {
            release.TrySetResult();
        }

        using AtariGoDbContext context = database.CreateContext();

        Assert.AreEqual(1, await context.Moves.CountAsync());
    }

    [TestMethod]
    [DataRow(30)]
    [DataRow(31)]
    public async Task
    ProcessAsync_TurnExpiresDuringLookup_RejectsStaleMoveAsync(
        int elapsedSeconds)
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database =
            await GameplayTestDatabase.CreateAsync(interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        interceptor.LookupCallback = () => database.Time.Advance(TimeSpan.FromSeconds(
            elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);

        Assert.AreEqual("StaleVersion", result.Rejection);
    }

    private static async Task PauseLookupAsync(TaskCompletionSource entered, Task release)
    {
        entered.SetResult();
        await release.WaitAsync(TimeSpan.FromSeconds(OperationTimeoutSeconds));
    }

    private static async Task PlayAsync(GameplayTestDatabase database,
        GameSessionConnection connection, BoardPosition position)
    {
        await database.AcknowledgeTurnAsync(connection);
        GameActionCommand command = await database.CreateMoveAsync(position);
        await database.Coordinator.ProcessAsync(connection, command, CancellationToken.None);
    }

    private static async Task<GameActionResult> ReadResultAsync(GameSessionConnection connection)
    {
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(OperationTimeoutSeconds));
        while (true)
        {
            GameSessionDelivery delivery = await connection.Events.ReadAsync(timeout.Token);
            if (delivery.ActionResult is not null)
            {
                return delivery.ActionResult;
            }
        }
    }
}
