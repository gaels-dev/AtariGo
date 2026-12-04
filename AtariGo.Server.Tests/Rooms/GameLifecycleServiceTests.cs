using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Games.Sessions;
using AtariGo.Server.Application.Matchmaking;
using AtariGo.Server.Application.Reports;
using AtariGo.Server.Application.Rooms;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Tests.Games;
using AtariGo.Server.Tests.Reports;

namespace AtariGo.Server.Tests.Rooms;
[TestClass]
[TestCategory("Unit")]
public sealed class GameLifecycleServiceTests
{
    [TestMethod]
    public async Task StartPublicGameAsync_TwoGuests_AreNotEqualGameIdAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        RoomsService rooms = new RoomsService(
            database.Time,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        using var operations = new GameOperationGate();
        GameLifecycleService service = new GameLifecycleService(
            rooms,
            context,
            database.Time,
            new AllowAllAccountSanctionService(),
            database.Registry);
        Guid blackId = Guid.NewGuid();
        Guid whiteId = Guid.NewGuid();
        PublicMatchStartRequest request = new PublicMatchStartRequest(
            new MatchmakingPlayer {
                PlayerKey = blackId.ToString(),
                GuestName = "Black guest",
                GuestIdentityId = blackId },
            new MatchmakingPlayer {
                PlayerKey = whiteId.ToString(),
                GuestName = "White guest",
                GuestIdentityId = whiteId },
            new LobbyConfiguration(5, 600, 30));
        long gameId = await service.StartPublicGameAsync(request, CancellationToken.None);
        await using AtariGoDbContext verification = database.CreateContext();
        Game game = await verification.Games.AsNoTracking().Include(
            current => current.GameConfiguration).Include(
                current => current.GamePlayers).SingleAsync(
                current => current.GameId == gameId);
        Assert.AreNotEqual(database.GameId, gameId);
        _ = database.Registry.GetProgress(gameId, game.StateVersion);
        {
            _ = database.Time.GetUtcNow().UtcDateTime.AddSeconds(120);
            _ = database.Registry.GetProgress(gameId, game.StateVersion)!.DeadlineUtc;
        }

        GamePlayer black = game.GamePlayers.Single(player => player.StoneColor == "Black");
        GamePlayer white = game.GamePlayers.Single(player => player.StoneColor == "White");
    }


