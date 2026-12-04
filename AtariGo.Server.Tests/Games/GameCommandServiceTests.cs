using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using AtariGo.GameLogic.Models;
using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Games.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Games;
[TestClass]
[TestCategory("Integration")]
public sealed class GameCommandServiceTests
{
    [TestMethod]
    [DataRow("MatchesResultProgressStatus")]
    [DataRow("MatchesResultProgressDeadlineUtc")]
    [DataRow("MatchesResultVersion")]
    public async Task AdvanceAsync_WaitingWithOnePlayer_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await database.ConnectAsync("Black");
        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands = scope.ServiceProvider.GetRequiredService<GameCommandService>(
            );
        GameOperationContext operation = await commands.LoadAsync(
            database.GameId,
            CancellationToken.None);
        GameOperationResult result = await commands.AdvanceAsync(operation, () => false);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultProgressStatus" => (
                (object? )(GameRuntimeState.Waiting),
                (object? )(result.Progress!.Status)),
            "MatchesResultProgressDeadlineUtc" => (
                (object? )(operation.Progress.DeadlineUtc),
                (object? )(result.Progress!.DeadlineUtc)),
            "MatchesResultVersion" => ((object? )(operation.Version), (object? )(result.Version)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesResultProgressStatus")]
    [DataRow("MatchesResultProgressEndReason")]
    [DataRow("MatchesResultVersion")]
    public async Task AdvanceAsync_GraceExpired_MatchesExpectedValuesAsync(string observationName)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await database.ConnectAsync("Black");
        database.Time.Advance(TimeSpan.FromSeconds(GameRuntimeState.ConnectionGraceSeconds));
        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands = scope.ServiceProvider.GetRequiredService<GameCommandService>(
            );
        GameOperationContext operation = await commands.LoadAsync(
            database.GameId,
            CancellationToken.None);
        GameOperationResult result = await commands.AdvanceAsync(operation, () => true);
        Game progress = await database.ReadAsync();
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultProgressStatus" => (
                (object? )(GameRuntimeState.Cancelled),
                (object? )(result.Progress!.Status)),
            "MatchesResultProgressEndReason" => (
                (object? )("ConnectionTimeout"),
                (object? )(result.Progress!.EndReason)),
            "MatchesResultVersion" => (
                (object? )(progress.StateVersion),
                (object? )(result.Version)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task AdvanceAsync_GraceExpired_HasProgressFinishedAtAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await database.ConnectAsync("Black");
        database.Time.Advance(TimeSpan.FromSeconds(GameRuntimeState.ConnectionGraceSeconds));
        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands = scope.ServiceProvider.GetRequiredService<GameCommandService>(
            );
        GameOperationContext operation = await commands.LoadAsync(
            database.GameId,
            CancellationToken.None);
        GameOperationResult result = await commands.AdvanceAsync(operation, () => true);
        Game progress = await database.ReadAsync();
        Assert.IsNotNull(progress.FinishedAt);
    }


    [TestMethod]
    public async Task ProcessAsync_RepeatedAction_AcceptsConnectionReadAfterLookupAsync()
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        bool lookupCompleted = false;
        bool connectionReadAfterLookup = false;
        interceptor.LookupCallback = () => lookupCompleted = true;
        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands = scope.ServiceProvider.GetRequiredService<GameCommandService>(
            );
        GameOperationResult result = await commands.ProcessAsync(
            black,
            move,
            () => connectionReadAfterLookup = lookupCompleted);
        Assert.IsTrue(connectionReadAfterLookup);
    }


    [TestMethod]
    public async Task ProcessAsync_RepeatedAction_MatchesResultActionResultRejectionAsync()
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        bool lookupCompleted = false;
        bool connectionReadAfterLookup = false;
        interceptor.LookupCallback = () => lookupCompleted = true;
        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands = scope.ServiceProvider.GetRequiredService<GameCommandService>(
            );
        GameOperationResult result = await commands.ProcessAsync(
            black,
            move,
            () => connectionReadAfterLookup = lookupCompleted);
        Assert.AreEqual("Waiting", result.ActionResult!.Rejection);
    }


    [TestMethod]
    public async Task ProcessAsync_ValidMove_HasDrainEventsDeliverySnapshotAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        {
            while (black.Events.TryRead(out GameSessionDelivery? drainEventsDelivery))
            {
                Assert.IsNotNull(drainEventsDelivery.Snapshot);
            }
        }

        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands = scope.ServiceProvider.GetRequiredService<GameCommandService>(
            );
        GameOperationResult result = await commands.ProcessAsync(black, move, () => true);
        Game progress = await database.ReadAsync();
        _ = black.Events.TryRead(out _);
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
    }


    [TestMethod]
    public async Task ProcessAsync_ValidMove_AcceptsResultActionResultIsAcceptedAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        {
            while (black.Events.TryRead(out GameSessionDelivery? drainEventsDelivery))
            {
            }
        }

        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands = scope.ServiceProvider.GetRequiredService<GameCommandService>(
            );
        GameOperationResult result = await commands.ProcessAsync(black, move, () => true);
        Game progress = await database.ReadAsync();
        Assert.IsTrue(result.ActionResult!.IsAccepted);
        _ = black.Events.TryRead(out _);
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
    }


    [TestMethod]
    [DataRow("MatchesResultVersion")]
    [DataRow("MatchesResultProgressBoardBoard")]
    [DataRow("MatchesContextMovesCountAsync")]
    public async Task ProcessAsync_ValidMove_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        {
            while (black.Events.TryRead(out GameSessionDelivery? drainEventsDelivery))
            {
            }
        }

        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands = scope.ServiceProvider.GetRequiredService<GameCommandService>(
            );
        GameOperationResult result = await commands.ProcessAsync(black, move, () => true);
        Game progress = await database.ReadAsync();
        observations["MatchesResultVersion"] = (
            (object? )(progress.StateVersion),
            (object? )(result.Version));
        observations["MatchesResultProgressBoardBoard"] = (
            (object? )(StoneColor.Black),
            (object? )(result.Progress!.Board.Board[1]));
        _ = black.Events.TryRead(out _);
        using AtariGoDbContext context = database.CreateContext();
        observations["MatchesContextMovesCountAsync"] = (
            (object? )(1),
            (object? )(await context.Moves.CountAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ProcessAsync_ValidMove_RejectsBlackEventsTryReadOutAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        {
            while (black.Events.TryRead(out GameSessionDelivery? drainEventsDelivery))
            {
            }
        }

        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands = scope.ServiceProvider.GetRequiredService<GameCommandService>(
            );
        GameOperationResult result = await commands.ProcessAsync(black, move, () => true);
        Game progress = await database.ReadAsync();
        Assert.IsFalse(black.Events.TryRead(out _));
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
    }


    [TestMethod]
    public async Task
        ProcessAsync_ActionIdReusedForDifferentMove_RejectsResultActionResultIsAcceptedAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands = scope.ServiceProvider.GetRequiredService<GameCommandService>(
            );
        GameOperationResult result = await commands.ProcessAsync(
            black,
            move with { Column = 2 },
            () => true);
        Assert.IsFalse(result.ActionResult!.IsAccepted);
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
        _ = await context.GameEvents.CountAsync(entry => entry.EventType == "Move");
    }


    [TestMethod]
    [DataRow("MatchesResultActionResultRejection")]
    [DataRow("MatchesContextMovesCountAsync")]
    [DataRow("MatchesEntryEntryEventTypeMove")]
    public async Task ProcessAsync_ActionIdReusedForDifferentMove_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands = scope.ServiceProvider.GetRequiredService<GameCommandService>(
            );
        GameOperationResult result = await commands.ProcessAsync(
            black,
            move with { Column = 2 },
            () => true);
        observations["MatchesResultActionResultRejection"] = (
            (object? )("ActionConflict"),
            (object? )(result.ActionResult!.Rejection));
        using AtariGoDbContext context = database.CreateContext();
        observations["MatchesContextMovesCountAsync"] = (
            (object? )(1),
            (object? )(await context.Moves.CountAsync()));
        observations["MatchesEntryEntryEventTypeMove"] = (
            (object? )(0),
            (object? )(await context.GameEvents.CountAsync(entry => entry.EventType == "Move")));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesResultActionResultRejection")]
    [DataRow("MatchesContextMovesCountAsync")]
    public async Task ProcessAsync_InvalidActionId_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand move = new GameActionCommand
        {
            ActionId = "invalid"
        };
        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands = scope.ServiceProvider.GetRequiredService<GameCommandService>(
            );
        GameOperationResult result = await commands.ProcessAsync(black, move, () => false);
        observations["MatchesResultActionResultRejection"] = (
            (object? )("InvalidAction"),
            (object? )(result.ActionResult!.Rejection));
        using AtariGoDbContext context = database.CreateContext();
        observations["MatchesContextMovesCountAsync"] = (
            (object? )(0),
            (object? )(await context.Moves.CountAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ProcessAsync_InvalidActionId_OmitsResultProgressAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand move = new GameActionCommand
        {
            ActionId = "invalid"
        };
        using IServiceScope scope = database.Services.CreateScope();
        GameCommandService commands = scope.ServiceProvider.GetRequiredService<GameCommandService>(
            );
        GameOperationResult result = await commands.ProcessAsync(black, move, () => false);
        Assert.IsNull(result.Progress);
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
    }


    [TestMethod]
    [DataRow("HasDrainEventsDeliverySnapshot")]
    [DataRow("HasDrainEventsDeliverySnapshot2")]
    public async Task ProcessAsync_MoveWriteFails_ProvidesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, List<object?>>
        {
            ["HasDrainEventsDeliverySnapshot"] = new List<object?>(),
            ["HasDrainEventsDeliverySnapshot2"] = new List<object?>()
        };
        GameWriteFailureInterceptor interceptor = new GameWriteFailureInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        {
            while (black.Events.TryRead(out GameSessionDelivery? drainEventsDelivery))
            {
                observations["HasDrainEventsDeliverySnapshot"].Add(drainEventsDelivery.Snapshot);
            }
        }

        {
            while (white.Events.TryRead(out GameSessionDelivery? drainEventsDelivery))
            {
                observations["HasDrainEventsDeliverySnapshot2"].Add(drainEventsDelivery.Snapshot);
            }
        }

        interceptor.FailMoveWrite = true;
        await ExceptionRecorder.RecordAsync<DbUpdateException>(
            () => database.Coordinator.ProcessAsync(black, move, CancellationToken.None));
        Game after = await database.ReadAsync();
        _ = (await database.ReadProgressAsync()).Board.Board;
        _ = black.Events.TryRead(out _);
        _ = white.Events.TryRead(out _);
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
        interceptor.FailMoveWrite = false;
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        _ = await context.Moves.CountAsync();
        _ = (await database.ReadProgressAsync()).Board.Board[1];
        List<object?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value is not null));
    }


    [TestMethod]
    public async Task ProcessAsync_MoveWriteFails_ThrowsAsyncBlackMoveCancellationTokenNoneAsync()
    {
        GameWriteFailureInterceptor interceptor = new GameWriteFailureInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        {
            while (black.Events.TryRead(out GameSessionDelivery? drainEventsDelivery))
            {
            }
        }

        {
            while (white.Events.TryRead(out GameSessionDelivery? drainEventsDelivery))
            {
            }
        }

        interceptor.FailMoveWrite = true;
        await Assert.ThrowsAsync<DbUpdateException>(
            () => database.Coordinator.ProcessAsync(black, move, CancellationToken.None));
        Game after = await database.ReadAsync();
        _ = (await database.ReadProgressAsync()).Board.Board;
        _ = black.Events.TryRead(out _);
        _ = white.Events.TryRead(out _);
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
        interceptor.FailMoveWrite = false;
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        _ = await context.Moves.CountAsync();
        _ = (await database.ReadProgressAsync()).Board.Board[1];
    }


    [TestMethod]
    [DataRow("MatchesAfterStateVersion")]
    [DataRow("MatchesContextMovesCountAsync")]
    [DataRow("MatchesContextMovesCountAsync2")]
    [DataRow("MatchesDatabaseReadProgressAsyncBoardBoard")]
    public async Task ProcessAsync_MoveWriteFails_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        GameWriteFailureInterceptor interceptor = new GameWriteFailureInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        {
            while (black.Events.TryRead(out GameSessionDelivery? drainEventsDelivery))
            {
            }
        }

        {
            while (white.Events.TryRead(out GameSessionDelivery? drainEventsDelivery))
            {
            }
        }

        interceptor.FailMoveWrite = true;
        await ExceptionRecorder.RecordAsync<DbUpdateException>(
            () => database.Coordinator.ProcessAsync(black, move, CancellationToken.None));
        Game after = await database.ReadAsync();
        observations["MatchesAfterStateVersion"] = (
            (object? )(before.StateVersion),
            (object? )(after.StateVersion));
        _ = (await database.ReadProgressAsync()).Board.Board;
        _ = black.Events.TryRead(out _);
        _ = white.Events.TryRead(out _);
        using AtariGoDbContext context = database.CreateContext();
        observations["MatchesContextMovesCountAsync"] = (
            (object? )(0),
            (object? )(await context.Moves.CountAsync()));
        interceptor.FailMoveWrite = false;
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        observations["MatchesContextMovesCountAsync2"] = (
            (object? )(1),
            (object? )(await context.Moves.CountAsync()));
        observations["MatchesDatabaseReadProgressAsyncBoardBoard"] = (
            (object? )(StoneColor.Black),
            (object? )((await database.ReadProgressAsync()).Board.Board[1]));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ProcessAsync_MoveWriteFails_MatchesDatabaseReadProgressAsyncBoardBoard4Async()
    {
        GameWriteFailureInterceptor interceptor = new GameWriteFailureInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        {
            while (black.Events.TryRead(out GameSessionDelivery? drainEventsDelivery))
            {
            }
        }

        {
            while (white.Events.TryRead(out GameSessionDelivery? drainEventsDelivery))
            {
            }
        }

        interceptor.FailMoveWrite = true;
        await ExceptionRecorder.RecordAsync<DbUpdateException>(
            () => database.Coordinator.ProcessAsync(black, move, CancellationToken.None));
        Game after = await database.ReadAsync();
        CollectionAssert.AreEqual(previousBoard, (await database.ReadProgressAsync()).Board.Board);
        _ = black.Events.TryRead(out _);
        _ = white.Events.TryRead(out _);
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
        interceptor.FailMoveWrite = false;
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        _ = await context.Moves.CountAsync();
        _ = (await database.ReadProgressAsync()).Board.Board[1];
    }


    [TestMethod]
    [DataRow("RejectsBlackEventsTryReadOut")]
    [DataRow("RejectsWhiteEventsTryReadOut")]
    public async Task ProcessAsync_MoveWriteFails_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        GameWriteFailureInterceptor interceptor = new GameWriteFailureInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        {
            while (black.Events.TryRead(out GameSessionDelivery? drainEventsDelivery))
            {
            }
        }

        {
            while (white.Events.TryRead(out GameSessionDelivery? drainEventsDelivery))
            {
            }
        }

        interceptor.FailMoveWrite = true;
        await ExceptionRecorder.RecordAsync<DbUpdateException>(
            () => database.Coordinator.ProcessAsync(black, move, CancellationToken.None));
        Game after = await database.ReadAsync();
        _ = (await database.ReadProgressAsync()).Board.Board;
        observations["RejectsBlackEventsTryReadOut"] = black.Events.TryRead(out _);
        observations["RejectsWhiteEventsTryReadOut"] = white.Events.TryRead(out _);
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
        interceptor.FailMoveWrite = false;
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        _ = await context.Moves.CountAsync();
        _ = (await database.ReadProgressAsync()).Board.Board[1];
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }
}