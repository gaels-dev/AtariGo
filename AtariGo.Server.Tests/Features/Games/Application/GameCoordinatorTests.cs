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

    [TestMethod]
    public async Task ProcessAsync_RepeatedInitialCellAttempts_RejectsEarlyResultIsAcceptedAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        (int Row, int Column)[] positions =
        {
            (3, 4),
            (3, 5),
            (4, 4),
            (4, 5)
        };
        Task<GameActionResult[]> responses = ReadActionResultsAsync(black, 100);
        List<Task> attempts = new List<Task>();
        for (int attempt = 0; attempt < 100; attempt++)
        {
            (int row, int column) = positions[attempt % positions.Length];
            GameActionCommand command = new GameActionCommand
            {
                ActionId = Guid.NewGuid().ToString("N"),
                ExpectedVersion = before.StateVersion,
                Row = row,
                Column = column
            };
            attempts.Add(
                Task.Run(
                    () => database.Coordinator.ProcessAsync(
                        black,
                        command,
                        CancellationToken.None)));
        }

        await Task.WhenAll(attempts);
        GameActionResult[] results = await responses;

        Assert.IsFalse(earlyResult.IsAccepted);
    }

    [TestMethod]
    public async Task
    ProcessAsync_RepeatedInitialCellAttempts_ReturnsWaitingEarlyResultRejectionAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        (int Row, int Column)[] positions =
        {
            (3, 4),
            (3, 5),
            (4, 4),
            (4, 5)
        };
        Task<GameActionResult[]> responses = ReadActionResultsAsync(black, 100);
        List<Task> attempts = new List<Task>();
        for (int attempt = 0; attempt < 100; attempt++)
        {
            (int row, int column) = positions[attempt % positions.Length];
            GameActionCommand command = new GameActionCommand
            {
                ActionId = Guid.NewGuid().ToString("N"),
                ExpectedVersion = before.StateVersion,
                Row = row,
                Column = column
            };
            attempts.Add(
                Task.Run(
                    () => database.Coordinator.ProcessAsync(
                        black,
                        command,
                        CancellationToken.None)));
        }

        await Task.WhenAll(attempts);
        GameActionResult[] results = await responses;

        Assert.AreEqual("Waiting", earlyResult.Rejection);
    }

    [TestMethod]
    public async Task
    ProcessAsync_RepeatedInitialCellAttempts_OmitsResultResultIsAcceptedFromResultsAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        (int Row, int Column)[] positions =
        {
            (3, 4),
            (3, 5),
            (4, 4),
            (4, 5)
        };
        Task<GameActionResult[]> responses = ReadActionResultsAsync(black, 100);
        List<Task> attempts = new List<Task>();
        for (int attempt = 0; attempt < 100; attempt++)
        {
            (int row, int column) = positions[attempt % positions.Length];
            GameActionCommand command = new GameActionCommand
            {
                ActionId = Guid.NewGuid().ToString("N"),
                ExpectedVersion = before.StateVersion,
                Row = row,
                Column = column
            };
            attempts.Add(
                Task.Run(
                    () => database.Coordinator.ProcessAsync(
                        black,
                        command,
                        CancellationToken.None)));
        }

        await Task.WhenAll(attempts);
        GameActionResult[] results = await responses;

        Assert.DoesNotContain(result => result.IsAccepted, results);
    }

    [TestMethod]
    public async Task ProcessAsync_RepeatedInitialCellAttempts_PreservesResultsSequenceAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        (int Row, int Column)[] positions =
        {
            (3, 4),
            (3, 5),
            (4, 4),
            (4, 5)
        };
        Task<GameActionResult[]> responses = ReadActionResultsAsync(black, 100);
        List<Task> attempts = new List<Task>();
        for (int attempt = 0; attempt < 100; attempt++)
        {
            (int row, int column) = positions[attempt % positions.Length];
            GameActionCommand command = new GameActionCommand
            {
                ActionId = Guid.NewGuid().ToString("N"),
                ExpectedVersion = before.StateVersion,
                Row = row,
                Column = column
            };
            attempts.Add(
                Task.Run(
                    () => database.Coordinator.ProcessAsync(
                        black,
                        command,
                        CancellationToken.None)));
        }

        await Task.WhenAll(attempts);
        GameActionResult[] results = await responses;

        Assert.AreSequenceEqual(
            Enumerable.Repeat("Occupied", results.Length),
            results.Select(result => result.Rejection));
    }

    [TestMethod]
    public async Task
    ProcessAsync_RepeatedInitialCellAttempts_PreservesAfterBoardBoardSequenceAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        (int Row, int Column)[] positions =
        {
            (3, 4),
            (3, 5),
            (4, 4),
            (4, 5)
        };
        Task<GameActionResult[]> responses = ReadActionResultsAsync(black, 100);
        List<Task> attempts = new List<Task>();
        for (int attempt = 0; attempt < 100; attempt++)
        {
            (int row, int column) = positions[attempt % positions.Length];
            GameActionCommand command = new GameActionCommand
            {
                ActionId = Guid.NewGuid().ToString("N"),
                ExpectedVersion = before.StateVersion,
                Row = row,
                Column = column
            };
            attempts.Add(
                Task.Run(
                    () => database.Coordinator.ProcessAsync(
                        black,
                        command,
                        CancellationToken.None)));
        }

        await Task.WhenAll(attempts);
        GameActionResult[] results = await responses;
        Enumerable.Repeat("Occupied", results.Length);
        results.Select(result => result.Rejection);
        GameRuntimeState after = await database.ReadProgressAsync();

        Assert.AreSequenceEqual(previousBoard, after.Board.Board);
    }

    [TestMethod]
    public async Task
    ProcessAsync_RepeatedInitialCellAttempts_PreservesExpectedAfterBoardTurnNumberAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        (int Row, int Column)[] positions =
        {
            (3, 4),
            (3, 5),
            (4, 4),
            (4, 5)
        };
        Task<GameActionResult[]> responses = ReadActionResultsAsync(black, 100);
        List<Task> attempts = new List<Task>();
        for (int attempt = 0; attempt < 100; attempt++)
        {
            (int row, int column) = positions[attempt % positions.Length];
            GameActionCommand command = new GameActionCommand
            {
                ActionId = Guid.NewGuid().ToString("N"),
                ExpectedVersion = before.StateVersion,
                Row = row,
                Column = column
            };
            attempts.Add(
                Task.Run(
                    () => database.Coordinator.ProcessAsync(
                        black,
                        command,
                        CancellationToken.None)));
        }

        await Task.WhenAll(attempts);
        GameActionResult[] results = await responses;
        Enumerable.Repeat("Occupied", results.Length);
        results.Select(result => result.Rejection);
        GameRuntimeState after = await database.ReadProgressAsync();

        Assert.AreEqual(1, after.Board.TurnNumber);
    }

    [TestMethod]
    public async Task
    ProcessAsync_RepeatedInitialCellAttempts_PreservesExpectedAfterBoardBlackCapturesAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        (int Row, int Column)[] positions =
        {
            (3, 4),
            (3, 5),
            (4, 4),
            (4, 5)
        };
        Task<GameActionResult[]> responses = ReadActionResultsAsync(black, 100);
        List<Task> attempts = new List<Task>();
        for (int attempt = 0; attempt < 100; attempt++)
        {
            (int row, int column) = positions[attempt % positions.Length];
            GameActionCommand command = new GameActionCommand
            {
                ActionId = Guid.NewGuid().ToString("N"),
                ExpectedVersion = before.StateVersion,
                Row = row,
                Column = column
            };
            attempts.Add(
                Task.Run(
                    () => database.Coordinator.ProcessAsync(
                        black,
                        command,
                        CancellationToken.None)));
        }

        await Task.WhenAll(attempts);
        GameActionResult[] results = await responses;
        Enumerable.Repeat("Occupied", results.Length);
        results.Select(result => result.Rejection);
        GameRuntimeState after = await database.ReadProgressAsync();

        Assert.AreEqual(0, after.Board.BlackCaptures);
    }

    [TestMethod]
    public async Task
    ProcessAsync_RepeatedInitialCellAttempts_PreservesExpectedAfterBoardWhiteCapturesAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        (int Row, int Column)[] positions =
        {
            (3, 4),
            (3, 5),
            (4, 4),
            (4, 5)
        };
        Task<GameActionResult[]> responses = ReadActionResultsAsync(black, 100);
        List<Task> attempts = new List<Task>();
        for (int attempt = 0; attempt < 100; attempt++)
        {
            (int row, int column) = positions[attempt % positions.Length];
            GameActionCommand command = new GameActionCommand
            {
                ActionId = Guid.NewGuid().ToString("N"),
                ExpectedVersion = before.StateVersion,
                Row = row,
                Column = column
            };
            attempts.Add(
                Task.Run(
                    () => database.Coordinator.ProcessAsync(
                        black,
                        command,
                        CancellationToken.None)));
        }

        await Task.WhenAll(attempts);
        GameActionResult[] results = await responses;
        Enumerable.Repeat("Occupied", results.Length);
        results.Select(result => result.Rejection);
        GameRuntimeState after = await database.ReadProgressAsync();

        Assert.AreEqual(0, after.Board.WhiteCaptures);
    }

    [TestMethod]
    public async Task
    ProcessAsync_RepeatedInitialCellAttempts_PreservesExpectedContextMovesCountAsyncAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        (int Row, int Column)[] positions =
        {
            (3, 4),
            (3, 5),
            (4, 4),
            (4, 5)
        };
        Task<GameActionResult[]> responses = ReadActionResultsAsync(black, 100);
        List<Task> attempts = new List<Task>();
        for (int attempt = 0; attempt < 100; attempt++)
        {
            (int row, int column) = positions[attempt % positions.Length];
            GameActionCommand command = new GameActionCommand
            {
                ActionId = Guid.NewGuid().ToString("N"),
                ExpectedVersion = before.StateVersion,
                Row = row,
                Column = column
            };
            attempts.Add(
                Task.Run(
                    () => database.Coordinator.ProcessAsync(
                        black,
                        command,
                        CancellationToken.None)));
        }

        await Task.WhenAll(attempts);
        GameActionResult[] results = await responses;
        Enumerable.Repeat("Occupied", results.Length);
        results.Select(result => result.Rejection);
        GameRuntimeState after = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();

        Assert.AreEqual(0, await context.Moves.CountAsync());
    }

    [TestMethod]
    public async Task ProcessAsync_RepeatedInitialCellAttempts_ConfirmsAcceptedIsAcceptedAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        (int Row, int Column)[] positions =
        {
            (3, 4),
            (3, 5),
            (4, 4),
            (4, 5)
        };
        Task<GameActionResult[]> responses = ReadActionResultsAsync(black, 100);
        List<Task> attempts = new List<Task>();
        for (int attempt = 0; attempt < 100; attempt++)
        {
            (int row, int column) = positions[attempt % positions.Length];
            GameActionCommand command = new GameActionCommand
            {
                ActionId = Guid.NewGuid().ToString("N"),
                ExpectedVersion = before.StateVersion,
                Row = row,
                Column = column
            };
            attempts.Add(
                Task.Run(
                    () => database.Coordinator.ProcessAsync(
                        black,
                        command,
                        CancellationToken.None)));
        }

        await Task.WhenAll(attempts);
        GameActionResult[] results = await responses;
        Enumerable.Repeat("Occupied", results.Length);
        results.Select(result => result.Rejection);
        GameRuntimeState after = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        GameActionCommand legal = await database.CreateMoveAsync(new BoardPosition(0, 0));
        await database.Coordinator.ProcessAsync(black, legal, CancellationToken.None);
        GameActionResult accepted = await ReadResultAsync(black);

        Assert.IsTrue(accepted.IsAccepted);
    }

    [TestMethod]
    public async Task
    Process_RepeatedInitialCellAttempts_PreservesExpectedContextMovesCountAsyncAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        (int Row, int Column)[] positions =
        {
            (3, 4),
            (3, 5),
            (4, 4),
            (4, 5)
        };
        Task<GameActionResult[]> responses = ReadActionResultsAsync(black, 100);
        List<Task> attempts = new List<Task>();
        for (int attempt = 0; attempt < 100; attempt++)
        {
            (int row, int column) = positions[attempt % positions.Length];
            GameActionCommand command = new GameActionCommand
            {
                ActionId = Guid.NewGuid().ToString("N"),
                ExpectedVersion = before.StateVersion,
                Row = row,
                Column = column
            };
            attempts.Add(
                Task.Run(
                    () => database.Coordinator.ProcessAsync(
                        black,
                        command,
                        CancellationToken.None)));
        }

        await Task.WhenAll(attempts);
        GameActionResult[] results = await responses;
        Enumerable.Repeat("Occupied", results.Length);
        results.Select(result => result.Rejection);
        GameRuntimeState after = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        GameActionCommand legal = await database.CreateMoveAsync(new BoardPosition(0, 0));
        await database.Coordinator.ProcessAsync(black, legal, CancellationToken.None);
        GameActionResult accepted = await ReadResultAsync(black);

        Assert.AreEqual(1, await context.Moves.CountAsync());
    }

    [TestMethod]
    public async Task ProcessAsync_NewTurn_WaitsForOpponentAcknowledgementBeforeClockStartsAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        // Act
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        Game pendingGame = await database.ReadAsync();
        GameRuntimeState pending = database.Registry.GetProgress(database.GameId,
            pendingGame.StateVersion)!;
        database.Time.Advance(TimeSpan.FromSeconds(2));
        await database.AcknowledgeTurnAsync(white);
        Game resumedGame = await database.ReadAsync();
        GameRuntimeState resumed = database.Registry.GetProgress(database.GameId,
            resumedGame.StateVersion)!;
        // Assert
        Assert.AreEqual(pendingGame.StateVersion, pending.PendingTurnVersion);
        Assert.AreEqual(30000, pending.PausedTurnRemainingMilliseconds);
        Assert.AreEqual(database.Time.GetUtcNow().UtcDateTime.AddSeconds(1),
            pending.TurnConfirmationDeadlineUtc);
        Assert.IsNull(resumed.PendingTurnVersion);
        Assert.IsNull(resumed.PausedTurnRemainingMilliseconds);
        Assert.AreEqual(database.Time.GetUtcNow().UtcDateTime.AddSeconds(30),
            resumed.DeadlineUtc);
    }

    [TestMethod]
    public async Task AdvanceAsync_MissingTurnAcknowledgement_StartsReconnectGraceAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        database.Time.Advance(TimeSpan.FromSeconds(3));
        // Act
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game game = await database.ReadAsync();
        GameRuntimeState progress = database.Registry.GetProgress(database.GameId,
            game.StateVersion)!;
        // Assert
        Assert.AreEqual(database.Time.GetUtcNow().UtcDateTime.AddSeconds(30),
            progress.WhiteReconnectDeadlineUtc);
        Assert.AreEqual(30000, progress.PausedTurnRemainingMilliseconds);
        Assert.AreEqual(GameRuntimeState.Playing, progress.Status);
        bool opponentNotified = false;
        while (black.Events.TryRead(out GameSessionDelivery? delivery))
        {
            opponentNotified |= delivery.Snapshot?.OpponentDisconnected == true;
        }
        Assert.IsTrue(opponentNotified);
        database.Time.Advance(TimeSpan.FromSeconds(30));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game finished = await database.ReadAsync();
        Assert.AreEqual(GameRuntimeState.Completed, finished.State);
        Assert.AreEqual("DisconnectionTimeout", finished.EndReason);
    }

    [TestMethod]
    public async Task DisconnectAsync_PlayerReturnsInTime_ResumesPersistedTurnAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        database.Time.Advance(TimeSpan.FromSeconds(18));
        // Act
        await database.Coordinator.DisconnectAsync(black);
        Game pausedGame = await database.ReadAsync();
        GameRuntimeState paused = database.Registry.GetProgress(database.GameId,
            pausedGame.StateVersion)!;
        database.Time.Advance(TimeSpan.FromSeconds(5));
        await database.ConnectAsync("Black");
        Game resumedGame = await database.ReadAsync();
        GameRuntimeState resumed = database.Registry.GetProgress(database.GameId,
            resumedGame.StateVersion)!;
        // Assert
        Assert.AreEqual(12000, paused.PausedTurnRemainingMilliseconds);
        Assert.AreEqual(30000, paused.BlackGraceRemainingMilliseconds);
        Assert.IsNull(resumed.PausedTurnRemainingMilliseconds);
        Assert.AreEqual(30000, resumed.BlackGraceRemainingMilliseconds);
        Assert.AreEqual(database.Time.GetUtcNow().UtcDateTime.AddSeconds(12),
            resumed.DeadlineUtc);
    }

    [TestMethod]
    public async Task AdvanceAsync_DisconnectedPlayerExpires_AwardsConnectedOpponentAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        await database.Coordinator.DisconnectAsync(black);
        database.Time.Advance(TimeSpan.FromSeconds(30));
        // Act
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game game = await database.ReadAsync();
        // Assert
        Assert.AreEqual(GameRuntimeState.Completed, game.State);
        Assert.AreEqual("DisconnectionTimeout", game.EndReason);
        Assert.AreEqual("Won", game.GamePlayers.Single(player =>
            player.StoneColor == "White").Result);
    }

    [TestMethod]
    public async Task AdvanceAsync_BothPlayersExpire_CancelsWithoutVictoryAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        await database.Coordinator.DisconnectAsync(black);
        database.Time.Advance(TimeSpan.FromSeconds(5));
        await database.Coordinator.DisconnectAsync(white);
        database.Time.Advance(TimeSpan.FromSeconds(25));
        // Act
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game firstDeadline = await database.ReadAsync();
        database.Time.Advance(TimeSpan.FromSeconds(5));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game cancelled = await database.ReadAsync();
        // Assert
        Assert.AreEqual(GameRuntimeState.Playing, firstDeadline.State);
        Assert.AreEqual(GameRuntimeState.Cancelled, cancelled.State);
        Assert.AreEqual("BothDisconnected", cancelled.EndReason);
        Assert.IsTrue(cancelled.GamePlayers.All(player => player.Result != "Won"));
    }

    [TestMethod]
    public async Task ProcessAsync_RepeatedAction_StoresOneMoveAndRestoresReceiptAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        // Act
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        GameActionResult repeated = await ReadResultAsync(black);
        using IServiceScope scope = database.Services.CreateScope();
        AtariGoDbContext context = scope.ServiceProvider.GetRequiredService<AtariGoDbContext>();
        // Assert
        Assert.IsTrue(result.IsAccepted);
        Assert.AreEqual(result, repeated);
        Assert.AreEqual(1, await context.Moves.CountAsync());
        Assert.AreEqual(0, await context.GameEvents.CountAsync(entry => entry.EventType == "Move"));
    }

    [TestMethod]
    public async Task AdvanceAsync_ExpiredTurn_SwitchesAndResetsWithoutDefeatAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        database.Time.Advance(TimeSpan.FromSeconds(30));
        // Act
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        GameRuntimeState state = await database.ReadProgressAsync();
        // Assert
        Assert.AreEqual(StoneColor.White, state.Board.CurrentTurn);
        Assert.AreEqual(GameRuntimeState.Playing, state.Status);
        Assert.AreEqual(database.Time.GetUtcNow().UtcDateTime.AddSeconds(3),
            state.DeadlineUtc);
        Assert.AreEqual(StoneColor.Empty, state.Board.Winner);
        Assert.AreEqual(2, state.Board.TurnNumber);
    }

    [TestMethod]
    public async Task ProcessAsync_MoveArrivesAtDeadline_RejectsResultIsAcceptedAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 0));
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        database.Time.Advance(TimeSpan.FromSeconds(30));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);

        Assert.IsFalse(result.IsAccepted);
    }

    [TestMethod]
    public async Task ProcessAsync_MoveArrivesAtDeadline_ReturnsStaleVersionResultRejectionAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 0));
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        database.Time.Advance(TimeSpan.FromSeconds(30));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);

        Assert.AreEqual("StaleVersion", result.Rejection);
    }

    [TestMethod]
    public async Task ProcessAsync_MoveArrivesAtDeadline_PreservesStateBoardBoardSequenceAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 0));
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        database.Time.Advance(TimeSpan.FromSeconds(30));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        GameRuntimeState state = await database.ReadProgressAsync();

        Assert.AreSequenceEqual(previousBoard, state.Board.Board);
    }

    [TestMethod]
    public async Task ProcessAsync_MoveArrivesAtDeadline_ReturnsWhiteStateBoardCurrentTurnAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 0));
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        database.Time.Advance(TimeSpan.FromSeconds(30));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        GameRuntimeState state = await database.ReadProgressAsync();

        Assert.AreEqual(StoneColor.White, state.Board.CurrentTurn);
    }

    [TestMethod]
    public async Task ProcessAsync_CaptureGoal_PersistsWinnerAndRejectsFurtherMovesAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        await PlayAsync(database, black, new BoardPosition(0, 1));
        await PlayAsync(database, white, new BoardPosition(0, 0));
        // Act
        await PlayAsync(database, black, new BoardPosition(1, 0));
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        await PlayAsync(database, white, new BoardPosition(8, 8));
        GameActionResult rejected = await ReadResultAsync(white);
        // Assert
        Assert.AreEqual("Completed", progress.State);
        Assert.AreEqual("CaptureGoal", progress.EndReason);
        Assert.IsNotNull(progress.FinishedAt);
        Assert.AreEqual(StoneColor.Black, state.Board.Winner);
        Assert.AreEqual("Won", progress.GamePlayers.Single(
            player => player.StoneColor == "Black").Result);
        Assert.IsTrue(rejected.IsAccepted); // Earlier white move receipt.
        Assert.AreEqual("Finished", (await ReadResultAsync(white)).Rejection);
    }

    [TestMethod]
    public async Task ConnectAsync_BothPlayersDisconnected_RestoresBoardAndDeadlineAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        await PlayAsync(database, black, new BoardPosition(0, 1));
        Game before = await database.ReadAsync();
        await database.Coordinator.DisconnectAsync(black);
        await database.Coordinator.DisconnectAsync(white);
        database.Time.Advance(TimeSpan.FromSeconds(5));
        // Act
        GameSessionConnection restored = await database.ConnectAsync("White");
        Game after = await database.ReadAsync();
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));
        GameSessionDelivery delivery = await restored.Events.ReadAsync(timeout.Token);
        // Assert
        Assert.AreEqual(database.Time.GetUtcNow().UtcDateTime.AddSeconds(3),
            (await database.ReadProgressAsync()).DeadlineUtc);
        Assert.AreEqual("Black", delivery.Snapshot!.Cells[1].Stone);
        Assert.AreEqual(StoneColor.White, delivery.Snapshot.Progress!.Board.CurrentTurn);
    }

    [TestMethod]
    public async Task ProcessAsync_Surrender_CompletesForBothPlayersAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand command = new GameActionCommand
        {
            ActionId = Guid.NewGuid().ToString("N"),
            IsSurrender = true
        };
        // Act
        await database.Coordinator.ProcessAsync(black, command, CancellationToken.None);
        Game progress = await database.ReadAsync();
        // Assert
        Assert.AreEqual("Surrender", progress.EndReason);
        Assert.AreEqual("Surrendered", progress.GamePlayers.Single(
            player => player.StoneColor == "Black").Result);
        Assert.AreEqual("Won", progress.GamePlayers.Single(
            player => player.StoneColor == "White").Result);
    }

    [TestMethod]
    public async Task AdvanceAsync_MissingOpponent_CancelsWithoutWinnerAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await database.ConnectAsync("Black");
        database.Time.Advance(TimeSpan.FromSeconds(GameRuntimeState.ConnectionGraceSeconds));
        // Act
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game progress = await database.ReadAsync();
        // Assert
        Assert.AreEqual("Cancelled", progress.State);
        Assert.AreEqual("ConnectionTimeout", progress.EndReason);
        Assert.IsTrue(progress.GamePlayers.All(player => player.Result != "Won"));
    }

    [TestMethod]
    public async Task ProcessAsync_ConcurrentSameTurn_OnlyOneMoveIsAcceptedAsync()
    {
        // Arrange
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand first = await database.CreateMoveAsync(new BoardPosition(0, 0));
        GameActionCommand second = await database.CreateMoveAsync(new BoardPosition(0, 1));
        TaskCompletionSource entered = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        interceptor.LookupAsyncCallback = () => PauseLookupAsync(entered, release.Task);
        // Act
        Task firstRequest = database.Coordinator.ProcessAsync(black, first, CancellationToken.None);
        bool bothPending;
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Task secondRequest = database.Coordinator.ProcessAsync(black, second,
                CancellationToken.None);
            bothPending = !firstRequest.IsCompleted && !secondRequest.IsCompleted;
            release.SetResult();
            await Task.WhenAll(firstRequest, secondRequest).WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            release.TrySetResult();
        }
        GameActionResult firstResult = await ReadResultAsync(black);
        GameActionResult secondResult = await ReadResultAsync(black);
        // Assert
        Assert.IsTrue(bothPending);
        Assert.IsTrue(firstResult.IsAccepted);
        Assert.IsFalse(secondResult.IsAccepted);
        using AtariGoDbContext context = database.CreateContext();
        Assert.AreEqual(1, await context.Moves.CountAsync());
        Assert.AreEqual(first.ExpectedVersion + 1, (await database.ReadAsync()).StateVersion);
    }

    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task ProcessAsync_TurnExpiresDuringLookup_RejectsResultIsAcceptedAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();

        Assert.IsFalse(result.IsAccepted);
    }

    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task ProcessAsync_TurnExpiresDuringLookup_ReturnsStaleVersionResultRejectionAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();

        Assert.AreEqual("StaleVersion", result.Rejection);
    }

    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task
    ProcessAsync_TurnExpiresDuringLookup_PreservesExpectedStateBoardCurrentTurnAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();

        Assert.AreEqual(expectedTurn, state.Board.CurrentTurn);
    }

    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task
    ProcessAsync_TurnExpiresDuringLookup_PreservesExpectedStateBoardTurnNumberAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();

        Assert.AreEqual(expectedTurnNumber, state.Board.TurnNumber);
    }

    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task ProcessAsync_TurnExpiresDuringLookup_PreservesExpectedStateDeadlineUtcAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();

        Assert.AreEqual(startedAt.AddSeconds(expectedTurnNumber * 30), state.DeadlineUtc);
    }

    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task
    ProcessAsync_TurnExpiresDuringLookup_PreservesExpectedProgressStateVersionAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        startedAt.AddSeconds(expectedTurnNumber * 30);

        Assert.AreEqual(move.ExpectedVersion + 1, progress.StateVersion);
    }

    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task ProcessAsync_TurnExpiresDuringLookup_PreservesExpectedResultVersionAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        startedAt.AddSeconds(expectedTurnNumber * 30);

        Assert.AreEqual(progress.StateVersion, result.Version);
    }

    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task ProcessAsync_TurnExpiresDuringLookup_PreservesStateBoardBoardSequenceAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        startedAt.AddSeconds(expectedTurnNumber * 30);

        Assert.AreSequenceEqual(previousBoard, state.Board.Board);
    }

    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task
    ProcessAsync_TurnExpiresDuringLookup_PreservesExpectedContextMovesCountAsyncAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        startedAt.AddSeconds(expectedTurnNumber * 30);

        Assert.AreEqual(0, await context.Moves.CountAsync());
    }

    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task
    ProcessAsync_TurnExpiresDuringLookup_RecordsOneTimeoutEventAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard =
            (StoneColor[])(await database.ReadProgressAsync()).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        startedAt.AddSeconds(expectedTurnNumber * 30);

        Assert.AreEqual(
            1,
            await context.GameEvents.CountAsync(entry => entry.EventType == "Timeout"));
    }

    [TestMethod]
    public async Task ProcessAsync_LookupFinishesBeforeDeadline_StartsFreshOpponentClockAsync()
    {
        // Arrange
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        interceptor.LookupCallback = () => database.Time.Advance(TimeSpan.FromSeconds(29));
        // Act
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        Move persisted = await context.Moves.SingleAsync();
        // Assert
        Assert.IsTrue(result.IsAccepted);
        Assert.AreEqual(StoneColor.Black, state.Board.Board[1]);
        Assert.AreEqual(StoneColor.White, state.Board.CurrentTurn);
        Assert.AreEqual(database.Time.GetUtcNow().UtcDateTime.AddSeconds(3),
            state.DeadlineUtc);
        Assert.AreEqual(database.Time.GetUtcNow().UtcDateTime, persisted.PlayedAt);
    }

    [TestMethod]
    public async Task ProcessAsync_AcceptedRetryAfterExpiry_RestoresReceiptAndAdvancesClockAsync()
    {
        // Arrange
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult accepted = await ReadResultAsync(black);
        await database.AcknowledgeTurnAsync(white);
        interceptor.LookupCallback = () => database.Time.Advance(TimeSpan.FromSeconds(31));
        // Act
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult repeated = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        // Assert
        Assert.IsTrue(accepted.IsAccepted);
        Assert.AreEqual(accepted, repeated);
        Assert.AreEqual(accepted.Version + 2, progress.StateVersion);
        Assert.AreEqual(StoneColor.Black, state.Board.CurrentTurn);
        Assert.AreEqual(3, state.Board.TurnNumber);
        Assert.AreEqual(1, await context.Moves.CountAsync());
        Assert.AreEqual(0, await context.GameEvents.CountAsync(entry => entry.EventType == "Move"));
    }

    private static async Task PauseLookupAsync(TaskCompletionSource entered, Task release)
    {
        entered.SetResult();
        await release.WaitAsync(TimeSpan.FromSeconds(5));
    }

    private static async Task PlayAsync(GameplayTestDatabase database,
        GameSessionConnection connection, BoardPosition position)
    {
        await database.AcknowledgeTurnAsync(connection);
        GameActionCommand command = await database.CreateMoveAsync(position);
        await database.Coordinator.ProcessAsync(connection, command, CancellationToken.None);
    }

    private static async Task<GameActionResult[]> ReadActionResultsAsync(
        GameSessionConnection connection, int count)
    {
        List<GameActionResult> results = new List<GameActionResult>();
        for (int index = 0; index < count; index++)
        {
            results.Add(await ReadResultAsync(connection));
        }
        return results.ToArray();
    }

    private static async Task<GameActionResult> ReadResultAsync(GameSessionConnection connection)
    {
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));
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
