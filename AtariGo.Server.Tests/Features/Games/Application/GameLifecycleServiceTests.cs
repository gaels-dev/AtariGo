using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Tests.Features.Rooms.Support;
using AtariGo.Server.Tests.Support;
using AtariGo.Server.Tests.Features.Moderation.Support;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Tests.Features.Games.Application;

[TestClass]
public sealed class GameLifecycleServiceTests
{

    [TestMethod]
    [TestCategory("Integration")]
    public async Task StartPublicGameAsync_TwoGuests_ChangesGameIdAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using SessionConnectionRegistry connections = new SessionConnectionRegistry();
        GameLifecycleService service = CreatePublicLifecycle(database, context, connections);
        PublicMatchStartRequest startRequest = CreatePublicStartRequest();
        long gameId = await service.StartPublicGameAsync(startRequest, CancellationToken.None);
        Game game = await ReadPublicGameAsync(database, gameId);

        Assert.AreNotEqual(database.GameId, gameId);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task StartPublicGameAsync_TwoGuests_ReturnsPublicGameGameTypeAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using SessionConnectionRegistry connections = new SessionConnectionRegistry();
        GameLifecycleService service = CreatePublicLifecycle(database, context, connections);
        PublicMatchStartRequest startRequest = CreatePublicStartRequest();
        long gameId = await service.StartPublicGameAsync(startRequest, CancellationToken.None);
        Game game = await ReadPublicGameAsync(database, gameId);

        Assert.AreEqual("Public", game.GameType);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task StartPublicGameAsync_TwoGuests_LeavesGameRoomIdUnsetAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using SessionConnectionRegistry connections = new SessionConnectionRegistry();
        GameLifecycleService service = CreatePublicLifecycle(database, context, connections);
        PublicMatchStartRequest startRequest = CreatePublicStartRequest();
        long gameId = await service.StartPublicGameAsync(startRequest, CancellationToken.None);
        Game game = await ReadPublicGameAsync(database, gameId);

        Assert.IsNull(game.RoomId);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task StartPublicGameAsync_TwoGuests_ReturnsWaitingGameStateAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using SessionConnectionRegistry connections = new SessionConnectionRegistry();
        GameLifecycleService service = CreatePublicLifecycle(database, context, connections);
        PublicMatchStartRequest startRequest = CreatePublicStartRequest();
        long gameId = await service.StartPublicGameAsync(startRequest, CancellationToken.None);
        Game game = await ReadPublicGameAsync(database, gameId);

        Assert.AreEqual(GameRuntimeState.Waiting, game.State);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task StartPublicGameAsync_TwoGuests_KeepsExpectedGameGamePlayersCountAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using SessionConnectionRegistry connections = new SessionConnectionRegistry();
        GameLifecycleService service = CreatePublicLifecycle(database, context, connections);
        PublicMatchStartRequest startRequest = CreatePublicStartRequest();
        long gameId = await service.StartPublicGameAsync(startRequest, CancellationToken.None);
        Game game = await ReadPublicGameAsync(database, gameId);

        Assert.HasCount(2, game.GamePlayers);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task StartPublicGameAsync_RequestedConfiguration_PersistsGameRulesAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using SessionConnectionRegistry connections = new SessionConnectionRegistry();
        GameLifecycleService service = CreatePublicLifecycle(database, context, connections);
        PublicMatchStartRequest startRequest = CreatePublicStartRequest();

        // Act
        long gameId = await service.StartPublicGameAsync(startRequest, CancellationToken.None);
        Game game = await ReadPublicGameAsync(database, gameId);