    [TestMethod]
    [DataRow("MatchesGameGameType")]
    [DataRow("MatchesGameState")]
    [DataRow("MatchesGameGameConfigurationCaptureGoal")]
    [DataRow("MatchesGameGameConfigurationGameTimeSeconds")]
    [DataRow("MatchesGameGameConfigurationTurnTimeSeconds")]
    [DataRow("MatchesGameIdGameStateVersionDeadlineUtc")]
    [DataRow("MatchesGameGamePlayersCount")]
    [DataRow("MatchesBlackGuestIdentityId")]
    [DataRow("MatchesWhiteGuestIdentityId")]
    [DataRow("MatchesBlackTurnOrder")]
    [DataRow("MatchesWhiteTurnOrder")]
    public async Task StartPublicGameAsync_TwoGuests_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        RoomsService rooms = new RoomsService(
            database.Time,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        using var operations = new GameOperationGate();
        GameLifecycleService service = new GameLifecycleService(
            rooms,
            context,
            database.Time,
            new AllowAllAccountSanctionService(),
            database.Registry);
        Guid blackId = Guid.NewGuid();
        Guid whiteId = Guid.NewGuid();
        PublicMatchStartRequest request = new PublicMatchStartRequest(
            new MatchmakingPlayer {
                PlayerKey = blackId.ToString(),
                GuestName = "Black guest",
                GuestIdentityId = blackId },
            new MatchmakingPlayer {
                PlayerKey = whiteId.ToString(),
                GuestName = "White guest",
                GuestIdentityId = whiteId },
            new LobbyConfiguration(5, 600, 30));
        long gameId = await service.StartPublicGameAsync(request, CancellationToken.None);
        await using AtariGoDbContext verification = database.CreateContext();
        Game game = await verification.Games.AsNoTracking().Include(
            current => current.GameConfiguration).Include(
                current => current.GamePlayers).SingleAsync(
                current => current.GameId == gameId);
        observations["MatchesGameGameType"] = ((object? )("Public"), (object? )(game.GameType));
        observations["MatchesGameState"] = (
            (object? )(GameRuntimeState.Waiting),
            (object? )(game.State));
        observations["MatchesGameGameConfigurationCaptureGoal"] = (
            (object? )(5),
            (object? )(int)(game.GameConfiguration.CaptureGoal));
        observations["MatchesGameGameConfigurationGameTimeSeconds"] = (
            (object? )(600),
            (object? )(game.GameConfiguration.GameTimeSeconds));
        observations["MatchesGameGameConfigurationTurnTimeSeconds"] = (
            (object? )(30),
            (object? )(game.GameConfiguration.TurnTimeSeconds));
        _ = database.Registry.GetProgress(gameId, game.StateVersion);
        observations["MatchesGameIdGameStateVersionDeadlineUtc"] = (
            (object? )(database.Time.GetUtcNow().UtcDateTime.AddSeconds(120)),
            (object? )(database.Registry.GetProgress(gameId, game.StateVersion)!.DeadlineUtc));
        observations["MatchesGameGamePlayersCount"] = (
            (object? )(2),
            (object? )(game.GamePlayers.Count));
        GamePlayer black = game.GamePlayers.Single(player => player.StoneColor == "Black");
        GamePlayer white = game.GamePlayers.Single(player => player.StoneColor == "White");
        observations["MatchesBlackGuestIdentityId"] = (
            (object? )(global::System.Guid? )(blackId),
            (object? )(black.GuestIdentityId));
        observations["MatchesWhiteGuestIdentityId"] = (
            (object? )(global::System.Guid? )(whiteId),
            (object? )(white.GuestIdentityId));
        observations["MatchesBlackTurnOrder"] = ((object? )((byte)1), (object? )(black.TurnOrder));
        observations["MatchesWhiteTurnOrder"] = ((object? )((byte)2), (object? )(white.TurnOrder));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task StartPublicGameAsync_TwoGuests_OmitsGameRoomIdAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        RoomsService rooms = new RoomsService(
            database.Time,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        using var operations = new GameOperationGate();
        GameLifecycleService service = new GameLifecycleService(
            rooms,
            context,
            database.Time,
            new AllowAllAccountSanctionService(),
            database.Registry);
        Guid blackId = Guid.NewGuid();
        Guid whiteId = Guid.NewGuid();
        PublicMatchStartRequest request = new PublicMatchStartRequest(
            new MatchmakingPlayer {
                PlayerKey = blackId.ToString(),
                GuestName = "Black guest",
                GuestIdentityId = blackId },
            new MatchmakingPlayer {
                PlayerKey = whiteId.ToString(),
                GuestName = "White guest",
                GuestIdentityId = whiteId },
            new LobbyConfiguration(5, 600, 30));
        long gameId = await service.StartPublicGameAsync(request, CancellationToken.None);
        await using AtariGoDbContext verification = database.CreateContext();
        Game game = await verification.Games.AsNoTracking().Include(
            current => current.GameConfiguration).Include(
                current => current.GamePlayers).SingleAsync(
                current => current.GameId == gameId);
        Assert.IsNull(game.RoomId);
        _ = database.Registry.GetProgress(gameId, game.StateVersion);
        {
            _ = database.Time.GetUtcNow().UtcDateTime.AddSeconds(120);
            _ = database.Registry.GetProgress(gameId, game.StateVersion)!.DeadlineUtc;
        }

        GamePlayer black = game.GamePlayers.Single(player => player.StoneColor == "Black");
        GamePlayer white = game.GamePlayers.Single(player => player.StoneColor == "White");
    }


    [TestMethod]
    public async Task StartPublicGameAsync_TwoGuests_HasGetProgressGameIdGameStateVersionAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        RoomsService rooms = new RoomsService(
            database.Time,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        using var operations = new GameOperationGate();
        GameLifecycleService service = new GameLifecycleService(
            rooms,
            context,
            database.Time,
            new AllowAllAccountSanctionService(),
            database.Registry);
        Guid blackId = Guid.NewGuid();
        Guid whiteId = Guid.NewGuid();
        PublicMatchStartRequest request = new PublicMatchStartRequest(
            new MatchmakingPlayer {
                PlayerKey = blackId.ToString(),
                GuestName = "Black guest",
                GuestIdentityId = blackId },
            new MatchmakingPlayer {
                PlayerKey = whiteId.ToString(),
                GuestName = "White guest",
                GuestIdentityId = whiteId },
            new LobbyConfiguration(5, 600, 30));
        long gameId = await service.StartPublicGameAsync(request, CancellationToken.None);
        await using AtariGoDbContext verification = database.CreateContext();
        Game game = await verification.Games.AsNoTracking().Include(
            current => current.GameConfiguration).Include(
                current => current.GamePlayers).SingleAsync(
                current => current.GameId == gameId);
        Assert.IsNotNull(database.Registry.GetProgress(gameId, game.StateVersion));
        {
            _ = database.Time.GetUtcNow().UtcDateTime.AddSeconds(120);
            _ = database.Registry.GetProgress(gameId, game.StateVersion)!.DeadlineUtc;
        }

        GamePlayer black = game.GamePlayers.Single(player => player.StoneColor == "Black");
        GamePlayer white = game.GamePlayers.Single(player => player.StoneColor == "White");
    }


    [TestMethod]
    public async Task
        StartPublicGameAsync_SuspendedPlayer_ThrowsExactlyAsyncStartPublicGameAsyncRequestCancellationTokenNonAsync()
    {
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlite(
            "Data Source=:memory:").Options;
        await using FailingAtariGoDbContext context = new FailingAtariGoDbContext(options);
        RoomsService rooms = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        using var operations = new GameOperationGate();
        GameLifecycleService service = new GameLifecycleService(
            rooms,
            context,
            TimeProvider.System,
            new AllowAllAccountSanctionService { IsSuspended = true },
            new GameSessionRegistry(TimeProvider.System, operations));
        PublicMatchStartRequest request = new PublicMatchStartRequest(
            new MatchmakingPlayer { PlayerKey = "1", UserId = 1 },
            new MatchmakingPlayer {
                PlayerKey = "guest",
                GuestName = "Guest",
                GuestIdentityId = Guid.NewGuid() },
            new LobbyConfiguration(5, 600, 30));
        await Assert.ThrowsExactlyAsync<AccountSuspendedException>(
            () => service.StartPublicGameAsync(request, CancellationToken.None));
        _ = context.ChangeTracker.Entries().Count();
    }


    [TestMethod]
    public async Task
        StartPublicGameAsync_SuspendedPlayer_MatchesContextChangeTrackerEntriesCountAsync()
    {
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlite(
            "Data Source=:memory:").Options;
        await using FailingAtariGoDbContext context = new FailingAtariGoDbContext(options);
        RoomsService rooms = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        using var operations = new GameOperationGate();
        GameLifecycleService service = new GameLifecycleService(
            rooms,
            context,
            TimeProvider.System,
            new AllowAllAccountSanctionService { IsSuspended = true },
            new GameSessionRegistry(TimeProvider.System, operations));
        PublicMatchStartRequest request = new PublicMatchStartRequest(
            new MatchmakingPlayer { PlayerKey = "1", UserId = 1 },
            new MatchmakingPlayer {
                PlayerKey = "guest",
                GuestName = "Guest",
                GuestIdentityId = Guid.NewGuid() },
            new LobbyConfiguration(5, 600, 30));
        await ExceptionRecorder.RecordAsync<AccountSuspendedException>(
            () => service.StartPublicGameAsync(request, CancellationToken.None));
        Assert.AreEqual(0, context.ChangeTracker.Entries().Count());
    }


    [TestMethod]
    [DataRow("MatchesResultStatus")]
    [DataRow("MatchesRetryStatus")]
    public async Task StartGameAsync_SuspendedParticipant_MatchesExpectedValues(
        string observationName)
    {
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlite(
            "Data Source=:memory:").Options;
        await using var dbContext = new FailingAtariGoDbContext(options);
        var roomsService = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(roomsService);
        var sanctions = new AllowAllAccountSanctionService
        {
            IsSuspended = true
        };
        using var operations = new GameOperationGate();
        var service = new GameLifecycleService(
            roomsService,
            dbContext,
            TimeProvider.System,
            sanctions,
            new GameSessionRegistry(TimeProvider.System, operations));
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        RoomOperationResult result = await service.StartGameAsync(request, CancellationToken.None);
        RoomStartReservationResult retry = roomsService.ReserveStart(request);
        roomsService.CancelStart(retry.Reservation!);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultStatus" => (
                (object? )(RoomOperationStatus.AccountRestricted),
                (object? )(result.Status)),
            "MatchesRetryStatus" => (
                (object? )(RoomOperationStatus.Success),
                (object? )(retry.Status)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task StartGameAsync_SuspendedParticipant_OmitsResultRoomGameId()
    {
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlite(
            "Data Source=:memory:").Options;
        await using var dbContext = new FailingAtariGoDbContext(options);
        var roomsService = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(roomsService);
        var sanctions = new AllowAllAccountSanctionService
        {
            IsSuspended = true
        };
        using var operations = new GameOperationGate();
        var service = new GameLifecycleService(
            roomsService,
            dbContext,
            TimeProvider.System,
            sanctions,
            new GameSessionRegistry(TimeProvider.System, operations));
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        RoomOperationResult result = await service.StartGameAsync(request, CancellationToken.None);
        RoomStartReservationResult retry = roomsService.ReserveStart(request);
        roomsService.CancelStart(retry.Reservation!);
        Assert.IsNull(result.Room?.GameId);
    }


    [TestMethod]
    public async Task
        StartGameAsync_PersistenceFails_ThrowsExactlyAsyncStartGameAsyncRequestCancellationTokenNoneAsync()
    {
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlite(
            "Data Source=:memory:").Options;
        await using var dbContext = new FailingAtariGoDbContext(options);
        var roomsService = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(roomsService);
        using var operations = new GameOperationGate();
        var service = new GameLifecycleService(
            roomsService,
            dbContext,
            TimeProvider.System,
            new AllowAllAccountSanctionService(),
            new GameSessionRegistry(TimeProvider.System, operations));
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => service.StartGameAsync(request, CancellationToken.None));
        RoomStartReservationResult retry = roomsService.ReserveStart(request);
        roomsService.CancelStart(retry.Reservation!);
        _ = dbContext.ChangeTracker.Entries().Count();
    }


    [TestMethod]
    [DataRow("MatchesDbContextChangeTrackerEntriesCount")]
    [DataRow("MatchesRetryStatus")]
    [DataRow("MatchesRetryRoom")]
    public async Task StartGameAsync_PersistenceFails_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlite(
            "Data Source=:memory:").Options;
        await using var dbContext = new FailingAtariGoDbContext(options);
        var roomsService = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(roomsService);
        using var operations = new GameOperationGate();
        var service = new GameLifecycleService(
            roomsService,
            dbContext,
            TimeProvider.System,
            new AllowAllAccountSanctionService(),
            new GameSessionRegistry(TimeProvider.System, operations));
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        await ExceptionRecorder.RecordAsync<InvalidOperationException>(
            () => service.StartGameAsync(request, CancellationToken.None));
        RoomStartReservationResult retry = roomsService.ReserveStart(request);
        roomsService.CancelStart(retry.Reservation!);
        observations["MatchesDbContextChangeTrackerEntriesCount"] = (
            (object? )(0),
            (object? )(dbContext.ChangeTracker.Entries().Count()));
        observations["MatchesRetryStatus"] = (
            (object? )(RoomOperationStatus.Success),
            (object? )(retry.Status));
        observations["MatchesRetryRoom"] = ((object? )(room), (object? )(retry.Room));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [TestCategory("Integration")]
    public async Task
        StartGameAsync_ConfirmationFails_ThrowsAsyncStartGameAsyncRequestCancellationTokenNoneAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedPrivatePlayersAsync(context, database.Time.GetUtcNow().UtcDateTime);
        using var connections = new SessionConnectionRegistry();
        var rooms = new RoomsService(database.Time, connections, NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(rooms);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        var failingRooms = new FailingRoomConfirmationService(rooms);
        var service = new GameLifecycleService(
            failingRooms,
            context,
            database.Time,
            new AllowAllAccountSanctionService(),
            database.Registry);
        PrivateGameConfirmationException failure = await Assert.ThrowsAsync<PrivateGameConfirmationException>(
            () => service.StartGameAsync(request, CancellationToken.None));
        Game saved = await QueryPrivateGameAsync(context);
        GameRuntimeState? pendingProgress = database.Registry.GetProgress(
            saved.GameId,
            saved.StateVersion);
        database.Time.Advance(TimeSpan.FromSeconds(15));
        failingRooms.FailConfirmation = false;
        await using AtariGoDbContext retryContext = database.CreateContext();
        var retry = new GameLifecycleService(
            failingRooms,
            retryContext,
            database.Time,
            new AllowAllAccountSanctionService(),
            database.Registry);
        RoomOperationResult completed = await retry.StartGameAsync(request, CancellationToken.None);
        _ = (await QueryPrivateGameAsync(retryContext)).GameId;
        DateTime deadline = database.Time.GetUtcNow().UtcDateTime.AddSeconds(
            GameRuntimeState.ConnectionGraceSeconds);
        _ = database.Registry.GetProgress(saved.GameId, saved.StateVersion)?.DeadlineUtc;
    }


    [TestMethod]
    [TestCategory("Integration")]
    [DataRow("MatchesFailureGameId")]
    [DataRow("MatchesCompletedStatus")]
    [DataRow("MatchesCompletedRoomGameId")]
    [DataRow("MatchesQueryPrivateGameAsyncRetryContextGameId")]
    [DataRow("MatchesGameIdSavedStateVersionDeadlineUtc")]
    public async Task StartGameAsync_ConfirmationFails_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedPrivatePlayersAsync(context, database.Time.GetUtcNow().UtcDateTime);
        using var connections = new SessionConnectionRegistry();
        var rooms = new RoomsService(database.Time, connections, NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(rooms);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        var failingRooms = new FailingRoomConfirmationService(rooms);
        var service = new GameLifecycleService(
            failingRooms,
            context,
            database.Time,
            new AllowAllAccountSanctionService(),
            database.Registry);
        PrivateGameConfirmationException failure = await ExceptionRecorder.RecordAsync<PrivateGameConfirmationException>(
            () => service.StartGameAsync(request, CancellationToken.None));
        Game saved = await QueryPrivateGameAsync(context);
        GameRuntimeState? pendingProgress = database.Registry.GetProgress(
            saved.GameId,
            saved.StateVersion);
        database.Time.Advance(TimeSpan.FromSeconds(15));
        failingRooms.FailConfirmation = false;
        await using AtariGoDbContext retryContext = database.CreateContext();
        var retry = new GameLifecycleService(
            failingRooms,
            retryContext,
            database.Time,
            new AllowAllAccountSanctionService(),
            database.Registry);
        RoomOperationResult completed = await retry.StartGameAsync(request, CancellationToken.None);
        observations["MatchesFailureGameId"] = (
            (object? )(saved.GameId),
            (object? )(failure.GameId));
        observations["MatchesCompletedStatus"] = (
            (object? )(RoomOperationStatus.Success),
            (object? )(completed.Status));
        observations["MatchesCompletedRoomGameId"] = (
            (object? )(long? )(saved.GameId),
            (object? )(completed.Room?.GameId));
        observations["MatchesQueryPrivateGameAsyncRetryContextGameId"] = (
            (object? )(saved.GameId),
            (object? )((await QueryPrivateGameAsync(retryContext)).GameId));
        DateTime deadline = database.Time.GetUtcNow().UtcDateTime.AddSeconds(
            GameRuntimeState.ConnectionGraceSeconds);
        observations["MatchesGameIdSavedStateVersionDeadlineUtc"] = (
            (object? )(global::System.DateTime? )(deadline),
            (object? )(database.Registry.GetProgress(
                saved.GameId,
                saved.StateVersion)?.DeadlineUtc));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [TestCategory("Integration")]
    public async Task StartGameAsync_ConfirmationFails_OmitsPendingProgressAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedPrivatePlayersAsync(context, database.Time.GetUtcNow().UtcDateTime);
        using var connections = new SessionConnectionRegistry();
        var rooms = new RoomsService(database.Time, connections, NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(rooms);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        var failingRooms = new FailingRoomConfirmationService(rooms);
        var service = new GameLifecycleService(
            failingRooms,
            context,
            database.Time,
            new AllowAllAccountSanctionService(),
            database.Registry);
        PrivateGameConfirmationException failure = await ExceptionRecorder.RecordAsync<PrivateGameConfirmationException>(
            () => service.StartGameAsync(request, CancellationToken.None));
        Game saved = await QueryPrivateGameAsync(context);
        GameRuntimeState? pendingProgress = database.Registry.GetProgress(
            saved.GameId,
            saved.StateVersion);
        database.Time.Advance(TimeSpan.FromSeconds(15));
        failingRooms.FailConfirmation = false;
        await using AtariGoDbContext retryContext = database.CreateContext();
        var retry = new GameLifecycleService(
            failingRooms,
            retryContext,
            database.Time,
            new AllowAllAccountSanctionService(),
            database.Registry);
        RoomOperationResult completed = await retry.StartGameAsync(request, CancellationToken.None);
        Assert.IsNull(pendingProgress);
        _ = (await QueryPrivateGameAsync(retryContext)).GameId;
        DateTime deadline = database.Time.GetUtcNow().UtcDateTime.AddSeconds(
            GameRuntimeState.ConnectionGraceSeconds);
        _ = database.Registry.GetProgress(saved.GameId, saved.StateVersion)?.DeadlineUtc;
    }


    [TestMethod]
    [TestCategory("Integration")]
    [DataRow(false, PrivateRoomNotice.StartExpired)]
    [DataRow(true, PrivateRoomNotice.SavedStartDisconnected)]
    public async Task
        StartGameAsync_RecoveryEnds_ThrowsAsyncStartGameAsyncRequestCancellationTokenNoneAsync(
        bool playerDisconnects,
        PrivateRoomNotice expectedNotice)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedPrivatePlayersAsync(context, database.Time.GetUtcNow().UtcDateTime);
        using var connections = new SessionConnectionRegistry();
        var rooms = new RoomsService(database.Time, connections, NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(rooms);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        var failingRooms = new FailingRoomConfirmationService(rooms);
        var service = new GameLifecycleService(
            failingRooms,
            context,
            database.Time,
            new AllowAllAccountSanctionService(),
            database.Registry);
        await Assert.ThrowsAsync<PrivateGameConfirmationException>(
            () => service.StartGameAsync(request, CancellationToken.None));
        Game saved = await QueryPrivateGameAsync(context);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var observation = new RoomObservation(room.Host.UserId, room.RoomId, 0);
        await using IAsyncEnumerator<RoomOperationResult> observer = rooms.WatchRoomAsync(
            observation,
            timeout.Token).GetAsyncEnumerator();
        _ = await observer.MoveNextAsync();
        database.Time.Advance(TimeSpan.FromSeconds(29));
        int expiredEarly = rooms.ReserveExpiredStarts().Count;
        RoomStartReservation retry = rooms.ReserveStart(request).Reservation!;
        rooms.CancelStart(retry);
        if (playerDisconnects)
        {
            rooms.PlayerDisconnected(room.Opponent!.UserId);
        }
        else
        {
            database.Time.Advance(TimeSpan.FromSeconds(1));
        }

        RoomStartReservation cancellation = rooms.ReserveExpiredStarts().Single();
        RoomOperationStatus competing = rooms.ReserveStart(request).Status;
        await database.Coordinator.CancelUnconfirmedPrivateGameAsync(
            saved.GameId,
            CancellationToken.None);
        rooms.CloseCancelledStart(cancellation);
        _ = (await QueryPrivateGameAsync(context)).State;
        _ = rooms.ReserveStart(request).Status;
        _ = await observer.MoveNextAsync();
    }


    [TestMethod]
    [TestCategory("Integration")]
    [DataRow(false, PrivateRoomNotice.StartExpired, "AcceptsObserverMoveNextAsync")]
    [DataRow(true, PrivateRoomNotice.SavedStartDisconnected, "AcceptsObserverMoveNextAsync")]
    [DataRow(false, PrivateRoomNotice.StartExpired, "AcceptsObserverMoveNextAsync2")]
    [DataRow(true, PrivateRoomNotice.SavedStartDisconnected, "AcceptsObserverMoveNextAsync2")]
    [DataRow(false, PrivateRoomNotice.StartExpired, "AcceptsObserverCurrentRoomIsClosed")]
    [DataRow(true, PrivateRoomNotice.SavedStartDisconnected, "AcceptsObserverCurrentRoomIsClosed")]
    public async Task StartGameAsync_RecoveryEnds_AcceptsExpectedConditionsAsync(
        bool playerDisconnects,
        PrivateRoomNotice expectedNotice,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedPrivatePlayersAsync(context, database.Time.GetUtcNow().UtcDateTime);
        using var connections = new SessionConnectionRegistry();
        var rooms = new RoomsService(database.Time, connections, NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(rooms);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        var failingRooms = new FailingRoomConfirmationService(rooms);
        var service = new GameLifecycleService(
            failingRooms,
            context,
            database.Time,
            new AllowAllAccountSanctionService(),
            database.Registry);
        await ExceptionRecorder.RecordAsync<PrivateGameConfirmationException>(
            () => service.StartGameAsync(request, CancellationToken.None));
        Game saved = await QueryPrivateGameAsync(context);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var observation = new RoomObservation(room.Host.UserId, room.RoomId, 0);
        await using IAsyncEnumerator<RoomOperationResult> observer = rooms.WatchRoomAsync(
            observation,
            timeout.Token).GetAsyncEnumerator();
        observations["AcceptsObserverMoveNextAsync"] = await observer.MoveNextAsync();
        database.Time.Advance(TimeSpan.FromSeconds(29));
        int expiredEarly = rooms.ReserveExpiredStarts().Count;
        RoomStartReservation retry = rooms.ReserveStart(request).Reservation!;
        rooms.CancelStart(retry);
        if (playerDisconnects)
        {
            rooms.PlayerDisconnected(room.Opponent!.UserId);
        }
        else
        {
            database.Time.Advance(TimeSpan.FromSeconds(1));
        }

        RoomStartReservation cancellation = rooms.ReserveExpiredStarts().Single();
        RoomOperationStatus competing = rooms.ReserveStart(request).Status;
        await database.Coordinator.CancelUnconfirmedPrivateGameAsync(
            saved.GameId,
            CancellationToken.None);
        rooms.CloseCancelledStart(cancellation);
        _ = (await QueryPrivateGameAsync(context)).State;
        _ = rooms.ReserveStart(request).Status;
        observations["AcceptsObserverMoveNextAsync2"] = await observer.MoveNextAsync();
        observations["AcceptsObserverCurrentRoomIsClosed"] = observer.Current.Room?.IsClosed;
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [TestCategory("Integration")]
    [DataRow(false, PrivateRoomNotice.StartExpired, "MatchesExpiredEarly")]
    [DataRow(true, PrivateRoomNotice.SavedStartDisconnected, "MatchesExpiredEarly")]
    [DataRow(false, PrivateRoomNotice.StartExpired, "MatchesCancellationSavedGameId")]
    [DataRow(true, PrivateRoomNotice.SavedStartDisconnected, "MatchesCancellationSavedGameId")]
    [DataRow(false, PrivateRoomNotice.StartExpired, "MatchesCompeting")]
    [DataRow(true, PrivateRoomNotice.SavedStartDisconnected, "MatchesCompeting")]
    [DataRow(false, PrivateRoomNotice.StartExpired, "MatchesQueryPrivateGameAsyncContextState")]
    [DataRow(
        true,
        PrivateRoomNotice.SavedStartDisconnected,
        "MatchesQueryPrivateGameAsyncContextState")]
    [DataRow(false, PrivateRoomNotice.StartExpired, "MatchesRoomsReserveStartRequestStatus")]
    [DataRow(
        true,
        PrivateRoomNotice.SavedStartDisconnected,
        "MatchesRoomsReserveStartRequestStatus")]
    [DataRow(false, PrivateRoomNotice.StartExpired, "MatchesObserverCurrentRoomNotice")]
    [DataRow(true, PrivateRoomNotice.SavedStartDisconnected, "MatchesObserverCurrentRoomNotice")]
    public async Task StartGameAsync_RecoveryEnds_MatchesExpectedValuesAsync(
        bool playerDisconnects,
        PrivateRoomNotice expectedNotice,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedPrivatePlayersAsync(context, database.Time.GetUtcNow().UtcDateTime);
        using var connections = new SessionConnectionRegistry();
        var rooms = new RoomsService(database.Time, connections, NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(rooms);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        var failingRooms = new FailingRoomConfirmationService(rooms);
        var service = new GameLifecycleService(
            failingRooms,
            context,
            database.Time,
            new AllowAllAccountSanctionService(),
            database.Registry);
        await ExceptionRecorder.RecordAsync<PrivateGameConfirmationException>(
            () => service.StartGameAsync(request, CancellationToken.None));
        Game saved = await QueryPrivateGameAsync(context);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var observation = new RoomObservation(room.Host.UserId, room.RoomId, 0);
        await using IAsyncEnumerator<RoomOperationResult> observer = rooms.WatchRoomAsync(
            observation,
            timeout.Token).GetAsyncEnumerator();
        _ = await observer.MoveNextAsync();
        database.Time.Advance(TimeSpan.FromSeconds(29));
        int expiredEarly = rooms.ReserveExpiredStarts().Count;
        RoomStartReservation retry = rooms.ReserveStart(request).Reservation!;
        rooms.CancelStart(retry);
        if (playerDisconnects)
        {
            rooms.PlayerDisconnected(room.Opponent!.UserId);
        }
        else
        {
            database.Time.Advance(TimeSpan.FromSeconds(1));
        }

        RoomStartReservation cancellation = rooms.ReserveExpiredStarts().Single();
        RoomOperationStatus competing = rooms.ReserveStart(request).Status;
        await database.Coordinator.CancelUnconfirmedPrivateGameAsync(
            saved.GameId,
            CancellationToken.None);
        rooms.CloseCancelledStart(cancellation);
        observations["MatchesExpiredEarly"] = ((object? )(0), (object? )(expiredEarly));
        observations["MatchesCancellationSavedGameId"] = (
            (object? )(long? )(saved.GameId),
            (object? )(cancellation.SavedGameId));
        observations["MatchesCompeting"] = (
            (object? )(RoomOperationStatus.StartInProgress),
            (object? )(competing));
        observations["MatchesQueryPrivateGameAsyncContextState"] = (
            (object? )(GameRuntimeState.Cancelled),
            (object? )((await QueryPrivateGameAsync(context)).State));
        observations["MatchesRoomsReserveStartRequestStatus"] = (
            (object? )(RoomOperationStatus.NotFound),
            (object? )(rooms.ReserveStart(request).Status));
        _ = await observer.MoveNextAsync();
        observations["MatchesObserverCurrentRoomNotice"] = (
            (object? )(global::AtariGo.Server.Application.Rooms.PrivateRoomNotice? )(expectedNotice),
            (object? )(observer.Current.Room?.Notice));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static async Task SeedPrivatePlayersAsync(AtariGoDbContext context, DateTime now)
    {
        context.Users.AddRange(
            new User {
                UserId = 1,
                UserName = "Host",
                Email = "host@example.test",
                State = "Active",
                RegistrationDate = now },
            new User {
                UserId = 2,
                UserName = "Opponent",
                Email = "opponent@example.test",
                State = "Active",
                RegistrationDate = now });
        await context.SaveChangesAsync();
    }


    private static Task<Game> QueryPrivateGameAsync(AtariGoDbContext context)
    {
        return context.Games.AsNoTracking().SingleAsync(game => game.GameType == "Private");
    }


    private static PrivateRoom CreateRoomWithOpponent(RoomsService service)
    {
        RoomOperationResult created = service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"),
            new LobbyConfiguration(5, 600, 30));
        RoomLocator locator = new RoomLocator(0, created.Room!.InvitationCode);
        RoomOperationResult joined = service.JoinRoom(new LobbyParticipant(2, "Opponent"), locator);
        return joined.Room!;
    }


    private sealed class FailingAtariGoDbContext : AtariGoDbContext
    {
        public FailingAtariGoDbContext(DbContextOptions<AtariGoDbContext> options) : base(options)
        {
        }


        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("Simulated persistence failure.");
        }
    }
}