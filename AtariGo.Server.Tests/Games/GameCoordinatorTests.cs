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
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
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
        foreach (GameActionResult result in results)
        {
        }

        GameRuntimeState after = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
        GameActionCommand legal = await database.CreateMoveAsync(new BoardPosition(0, 0));
        await database.Coordinator.ProcessAsync(black, legal, CancellationToken.None);
        GameActionResult accepted = await ReadResultAsync(black);
        _ = await context.Moves.CountAsync();
    }


    [TestMethod]
    [DataRow("MatchesEarlyResultRejection")]
    [DataRow("MatchesAfterBoardTurnNumber")]
    [DataRow("MatchesAfterBoardBlackCaptures")]
    [DataRow("MatchesAfterBoardWhiteCaptures")]
    [DataRow("MatchesContextMovesCountAsync")]
    [DataRow("MatchesContextMovesCountAsync2")]
    public async Task ProcessAsync_RepeatedInitialCellAttempts_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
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
        observations["MatchesEarlyResultRejection"] = (
            (object? )("Waiting"),
            (object? )(earlyResult.Rejection));
        foreach (GameActionResult result in results)
        {
        }

        GameRuntimeState after = await database.ReadProgressAsync();
        observations["MatchesAfterBoardTurnNumber"] = (
            (object? )(1),
            (object? )(after.Board.TurnNumber));
        observations["MatchesAfterBoardBlackCaptures"] = (
            (object? )(0),
            (object? )(after.Board.BlackCaptures));
        observations["MatchesAfterBoardWhiteCaptures"] = (
            (object? )(0),
            (object? )(after.Board.WhiteCaptures));
        using AtariGoDbContext context = database.CreateContext();
        observations["MatchesContextMovesCountAsync"] = (
            (object? )(0),
            (object? )(await context.Moves.CountAsync()));
        GameActionCommand legal = await database.CreateMoveAsync(new BoardPosition(0, 0));
        await database.Coordinator.ProcessAsync(black, legal, CancellationToken.None);
        GameActionResult accepted = await ReadResultAsync(black);
        observations["MatchesContextMovesCountAsync2"] = (
            (object? )(1),
            (object? )(await context.Moves.CountAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ProcessAsync_RepeatedInitialCellAttempts_RejectsResultIsAccepted3Async()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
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
        foreach (GameActionResult result in results)
        {
            Assert.IsFalse(result.IsAccepted);
        }

        GameRuntimeState after = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
        GameActionCommand legal = await database.CreateMoveAsync(new BoardPosition(0, 0));
        await database.Coordinator.ProcessAsync(black, legal, CancellationToken.None);
        GameActionResult accepted = await ReadResultAsync(black);
        _ = await context.Moves.CountAsync();
    }


    [TestMethod]
    public async Task ProcessAsync_RepeatedInitialCellAttempts_MatchesResultRejection4Async()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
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
        foreach (GameActionResult result in results)
        {
            Assert.AreEqual("Occupied", result.Rejection);
        }

        GameRuntimeState after = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
        GameActionCommand legal = await database.CreateMoveAsync(new BoardPosition(0, 0));
        await database.Coordinator.ProcessAsync(black, legal, CancellationToken.None);
        GameActionResult accepted = await ReadResultAsync(black);
        _ = await context.Moves.CountAsync();
    }


    [TestMethod]
    public async Task ProcessAsync_RepeatedInitialCellAttempts_MatchesAfterBoardBoard5Async()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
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
        foreach (GameActionResult result in results)
        {
        }

        GameRuntimeState after = await database.ReadProgressAsync();
        CollectionAssert.AreEqual(previousBoard, after.Board.Board);
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
        GameActionCommand legal = await database.CreateMoveAsync(new BoardPosition(0, 0));
        await database.Coordinator.ProcessAsync(black, legal, CancellationToken.None);
        GameActionResult accepted = await ReadResultAsync(black);
        _ = await context.Moves.CountAsync();
    }


    [TestMethod]
    public async Task ProcessAsync_RepeatedInitialCellAttempts_AcceptsAcceptedIsAcceptedAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameActionCommand early = await database.CreateMoveAsync(new BoardPosition(4, 4));
        await database.Coordinator.ProcessAsync(black, early, CancellationToken.None);
        GameActionResult earlyResult = await ReadResultAsync(black);
        await database.ConnectAsync("White");
        Game before = await database.ReadAsync();
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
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
        foreach (GameActionResult result in results)
        {
        }

        GameRuntimeState after = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
        GameActionCommand legal = await database.CreateMoveAsync(new BoardPosition(0, 0));
        await database.Coordinator.ProcessAsync(black, legal, CancellationToken.None);
        GameActionResult accepted = await ReadResultAsync(black);
        Assert.IsTrue(accepted.IsAccepted);
        _ = await context.Moves.CountAsync();
    }


    [TestMethod]
    [DataRow("MatchesPendingPendingTurnVersion")]
    [DataRow("MatchesPendingPausedTurnRemainingMilliseconds")]
    [DataRow("MatchesPendingTurnConfirmationDeadlineUtc")]
    [DataRow("MatchesResumedDeadlineUtc")]
    public async Task ProcessAsync_NewTurn_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        Game pendingGame = await database.ReadAsync();
        GameRuntimeState pending = database.Registry.GetProgress(
            database.GameId,
            pendingGame.StateVersion)!;
        database.Time.Advance(TimeSpan.FromSeconds(2));
        await database.AcknowledgeTurnAsync(white);
        Game resumedGame = await database.ReadAsync();
        GameRuntimeState resumed = database.Registry.GetProgress(
            database.GameId,
            resumedGame.StateVersion)!;
        observations["MatchesPendingPendingTurnVersion"] = (
            (object? )(long? )(pendingGame.StateVersion),
            (object? )(pending.PendingTurnVersion));
        observations["MatchesPendingPausedTurnRemainingMilliseconds"] = (
            (object? )(long? )(30000),
            (object? )(pending.PausedTurnRemainingMilliseconds));
        observations["MatchesPendingTurnConfirmationDeadlineUtc"] = (
            (object? )(global::System.DateTime? )(database.Time.GetUtcNow().UtcDateTime.AddSeconds(
                1)),
            (object? )(pending.TurnConfirmationDeadlineUtc));
        observations["MatchesResumedDeadlineUtc"] = (
            (object? )(database.Time.GetUtcNow().UtcDateTime.AddSeconds(30)),
            (object? )(resumed.DeadlineUtc));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("OmitsResumedPendingTurnVersion")]
    [DataRow("OmitsResumedPausedTurnRemainingMilliseconds")]
    public async Task ProcessAsync_NewTurn_OmitsExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, object?>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        Game pendingGame = await database.ReadAsync();
        GameRuntimeState pending = database.Registry.GetProgress(
            database.GameId,
            pendingGame.StateVersion)!;
        database.Time.Advance(TimeSpan.FromSeconds(2));
        await database.AcknowledgeTurnAsync(white);
        Game resumedGame = await database.ReadAsync();
        GameRuntimeState resumed = database.Registry.GetProgress(
            database.GameId,
            resumedGame.StateVersion)!;
        _ = database.Time.GetUtcNow().UtcDateTime.AddSeconds(1);
        observations["OmitsResumedPendingTurnVersion"] = resumed.PendingTurnVersion;
        observations["OmitsResumedPausedTurnRemainingMilliseconds"] = resumed.PausedTurnRemainingMilliseconds;
        _ = database.Time.GetUtcNow().UtcDateTime.AddSeconds(30);
        object? actualObservation = observations[observationName];
        Assert.IsNull(actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesProgressWhiteReconnectDeadlineUtc")]
    [DataRow("MatchesProgressPausedTurnRemainingMilliseconds")]
    [DataRow("MatchesProgressStatus")]
    [DataRow("MatchesFinishedState")]
    [DataRow("MatchesFinishedEndReason")]
    public async Task AdvanceAsync_MissingTurnAcknowledgement_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        database.Time.Advance(TimeSpan.FromSeconds(3));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game game = await database.ReadAsync();
        GameRuntimeState progress = database.Registry.GetProgress(
            database.GameId,
            game.StateVersion)!;
        observations["MatchesProgressWhiteReconnectDeadlineUtc"] = (
            (object? )(global::System.DateTime? )(database.Time.GetUtcNow().UtcDateTime.AddSeconds(
                30)),
            (object? )(progress.WhiteReconnectDeadlineUtc));
        observations["MatchesProgressPausedTurnRemainingMilliseconds"] = (
            (object? )(long? )(30000),
            (object? )(progress.PausedTurnRemainingMilliseconds));
        observations["MatchesProgressStatus"] = (
            (object? )(GameRuntimeState.Playing),
            (object? )(progress.Status));
        bool opponentNotified = false;
        while (black.Events.TryRead(out GameSessionDelivery? delivery))
        {
            opponentNotified |= delivery.Snapshot?.OpponentDisconnected == true;
        }

        database.Time.Advance(TimeSpan.FromSeconds(30));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game finished = await database.ReadAsync();
        observations["MatchesFinishedState"] = (
            (object? )(GameRuntimeState.Completed),
            (object? )(finished.State));
        observations["MatchesFinishedEndReason"] = (
            (object? )("DisconnectionTimeout"),
            (object? )(finished.EndReason));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task AdvanceAsync_MissingTurnAcknowledgement_AcceptsOpponentNotifiedAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        database.Time.Advance(TimeSpan.FromSeconds(3));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game game = await database.ReadAsync();
        GameRuntimeState progress = database.Registry.GetProgress(
            database.GameId,
            game.StateVersion)!;
        _ = database.Time.GetUtcNow().UtcDateTime.AddSeconds(30);
        bool opponentNotified = false;
        while (black.Events.TryRead(out GameSessionDelivery? delivery))
        {
            opponentNotified |= delivery.Snapshot?.OpponentDisconnected == true;
        }

        Assert.IsTrue(opponentNotified);
        database.Time.Advance(TimeSpan.FromSeconds(30));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game finished = await database.ReadAsync();
    }


    [TestMethod]
    [DataRow("MatchesPausedPausedTurnRemainingMilliseconds")]
    [DataRow("MatchesPausedBlackGraceRemainingMilliseconds")]
    [DataRow("MatchesResumedBlackGraceRemainingMilliseconds")]
    [DataRow("MatchesResumedDeadlineUtc")]
    public async Task DisconnectAsync_PlayerReturnsInTime_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        database.Time.Advance(TimeSpan.FromSeconds(18));
        await database.Coordinator.DisconnectAsync(black);
        Game pausedGame = await database.ReadAsync();
        GameRuntimeState paused = database.Registry.GetProgress(
            database.GameId,
            pausedGame.StateVersion)!;
        database.Time.Advance(TimeSpan.FromSeconds(5));
        await database.ConnectAsync("Black");
        Game resumedGame = await database.ReadAsync();
        GameRuntimeState resumed = database.Registry.GetProgress(
            database.GameId,
            resumedGame.StateVersion)!;
        observations["MatchesPausedPausedTurnRemainingMilliseconds"] = (
            (object? )(long? )(12000),
            (object? )(paused.PausedTurnRemainingMilliseconds));
        observations["MatchesPausedBlackGraceRemainingMilliseconds"] = (
            (object? )(long)(30000),
            (object? )(paused.BlackGraceRemainingMilliseconds));
        observations["MatchesResumedBlackGraceRemainingMilliseconds"] = (
            (object? )(long)(30000),
            (object? )(resumed.BlackGraceRemainingMilliseconds));
        observations["MatchesResumedDeadlineUtc"] = (
            (object? )(database.Time.GetUtcNow().UtcDateTime.AddSeconds(12)),
            (object? )(resumed.DeadlineUtc));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        DisconnectAsync_PlayerReturnsInTime_OmitsResumedPausedTurnRemainingMillisecondsAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        database.Time.Advance(TimeSpan.FromSeconds(18));
        await database.Coordinator.DisconnectAsync(black);
        Game pausedGame = await database.ReadAsync();
        GameRuntimeState paused = database.Registry.GetProgress(
            database.GameId,
            pausedGame.StateVersion)!;
        database.Time.Advance(TimeSpan.FromSeconds(5));
        await database.ConnectAsync("Black");
        Game resumedGame = await database.ReadAsync();
        GameRuntimeState resumed = database.Registry.GetProgress(
            database.GameId,
            resumedGame.StateVersion)!;
        Assert.IsNull(resumed.PausedTurnRemainingMilliseconds);
        _ = database.Time.GetUtcNow().UtcDateTime.AddSeconds(12);
    }


    [TestMethod]
    [DataRow("MatchesGameState")]
    [DataRow("MatchesGameEndReason")]
    [DataRow("MatchesPlayerStoneColorWhiteResult")]
    public async Task AdvanceAsync_DisconnectedPlayerExpires_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        await database.Coordinator.DisconnectAsync(black);
        database.Time.Advance(TimeSpan.FromSeconds(30));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game game = await database.ReadAsync();
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesGameState" => ((object? )(GameRuntimeState.Completed), (object? )(game.State)),
            "MatchesGameEndReason" => (
                (object? )("DisconnectionTimeout"),
                (object? )(game.EndReason)),
            "MatchesPlayerStoneColorWhiteResult" => (
                (object? )("Won"),
                (object? )(game.GamePlayers.Single(
                    player => player.StoneColor == "White").Result)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesFirstDeadlineState")]
    [DataRow("MatchesCancelledState")]
    [DataRow("MatchesCancelledEndReason")]
    public async Task AdvanceAsync_BothPlayersExpire_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        await database.Coordinator.DisconnectAsync(black);
        database.Time.Advance(TimeSpan.FromSeconds(5));
        await database.Coordinator.DisconnectAsync(white);
        database.Time.Advance(TimeSpan.FromSeconds(25));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game firstDeadline = await database.ReadAsync();
        database.Time.Advance(TimeSpan.FromSeconds(5));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game cancelled = await database.ReadAsync();
        observations["MatchesFirstDeadlineState"] = (
            (object? )(GameRuntimeState.Playing),
            (object? )(firstDeadline.State));
        observations["MatchesCancelledState"] = (
            (object? )(GameRuntimeState.Cancelled),
            (object? )(cancelled.State));
        observations["MatchesCancelledEndReason"] = (
            (object? )("BothDisconnected"),
            (object? )(cancelled.EndReason));
        _ = cancelled.GamePlayers.All(player => player.Result != "Won");
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task AdvanceAsync_BothPlayersExpire_AcceptsPlayerPlayerResultWonAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        await database.Coordinator.DisconnectAsync(black);
        database.Time.Advance(TimeSpan.FromSeconds(5));
        await database.Coordinator.DisconnectAsync(white);
        database.Time.Advance(TimeSpan.FromSeconds(25));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game firstDeadline = await database.ReadAsync();
        database.Time.Advance(TimeSpan.FromSeconds(5));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game cancelled = await database.ReadAsync();
        Assert.IsTrue(cancelled.GamePlayers.All(player => player.Result != "Won"));
    }


    [TestMethod]
    public async Task ProcessAsync_RepeatedAction_AcceptsResultIsAcceptedAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        GameActionResult repeated = await ReadResultAsync(black);
        using IServiceScope scope = database.Services.CreateScope();
        AtariGoDbContext context = scope.ServiceProvider.GetRequiredService<AtariGoDbContext>();
        Assert.IsTrue(result.IsAccepted);
        _ = await context.Moves.CountAsync();
        _ = await context.GameEvents.CountAsync(entry => entry.EventType == "Move");
    }


    [TestMethod]
    [DataRow("MatchesRepeated")]
    [DataRow("MatchesContextMovesCountAsync")]
    [DataRow("MatchesEntryEntryEventTypeMove")]
    public async Task ProcessAsync_RepeatedAction_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        GameActionResult repeated = await ReadResultAsync(black);
        using IServiceScope scope = database.Services.CreateScope();
        AtariGoDbContext context = scope.ServiceProvider.GetRequiredService<AtariGoDbContext>();
        observations["MatchesRepeated"] = ((object? )(result), (object? )(repeated));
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
    [DataRow("MatchesStateBoardCurrentTurn")]
    [DataRow("MatchesStateStatus")]
    [DataRow("MatchesStateDeadlineUtc")]
    [DataRow("MatchesStateBoardWinner")]
    [DataRow("MatchesStateBoardTurnNumber")]
    public async Task AdvanceAsync_ExpiredTurn_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        database.Time.Advance(TimeSpan.FromSeconds(30));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        GameRuntimeState state = await database.ReadProgressAsync();
        observations["MatchesStateBoardCurrentTurn"] = (
            (object? )(StoneColor.White),
            (object? )(state.Board.CurrentTurn));
        observations["MatchesStateStatus"] = (
            (object? )(GameRuntimeState.Playing),
            (object? )(state.Status));
        observations["MatchesStateDeadlineUtc"] = (
            (object? )(database.Time.GetUtcNow().UtcDateTime.AddSeconds(3)),
            (object? )(state.DeadlineUtc));
        observations["MatchesStateBoardWinner"] = (
            (object? )(StoneColor.Empty),
            (object? )(state.Board.Winner));
        observations["MatchesStateBoardTurnNumber"] = (
            (object? )(2),
            (object? )(state.Board.TurnNumber));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ProcessAsync_MoveArrivesAtDeadline_RejectsResultIsAcceptedAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 0));
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        database.Time.Advance(TimeSpan.FromSeconds(30));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Assert.IsFalse(result.IsAccepted);
        GameRuntimeState state = await database.ReadProgressAsync();
    }


    [TestMethod]
    [DataRow("MatchesResultRejection")]
    [DataRow("MatchesStateBoardCurrentTurn")]
    public async Task ProcessAsync_MoveArrivesAtDeadline_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 0));
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        database.Time.Advance(TimeSpan.FromSeconds(30));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        observations["MatchesResultRejection"] = (
            (object? )("StaleVersion"),
            (object? )(result.Rejection));
        GameRuntimeState state = await database.ReadProgressAsync();
        observations["MatchesStateBoardCurrentTurn"] = (
            (object? )(StoneColor.White),
            (object? )(state.Board.CurrentTurn));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ProcessAsync_MoveArrivesAtDeadline_MatchesStateBoardBoard3Async()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 0));
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        database.Time.Advance(TimeSpan.FromSeconds(30));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        GameRuntimeState state = await database.ReadProgressAsync();
        CollectionAssert.AreEqual(previousBoard, state.Board.Board);
    }


    [TestMethod]
    [DataRow("MatchesProgressState")]
    [DataRow("MatchesProgressEndReason")]
    [DataRow("MatchesStateBoardWinner")]
    [DataRow("MatchesPlayerStoneColorBlackResult")]
    [DataRow("MatchesReadResultAsyncWhiteRejection")]
    public async Task ProcessAsync_CaptureGoal_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        await PlayAsync(database, black, new BoardPosition(0, 1));
        await PlayAsync(database, white, new BoardPosition(0, 0));
        await PlayAsync(database, black, new BoardPosition(1, 0));
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        await PlayAsync(database, white, new BoardPosition(8, 8));
        GameActionResult rejected = await ReadResultAsync(white);
        observations["MatchesProgressState"] = (
            (object? )("Completed"),
            (object? )(progress.State));
        observations["MatchesProgressEndReason"] = (
            (object? )("CaptureGoal"),
            (object? )(progress.EndReason));
        observations["MatchesStateBoardWinner"] = (
            (object? )(StoneColor.Black),
            (object? )(state.Board.Winner));
        observations["MatchesPlayerStoneColorBlackResult"] = (
            (object? )("Won"),
            (object? )(progress.GamePlayers.Single(
                player => player.StoneColor == "Black").Result));
        observations["MatchesReadResultAsyncWhiteRejection"] = (
            (object? )("Finished"),
            (object? )((await ReadResultAsync(white)).Rejection));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ProcessAsync_CaptureGoal_HasProgressFinishedAtAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        await PlayAsync(database, black, new BoardPosition(0, 1));
        await PlayAsync(database, white, new BoardPosition(0, 0));
        await PlayAsync(database, black, new BoardPosition(1, 0));
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        await PlayAsync(database, white, new BoardPosition(8, 8));
        GameActionResult rejected = await ReadResultAsync(white);
        Assert.IsNotNull(progress.FinishedAt);
        _ = (await ReadResultAsync(white)).Rejection;
    }


    [TestMethod]
    public async Task ProcessAsync_CaptureGoal_AcceptsRejectedIsAcceptedAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        await PlayAsync(database, black, new BoardPosition(0, 1));
        await PlayAsync(database, white, new BoardPosition(0, 0));
        await PlayAsync(database, black, new BoardPosition(1, 0));
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        await PlayAsync(database, white, new BoardPosition(8, 8));
        GameActionResult rejected = await ReadResultAsync(white);
        Assert.IsTrue(rejected.IsAccepted);
        _ = (await ReadResultAsync(white)).Rejection;
    }


    [TestMethod]
    [DataRow("MatchesDatabaseReadProgressAsyncDeadlineUtc")]
    [DataRow("MatchesDeliverySnapshotCellsStone")]
    [DataRow("MatchesSnapshotProgressBoardCurrentTurn")]
    public async Task ConnectAsync_BothPlayersDisconnected_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        GameSessionConnection black = await database.ConnectAsync("Black");
        GameSessionConnection white = await database.ConnectAsync("White");
        await PlayAsync(database, black, new BoardPosition(0, 1));
        Game before = await database.ReadAsync();
        await database.Coordinator.DisconnectAsync(black);
        await database.Coordinator.DisconnectAsync(white);
        database.Time.Advance(TimeSpan.FromSeconds(5));
        GameSessionConnection restored = await database.ConnectAsync("White");
        Game after = await database.ReadAsync();
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(5));
        GameSessionDelivery delivery = await restored.Events.ReadAsync(timeout.Token);
        observations["MatchesDatabaseReadProgressAsyncDeadlineUtc"] = (
            (object? )(database.Time.GetUtcNow().UtcDateTime.AddSeconds(3)),
            (object? )((await database.ReadProgressAsync()).DeadlineUtc));
        observations["MatchesDeliverySnapshotCellsStone"] = (
            (object? )("Black"),
            (object? )(delivery.Snapshot!.Cells[1].Stone));
        observations["MatchesSnapshotProgressBoardCurrentTurn"] = (
            (object? )(StoneColor.White),
            (object? )(delivery.Snapshot!.Progress!.Board.CurrentTurn));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesProgressEndReason")]
    [DataRow("MatchesPlayerStoneColorBlackResult")]
    [DataRow("MatchesPlayerStoneColorWhiteResult")]
    public async Task ProcessAsync_Surrender_MatchesExpectedValuesAsync(string observationName)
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
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesProgressEndReason" => ((object? )("Surrender"), (object? )(progress.EndReason)),
            "MatchesPlayerStoneColorBlackResult" => (
                (object? )("Surrendered"),
                (object? )(progress.GamePlayers.Single(
                    player => player.StoneColor == "Black").Result)),
            "MatchesPlayerStoneColorWhiteResult" => (
                (object? )("Won"),
                (object? )(progress.GamePlayers.Single(
                    player => player.StoneColor == "White").Result)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesProgressState")]
    [DataRow("MatchesProgressEndReason")]
    public async Task AdvanceAsync_MissingOpponent_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await database.ConnectAsync("Black");
        database.Time.Advance(TimeSpan.FromSeconds(GameRuntimeState.ConnectionGraceSeconds));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game progress = await database.ReadAsync();
        observations["MatchesProgressState"] = (
            (object? )("Cancelled"),
            (object? )(progress.State));
        observations["MatchesProgressEndReason"] = (
            (object? )("ConnectionTimeout"),
            (object? )(progress.EndReason));
        _ = progress.GamePlayers.All(player => player.Result != "Won");
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task AdvanceAsync_MissingOpponent_AcceptsPlayerPlayerResultWonAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await database.ConnectAsync("Black");
        database.Time.Advance(TimeSpan.FromSeconds(GameRuntimeState.ConnectionGraceSeconds));
        await database.Coordinator.AdvanceAsync(database.GameId, CancellationToken.None);
        Game progress = await database.ReadAsync();
        Assert.IsTrue(progress.GamePlayers.All(player => player.Result != "Won"));
    }


    [TestMethod]
    [DataRow("AcceptsBothPending")]
    [DataRow("AcceptsFirstResultIsAccepted")]
    public async Task ProcessAsync_ConcurrentSameTurn_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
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
        Task firstRequest = database.Coordinator.ProcessAsync(black, first, CancellationToken.None);
        bool bothPending;
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Task secondRequest = database.Coordinator.ProcessAsync(
                black,
                second,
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
        observations["AcceptsBothPending"] = bothPending;
        observations["AcceptsFirstResultIsAccepted"] = firstResult.IsAccepted;
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
        _ = (await database.ReadAsync()).StateVersion;
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task ProcessAsync_ConcurrentSameTurn_RejectsSecondResultIsAcceptedAsync()
    {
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
        Task firstRequest = database.Coordinator.ProcessAsync(black, first, CancellationToken.None);
        bool bothPending;
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Task secondRequest = database.Coordinator.ProcessAsync(
                black,
                second,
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
        Assert.IsFalse(secondResult.IsAccepted);
        using AtariGoDbContext context = database.CreateContext();
        _ = await context.Moves.CountAsync();
        _ = (await database.ReadAsync()).StateVersion;
    }


    [TestMethod]
    [DataRow("MatchesContextMovesCountAsync")]
    [DataRow("MatchesDatabaseReadAsyncStateVersion")]
    public async Task ProcessAsync_ConcurrentSameTurn_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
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
        Task firstRequest = database.Coordinator.ProcessAsync(black, first, CancellationToken.None);
        bool bothPending;
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Task secondRequest = database.Coordinator.ProcessAsync(
                black,
                second,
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
        using AtariGoDbContext context = database.CreateContext();
        observations["MatchesContextMovesCountAsync"] = (
            (object? )(1),
            (object? )(await context.Moves.CountAsync()));
        observations["MatchesDatabaseReadAsyncStateVersion"] = (
            (object? )(first.ExpectedVersion + 1),
            (object? )((await database.ReadAsync()).StateVersion));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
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
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        Assert.IsFalse(result.IsAccepted);
        _ = startedAt.AddSeconds(expectedTurnNumber * 30);
        _ = await context.Moves.CountAsync();
        _ = await context.GameEvents.CountAsync(entry => entry.EventType == "Timeout");
    }


    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task ProcessAsync_TurnExpiresDuringLookup_MatchesResultRejectionAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        {
            expectedObservation = (object? )("StaleVersion");
            actualObservation = (object? )(result.Rejection);
        }

        {
            _ = startedAt.AddSeconds(expectedTurnNumber * 30);
        }

        {
            _ = await context.Moves.CountAsync();
        }

        {
            _ = await context.GameEvents.CountAsync(entry => entry.EventType == "Timeout");
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task ProcessAsync_TurnExpiresDuringLookup_MatchesStateBoardCurrentTurnAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        {
            expectedObservation = (object? )(expectedTurn);
            actualObservation = (object? )(state.Board.CurrentTurn);
        }

        {
            _ = startedAt.AddSeconds(expectedTurnNumber * 30);
        }

        {
            _ = await context.Moves.CountAsync();
        }

        {
            _ = await context.GameEvents.CountAsync(entry => entry.EventType == "Timeout");
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task ProcessAsync_TurnExpiresDuringLookup_MatchesStateBoardTurnNumberAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        {
            expectedObservation = (object? )(expectedTurnNumber);
            actualObservation = (object? )(state.Board.TurnNumber);
        }

        {
            _ = startedAt.AddSeconds(expectedTurnNumber * 30);
        }

        {
            _ = await context.Moves.CountAsync();
        }

        {
            _ = await context.GameEvents.CountAsync(entry => entry.EventType == "Timeout");
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task ProcessAsync_TurnExpiresDuringLookup_MatchesStateDeadlineUtcAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        {
            expectedObservation = (object? )(startedAt.AddSeconds(expectedTurnNumber * 30));
            actualObservation = (object? )(state.DeadlineUtc);
        }

        {
            _ = await context.Moves.CountAsync();
        }

        {
            _ = await context.GameEvents.CountAsync(entry => entry.EventType == "Timeout");
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task ProcessAsync_TurnExpiresDuringLookup_MatchesProgressStateVersionAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        {
            _ = startedAt.AddSeconds(expectedTurnNumber * 30);
        }

        {
            expectedObservation = (object? )(move.ExpectedVersion + 1);
            actualObservation = (object? )(progress.StateVersion);
        }

        {
            _ = await context.Moves.CountAsync();
        }

        {
            _ = await context.GameEvents.CountAsync(entry => entry.EventType == "Timeout");
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task ProcessAsync_TurnExpiresDuringLookup_MatchesResultVersionAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        {
            _ = startedAt.AddSeconds(expectedTurnNumber * 30);
        }

        {
            expectedObservation = (object? )(progress.StateVersion);
            actualObservation = (object? )(result.Version);
        }

        {
            _ = await context.Moves.CountAsync();
        }

        {
            _ = await context.GameEvents.CountAsync(entry => entry.EventType == "Timeout");
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task ProcessAsync_TurnExpiresDuringLookup_MatchesContextMovesCountAsyncAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        {
            _ = startedAt.AddSeconds(expectedTurnNumber * 30);
        }

        {
            expectedObservation = (object? )(0);
            actualObservation = (object? )(await context.Moves.CountAsync());
        }

        {
            _ = await context.GameEvents.CountAsync(entry => entry.EventType == "Timeout");
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task ProcessAsync_TurnExpiresDuringLookup_MatchesEntryEntryEventTypeTimeoutAsync(
        int elapsedSeconds,
        StoneColor expectedTurn,
        int expectedTurnNumber)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        DateTime startedAt = database.Time.GetUtcNow().UtcDateTime;
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        {
            _ = startedAt.AddSeconds(expectedTurnNumber * 30);
        }

        {
            _ = await context.Moves.CountAsync();
        }

        {
            expectedObservation = (object? )(1);
            actualObservation = (object? )(await context.GameEvents.CountAsync(
                entry => entry.EventType == "Timeout"));
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(30, StoneColor.White, 2)]
    [DataRow(31, StoneColor.White, 2)]
    [DataRow(60, StoneColor.Black, 3)]
    [DataRow(61, StoneColor.Black, 3)]
    public async Task ProcessAsync_TurnExpiresDuringLookup_MatchesStateBoardBoard3Async(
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
        StoneColor[] previousBoard = (StoneColor[])(await database.ReadProgressAsync(
            )).Board.Board.Clone();
        interceptor.LookupCallback = () => database.Time.Advance(
            TimeSpan.FromSeconds(elapsedSeconds));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        _ = startedAt.AddSeconds(expectedTurnNumber * 30);
        CollectionAssert.AreEqual(previousBoard, state.Board.Board);
        _ = await context.Moves.CountAsync();
        _ = await context.GameEvents.CountAsync(entry => entry.EventType == "Timeout");
    }


    [TestMethod]
    public async Task ProcessAsync_LookupFinishesBeforeDeadline_AcceptsResultIsAcceptedAsync()
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        interceptor.LookupCallback = () => database.Time.Advance(TimeSpan.FromSeconds(29));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        Move persisted = await context.Moves.SingleAsync();
        Assert.IsTrue(result.IsAccepted);
        _ = database.Time.GetUtcNow().UtcDateTime.AddSeconds(3);
        _ = database.Time.GetUtcNow().UtcDateTime;
    }


    [TestMethod]
    [DataRow("MatchesStateBoardBoard")]
    [DataRow("MatchesStateBoardCurrentTurn")]
    [DataRow("MatchesStateDeadlineUtc")]
    [DataRow("MatchesPersistedPlayedAt")]
    public async Task ProcessAsync_LookupFinishesBeforeDeadline_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(
            interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 1));
        interceptor.LookupCallback = () => database.Time.Advance(TimeSpan.FromSeconds(29));
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult result = await ReadResultAsync(black);
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        Move persisted = await context.Moves.SingleAsync();
        observations["MatchesStateBoardBoard"] = (
            (object? )(StoneColor.Black),
            (object? )(state.Board.Board[1]));
        observations["MatchesStateBoardCurrentTurn"] = (
            (object? )(StoneColor.White),
            (object? )(state.Board.CurrentTurn));
        observations["MatchesStateDeadlineUtc"] = (
            (object? )(database.Time.GetUtcNow().UtcDateTime.AddSeconds(3)),
            (object? )(state.DeadlineUtc));
        observations["MatchesPersistedPlayedAt"] = (
            (object? )(database.Time.GetUtcNow().UtcDateTime),
            (object? )(persisted.PlayedAt));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ProcessAsync_AcceptedRetryAfterExpiry_AcceptsAcceptedIsAcceptedAsync()
    {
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
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult repeated = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        Assert.IsTrue(accepted.IsAccepted);
        _ = await context.Moves.CountAsync();
        _ = await context.GameEvents.CountAsync(entry => entry.EventType == "Move");
    }


    [TestMethod]
    [DataRow("MatchesRepeated")]
    [DataRow("MatchesProgressStateVersion")]
    [DataRow("MatchesStateBoardCurrentTurn")]
    [DataRow("MatchesStateBoardTurnNumber")]
    [DataRow("MatchesContextMovesCountAsync")]
    [DataRow("MatchesEntryEntryEventTypeMove")]
    public async Task ProcessAsync_AcceptedRetryAfterExpiry_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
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
        await database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        GameActionResult repeated = await ReadResultAsync(black);
        Game progress = await database.ReadAsync();
        GameRuntimeState state = await database.ReadProgressAsync();
        using AtariGoDbContext context = database.CreateContext();
        observations["MatchesRepeated"] = ((object? )(accepted), (object? )(repeated));
        observations["MatchesProgressStateVersion"] = (
            (object? )(accepted.Version + 2),
            (object? )(progress.StateVersion));
        observations["MatchesStateBoardCurrentTurn"] = (
            (object? )(StoneColor.Black),
            (object? )(state.Board.CurrentTurn));
        observations["MatchesStateBoardTurnNumber"] = (
            (object? )(3),
            (object? )(state.Board.TurnNumber));
        observations["MatchesContextMovesCountAsync"] = (
            (object? )(1),
            (object? )(await context.Moves.CountAsync()));
        observations["MatchesEntryEntryEventTypeMove"] = (
            (object? )(0),
            (object? )(await context.GameEvents.CountAsync(entry => entry.EventType == "Move")));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static async Task PauseLookupAsync(TaskCompletionSource entered, Task release)
    {
        entered.SetResult();
        await release.WaitAsync(TimeSpan.FromSeconds(5));
    }


    private static async Task PlayAsync(
        GameplayTestDatabase database,
        GameSessionConnection connection,
        BoardPosition position)
    {
        await database.AcknowledgeTurnAsync(connection);
        GameActionCommand command = await database.CreateMoveAsync(position);
        await database.Coordinator.ProcessAsync(connection, command, CancellationToken.None);
    }


    private static async Task<GameActionResult[]> ReadActionResultsAsync(
        GameSessionConnection connection,
        int count)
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