        // Assert
        Assert.AreEqual(5, game.GameConfiguration.CaptureGoal);
        Assert.AreEqual(600, game.GameConfiguration.GameTimeSeconds);
        Assert.AreEqual(30, game.GameConfiguration.TurnTimeSeconds);
    }

    [TestMethod]
    [TestCategory("Integration")]
    [DataRow("Black", 1)]
    [DataRow("White", 2)]
    public async Task StartPublicGameAsync_GuestPlayer_PreservesIdentityAndTurnOrderAsync(
        string stoneColor, int expectedOrder)
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using SessionConnectionRegistry connections = new SessionConnectionRegistry();
        GameLifecycleService service = CreatePublicLifecycle(database, context, connections);
        PublicMatchStartRequest startRequest = CreatePublicStartRequest();
        Guid? expectedGuestId = startRequest.WhitePlayer.GuestIdentityId;
        if (stoneColor == "Black")
        {
            expectedGuestId = startRequest.BlackPlayer.GuestIdentityId;
        }

        // Act
        long gameId = await service.StartPublicGameAsync(startRequest, CancellationToken.None);
        Game game = await ReadPublicGameAsync(database, gameId);
        GamePlayer player = game.GamePlayers.Single(current => current.StoneColor == stoneColor);

        // Assert
        Assert.AreEqual(expectedGuestId, player.GuestIdentityId);
        Assert.AreEqual((byte)expectedOrder, player.TurnOrder);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task StartPublicGameAsync_SavedGame_RegistersInitialConnectionDeadlineAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using SessionConnectionRegistry connections = new SessionConnectionRegistry();
        GameLifecycleService service = CreatePublicLifecycle(database, context, connections);
        DateTime expectedDeadline = database.Time.GetUtcNow().UtcDateTime
            .AddSeconds(GameRuntimeState.ConnectionGraceSeconds);

        // Act
        long gameId = await service.StartPublicGameAsync(
            CreatePublicStartRequest(), CancellationToken.None);
        Game game = await ReadPublicGameAsync(database, gameId);
        GameRuntimeState? progress = database.Registry.GetProgress(gameId, game.StateVersion);

        // Assert
        Assert.AreEqual(expectedDeadline, progress?.DeadlineUtc);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public async Task StartPublicGameAsync_SuspendedPlayer_ThrowsAccountSuspendedExceptionAsync()
    {
        using FailedPersistenceScenario scenario = new FailedPersistenceScenario();
        GameLifecycleService service = scenario.CreateLifecycle(true);
        PublicMatchStartRequest startRequest = new PublicMatchStartRequest(
            new MatchmakingPlayer { PlayerKey = "user:1", UserId = 1 },
            CreatePublicStartRequest().WhitePlayer,
            new LobbyConfiguration(5, 600, 30));
        Task<long> starting = service.StartPublicGameAsync(startRequest, CancellationToken.None);

        await Assert.ThrowsExactlyAsync<AccountSuspendedException>(() => starting);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public async Task
    StartPublicGameAsync_SuspendedPlayer_PreservesExpectedScenarioContextSaveCountAsync()
    {
        using FailedPersistenceScenario scenario = new FailedPersistenceScenario();
        GameLifecycleService service = scenario.CreateLifecycle(true);
        PublicMatchStartRequest startRequest = new PublicMatchStartRequest(
            new MatchmakingPlayer { PlayerKey = "user:1", UserId = 1 },
            CreatePublicStartRequest().WhitePlayer,
            new LobbyConfiguration(5, 600, 30));
        Task<long> starting = service.StartPublicGameAsync(startRequest, CancellationToken.None);
        await TestExceptionCapture.CaptureAsync<AccountSuspendedException>(() => starting);

        Assert.AreEqual(0, scenario.Context.SaveCount);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public async Task
    StartPublicGameAsync_SuspendedPlayer_LeavesScenarioContextChangeTrackerEntriesEmptyAsync()
    {
        using FailedPersistenceScenario scenario = new FailedPersistenceScenario();
        GameLifecycleService service = scenario.CreateLifecycle(true);
        PublicMatchStartRequest startRequest = new PublicMatchStartRequest(
            new MatchmakingPlayer { PlayerKey = "user:1", UserId = 1 },
            CreatePublicStartRequest().WhitePlayer,
            new LobbyConfiguration(5, 600, 30));
        Task<long> starting = service.StartPublicGameAsync(startRequest, CancellationToken.None);
        await TestExceptionCapture.CaptureAsync<AccountSuspendedException>(() => starting);

        Assert.IsEmpty(scenario.Context.ChangeTracker.Entries().ToArray());
    }

    [TestMethod]
    [TestCategory("Unit")]
    public async Task StartGameAsync_SuspendedParticipant_ReleasesRoomReservationAsync()
    {
        // Arrange
        using FailedPersistenceScenario scenario = new FailedPersistenceScenario();
        PrivateRoom room = CreateRoomWithOpponent(scenario.Rooms);
        GameLifecycleService service = scenario.CreateLifecycle(true);
        RoomStartRequest startRequest = new RoomStartRequest(
            room.RoomId, room.Version, room.Host.UserId);

        // Act
        RoomOperationResult result = await service.StartGameAsync(
            startRequest, CancellationToken.None);
        RoomStartRequest retryRequest = startRequest with { ExpectedVersion = room.Version + 1 };
        RoomStartReservationResult retry = scenario.Rooms.ReserveStart(retryRequest);
        scenario.Rooms.CancelStart(retry.Reservation!);

        // Assert
        Assert.AreEqual(RoomOperationStatus.AccountRestricted, result.Status);
        Assert.AreEqual(0, scenario.Context.SaveCount);
        Assert.AreEqual(RoomOperationStatus.Success, retry.Status);
        Assert.AreEqual(room with
        {
            Notice = PrivateRoomNotice.ParticipantSuspended,
            Version = room.Version + 1
        }, retry.Room);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public async Task StartGameAsync_PersistenceFails_ProvidesFailureAsync()
    {
        using FailedPersistenceScenario scenario = new FailedPersistenceScenario();
        PrivateRoom room = CreateRoomWithOpponent(scenario.Rooms);
        GameLifecycleService service = scenario.CreateLifecycle();
        RoomStartRequest startRequest = new RoomStartRequest(
            room.RoomId,
            room.Version,
            room.Host.UserId);
        InvalidOperationException? failure = null;
        try
        {
            await service.StartGameAsync(startRequest, CancellationToken.None);
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        RoomStartReservationResult retry = scenario.Rooms.ReserveStart(startRequest);
        scenario.Rooms.CancelStart(retry.Reservation!);

        Assert.IsNotNull(failure);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public async Task
    StartGameAsync_PersistenceFails_PreservesExpectedScenarioContextSaveCountAsync()
    {
        using FailedPersistenceScenario scenario = new FailedPersistenceScenario();
        PrivateRoom room = CreateRoomWithOpponent(scenario.Rooms);
        GameLifecycleService service = scenario.CreateLifecycle();
        RoomStartRequest startRequest = new RoomStartRequest(
            room.RoomId,
            room.Version,
            room.Host.UserId);
        InvalidOperationException? failure = null;
        try
        {
            await service.StartGameAsync(startRequest, CancellationToken.None);
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        RoomStartReservationResult retry = scenario.Rooms.ReserveStart(startRequest);
        scenario.Rooms.CancelStart(retry.Reservation!);

        Assert.AreEqual(1, scenario.Context.SaveCount);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public async Task
    StartGameAsync_PersistenceFails_LeavesScenarioContextChangeTrackerEntriesEmptyAsync()
    {
        using FailedPersistenceScenario scenario = new FailedPersistenceScenario();
        PrivateRoom room = CreateRoomWithOpponent(scenario.Rooms);
        GameLifecycleService service = scenario.CreateLifecycle();
        RoomStartRequest startRequest = new RoomStartRequest(
            room.RoomId,
            room.Version,
            room.Host.UserId);
        InvalidOperationException? failure = null;
        try
        {
            await service.StartGameAsync(startRequest, CancellationToken.None);
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        RoomStartReservationResult retry = scenario.Rooms.ReserveStart(startRequest);
        scenario.Rooms.CancelStart(retry.Reservation!);

        Assert.IsEmpty(scenario.Context.ChangeTracker.Entries().ToArray());
    }

    [TestMethod]
    [TestCategory("Unit")]
    public async Task StartGameAsync_PersistenceFails_ReturnsSuccessRetryStatusAsync()
    {
        using FailedPersistenceScenario scenario = new FailedPersistenceScenario();
        PrivateRoom room = CreateRoomWithOpponent(scenario.Rooms);
        GameLifecycleService service = scenario.CreateLifecycle();
        RoomStartRequest startRequest = new RoomStartRequest(
            room.RoomId,
            room.Version,
            room.Host.UserId);
        InvalidOperationException? failure = null;
        try
        {
            await service.StartGameAsync(startRequest, CancellationToken.None);
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        RoomStartReservationResult retry = scenario.Rooms.ReserveStart(startRequest);
        scenario.Rooms.CancelStart(retry.Reservation!);

        Assert.AreEqual(RoomOperationStatus.Success, retry.Status);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public async Task StartGameAsync_PersistenceFails_PreservesExpectedRetryRoomAsync()
    {
        using FailedPersistenceScenario scenario = new FailedPersistenceScenario();
        PrivateRoom room = CreateRoomWithOpponent(scenario.Rooms);
        GameLifecycleService service = scenario.CreateLifecycle();
        RoomStartRequest startRequest = new RoomStartRequest(
            room.RoomId,
            room.Version,
            room.Host.UserId);
        InvalidOperationException? failure = null;
        try
        {
            await service.StartGameAsync(startRequest, CancellationToken.None);
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        RoomStartReservationResult retry = scenario.Rooms.ReserveStart(startRequest);
        scenario.Rooms.CancelStart(retry.Reservation!);

        Assert.AreEqual(room, retry.Room);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task StartGameAsync_ConfirmationFails_KeepsSavedGameUnpublishedAsync()
    {
        // Arrange
        await using PrivateGameStartTestContext scenario =
            await PrivateGameStartTestContext.CreateAsync();

        // Act
        PrivateGameConfirmationException failure = await scenario.SaveUnconfirmedGameAsync();
        Game saved = await scenario.ReadSavedGameAsync();
        GameRuntimeState? progress = scenario.Database.Registry.GetProgress(
            saved.GameId, saved.StateVersion);

        // Assert
        Assert.AreEqual(saved.GameId, failure.GameId);
        Assert.AreEqual(GameRuntimeState.Waiting, saved.State);
        Assert.IsNull(progress);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task StartGameAsync_ConfirmationRetry_PublishesSameSavedGameAsync()
    {
        // Arrange
        await using PrivateGameStartTestContext scenario =
            await PrivateGameStartTestContext.CreateAsync();
        PrivateGameConfirmationException failure = await scenario.SaveUnconfirmedGameAsync();
        scenario.Database.Time.Advance(TimeSpan.FromSeconds(15));
        scenario.ConfirmationService.FailConfirmation = false;
        await using AtariGoDbContext retryContext = scenario.Database.CreateContext();
        GameLifecycleService service = scenario.CreateLifecycle(retryContext);
        DateTime expectedDeadline = scenario.Database.Time.GetUtcNow().UtcDateTime
            .AddSeconds(GameRuntimeState.ConnectionGraceSeconds);

        // Act
        RoomOperationResult completed = await service.StartGameAsync(
            scenario.StartRequest, CancellationToken.None);
        Game saved = await scenario.ReadSavedGameAsync();
        GameRuntimeState? progress = scenario.Database.Registry.GetProgress(
            saved.GameId, saved.StateVersion);

        // Assert
        Assert.AreEqual(RoomOperationStatus.Success, completed.Status);
        Assert.AreEqual(failure.GameId, completed.Room?.GameId);
        Assert.AreEqual(failure.GameId, saved.GameId);
        Assert.AreEqual(expectedDeadline, progress?.DeadlineUtc);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task ReserveExpiredStarts_RecoveryStillValid_AllowsRetryWithoutExpiryAsync()
    {
        // Arrange
        await using PrivateGameStartTestContext scenario =
            await PrivateGameStartTestContext.CreateAsync();
        PrivateGameConfirmationException failure = await scenario.SaveUnconfirmedGameAsync();
        scenario.Database.Time.Advance(TimeSpan.FromSeconds(29));

        // Act
        int expiredCount = scenario.Rooms.ReserveExpiredStarts().Count;
        RoomStartReservationResult retry = scenario.Rooms.ReserveStart(scenario.StartRequest);
        scenario.Rooms.CancelStart(retry.Reservation!);

        // Assert
        Assert.AreEqual(0, expiredCount);
        Assert.AreEqual(failure.GameId, retry.Reservation?.SavedGameId);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task ReserveExpiredStarts_RecoveryExpired_ClaimsSavedStartExclusivelyAsync()
    {
        // Arrange
        await using PrivateGameStartTestContext scenario =
            await PrivateGameStartTestContext.CreateAsync();
        PrivateGameConfirmationException failure = await scenario.SaveUnconfirmedGameAsync();
        scenario.Database.Time.Advance(TimeSpan.FromSeconds(30));

        // Act
        RoomStartReservation cancellation = scenario.Rooms.ReserveExpiredStarts().Single();
        RoomOperationStatus competing = scenario.Rooms.ReserveStart(scenario.StartRequest).Status;

        // Assert
        Assert.AreEqual(failure.GameId, cancellation.SavedGameId);
        Assert.AreEqual(RoomOperationStatus.StartInProgress, competing);
    }

    private static GameLifecycleService CreatePublicLifecycle(GameplayTestDatabase database,
        AtariGoDbContext context, SessionConnectionRegistry connections)
    {
        RoomsService rooms = new RoomsService(database.Time, connections,
            NullLogger<RoomsService>.Instance);
        return new GameLifecycleService(rooms, context, database.Time,
            new AllowAllAccountSanctionService(), database.Registry);
    }

    private static PublicMatchStartRequest CreatePublicStartRequest()
    {
        Guid blackId = Guid.NewGuid();
        Guid whiteId = Guid.NewGuid();
        return new PublicMatchStartRequest(
            new MatchmakingPlayer
            {
                PlayerKey = blackId.ToString(), GuestName = "Black guest", GuestIdentityId = blackId
            },
            new MatchmakingPlayer
            {
                PlayerKey = whiteId.ToString(), GuestName = "White guest", GuestIdentityId = whiteId
            },
            new LobbyConfiguration(5, 600, 30));
    }

    private static async Task<Game> ReadPublicGameAsync(GameplayTestDatabase database, long gameId)
    {
        await using AtariGoDbContext context = database.CreateContext();
        return await context.Games.AsNoTracking().Include(game => game.GameConfiguration)
            .Include(game => game.GamePlayers).SingleAsync(game => game.GameId == gameId);
    }

    private static PrivateRoom CreateRoomWithOpponent(RoomsService service)
    {
        RoomOperationResult created = service.CreatePrivateRoom(new LobbyParticipant(1, "Host"),
            new LobbyConfiguration(5, 600, 30));
        return service.JoinRoom(new LobbyParticipant(2, "Opponent"),
            new RoomLocator(0, created.Room!.InvitationCode)).Room!;
    }

    private sealed class FailedPersistenceScenario : IDisposable
    {
        private readonly GameOperationGate _operations;
        private readonly SessionConnectionRegistry _connections;
        private readonly ManualTimeProvider _time;

        public FailedPersistenceScenario()
        {
            _time = new ManualTimeProvider();
            _connections = new SessionConnectionRegistry();
            _operations = new GameOperationGate();
            DbContextOptions<AtariGoDbContext> options =
                new DbContextOptionsBuilder<AtariGoDbContext>()
                    .UseSqlite("Data Source=:memory:").Options;
            Context = new FailingAtariGoDbContext(options);
            Rooms = new RoomsService(_time, _connections, NullLogger<RoomsService>.Instance);
        }

        public FailingAtariGoDbContext Context { get; }

        public RoomsService Rooms { get; }

        public GameLifecycleService CreateLifecycle(bool suspended = false)
        {
            return new GameLifecycleService(Rooms, Context, _time,
                new AllowAllAccountSanctionService { IsSuspended = suspended },
                new GameSessionRegistry(_time, _operations));
        }

        public void Dispose()
        {
            using GameOperationGate operations = _operations;
            using SessionConnectionRegistry connections = _connections;
            Context.Dispose();
        }
    }

    private sealed class FailingAtariGoDbContext : AtariGoDbContext
    {
        public FailingAtariGoDbContext(DbContextOptions<AtariGoDbContext> options)
            : base(options)
        {
        }

        public int SaveCount { get; private set; }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            throw new InvalidOperationException("Simulated persistence failure.");
        }
    }
}
