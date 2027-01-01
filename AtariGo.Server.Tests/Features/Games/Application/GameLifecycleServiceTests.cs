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
    private const int RequestedCaptureGoal = 5;
    private const int RequestedGameTimeSeconds = 600;
    private const int RequestedTurnTimeSeconds = 30;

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
    public async Task StartPublicGameAsync_RequestedConfiguration_HasFiveCaptureGoalAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        using SessionConnectionRegistry connections = new SessionConnectionRegistry();
        GameLifecycleService service = CreatePublicLifecycle(database, context, connections);
        PublicMatchStartRequest startRequest = CreatePublicStartRequest();
        long gameId = await service.StartPublicGameAsync(startRequest, CancellationToken.None);
        Game game = await ReadPublicGameAsync(database, gameId);

        Assert.AreEqual(RequestedCaptureGoal, game.GameConfiguration.CaptureGoal);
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
            new LobbyConfiguration(RequestedCaptureGoal, RequestedGameTimeSeconds,
                RequestedTurnTimeSeconds));
        Task<long> starting = service.StartPublicGameAsync(startRequest, CancellationToken.None);

        await Assert.ThrowsExactlyAsync<AccountSuspendedException>(() => starting);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public async Task
    StartGameAsync_SuspendedParticipant_ReturnsAccountRestrictedResultStatusAsync()
    {
        using FailedPersistenceScenario scenario = new FailedPersistenceScenario();
        PrivateRoom room = CreateRoomWithOpponent(scenario.Rooms);
        GameLifecycleService service = scenario.CreateLifecycle(true);
        RoomStartRequest startRequest = new RoomStartRequest(room.RoomId, room.Version,
            room.Host.UserId);
        RoomOperationResult result = await service.StartGameAsync(startRequest,
            CancellationToken.None);

        Assert.AreEqual(RoomOperationStatus.AccountRestricted, result.Status);
    }

    [TestMethod]
    [TestCategory("Unit")]
    public async Task StartGameAsync_PersistenceFails_ReturnsSuccessRetryStatusAsync()
    {
        using FailedPersistenceScenario scenario = new FailedPersistenceScenario();
        PrivateRoom room = CreateRoomWithOpponent(scenario.Rooms);
        GameLifecycleService service = scenario.CreateLifecycle();
        RoomStartRequest startRequest = new RoomStartRequest(room.RoomId, room.Version,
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
    [TestCategory("Integration")]
    public async Task StartGameAsync_ConfirmationRetry_PreservesExpectedGameIdAsync()
    {
        await using PrivateGameStartTestContext scenario =
            await PrivateGameStartTestContext.CreateAsync();
        PrivateGameConfirmationException failure = await scenario.SaveUnconfirmedGameAsync();
        scenario.Database.Time.Advance(TimeSpan.FromSeconds(15));
        scenario.ConfirmationService.FailConfirmation = false;
        await using AtariGoDbContext retryContext = scenario.Database.CreateContext();
        GameLifecycleService service = scenario.CreateLifecycle(retryContext);
        RoomOperationResult completed = await service.StartGameAsync(
            scenario.StartRequest, CancellationToken.None);

        Assert.AreEqual(failure.GameId, completed.Room?.GameId);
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
            new LobbyConfiguration(RequestedCaptureGoal, RequestedGameTimeSeconds,
                RequestedTurnTimeSeconds));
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
            new LobbyConfiguration(RequestedCaptureGoal, RequestedGameTimeSeconds,
                RequestedTurnTimeSeconds));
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
