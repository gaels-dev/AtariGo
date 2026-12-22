using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Games.Sessions;
using AtariGo.Server.Application.Reports;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Tests.Games;
using AtariGo.Server.Tests.Reports;

namespace AtariGo.Server.Tests.Rooms;

[TestClass]
[TestCategory("Unit")]
public sealed class GameLifecycleServiceTests
{
    [TestMethod]
    public async Task StartPublicGameAsync_TwoGuests_PersistsSharedGameAndInitialStateAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        RoomsService rooms = new RoomsService(database.Time,
            new SessionConnectionRegistry(), NullLogger<RoomsService>.Instance);
        using var operations = new GameOperationGate();
        GameLifecycleService service = new GameLifecycleService(rooms, context,
            database.Time, new AllowAllAccountSanctionService(), database.Registry);
        Guid blackId = Guid.NewGuid();
        Guid whiteId = Guid.NewGuid();
        PublicMatchStartRequest request = new PublicMatchStartRequest(
            new MatchmakingPlayer { PlayerKey = blackId.ToString(),
                GuestName = "Black guest", GuestIdentityId = blackId },
            new MatchmakingPlayer { PlayerKey = whiteId.ToString(),
                GuestName = "White guest", GuestIdentityId = whiteId },
            new LobbyConfiguration(5, 600, 30));

        // Act
        long gameId = await service.StartPublicGameAsync(request, CancellationToken.None);
        await using AtariGoDbContext verification = database.CreateContext();
        Game game = await verification.Games.AsNoTracking()
            .Include(current => current.GameConfiguration)
            .Include(current => current.GamePlayers)
            .SingleAsync(current => current.GameId == gameId);

        // Assert
        Assert.AreNotEqual(database.GameId, gameId);
        Assert.AreEqual("Public", game.GameType);
        Assert.IsNull(game.RoomId);
        Assert.AreEqual(GameRuntimeState.Waiting, game.State);
        Assert.AreEqual(5, game.GameConfiguration.CaptureGoal);
        Assert.AreEqual(600, game.GameConfiguration.GameTimeSeconds);
        Assert.AreEqual(30, game.GameConfiguration.TurnTimeSeconds);
        Assert.IsNotNull(database.Registry.GetProgress(gameId, game.StateVersion));
        Assert.AreEqual(database.Time.GetUtcNow().UtcDateTime.AddSeconds(120),
            database.Registry.GetProgress(gameId, game.StateVersion)!.DeadlineUtc);
        Assert.AreEqual(2, game.GamePlayers.Count);
        GamePlayer black = game.GamePlayers.Single(player => player.StoneColor == "Black");
        GamePlayer white = game.GamePlayers.Single(player => player.StoneColor == "White");
        Assert.AreEqual(blackId, black.GuestIdentityId);
        Assert.AreEqual(whiteId, white.GuestIdentityId);
        Assert.AreEqual((byte)1, black.TurnOrder);
        Assert.AreEqual((byte)2, white.TurnOrder);
    }

    [TestMethod]
    public async Task StartPublicGameAsync_SuspendedPlayer_DoesNotPersistGameAsync()
    {
        // Arrange
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>()
            .UseSqlite("Data Source=:memory:").Options;
        await using FailingAtariGoDbContext context = new FailingAtariGoDbContext(options);
        RoomsService rooms = new RoomsService(TimeProvider.System,
            new SessionConnectionRegistry(), NullLogger<RoomsService>.Instance);
        using var operations = new GameOperationGate();
        GameLifecycleService service = new GameLifecycleService(rooms, context,
            TimeProvider.System, new AllowAllAccountSanctionService { IsSuspended = true },
            new GameSessionRegistry(TimeProvider.System, operations));
        PublicMatchStartRequest request = new PublicMatchStartRequest(
            new MatchmakingPlayer { PlayerKey = "1", UserId = 1 },
            new MatchmakingPlayer { PlayerKey = "guest", GuestName = "Guest",
                GuestIdentityId = Guid.NewGuid() },
            new LobbyConfiguration(5, 600, 30));

        // Act
        await Assert.ThrowsExactlyAsync<AccountSuspendedException>(() =>
            service.StartPublicGameAsync(request, CancellationToken.None));

        // Assert
        Assert.AreEqual(0, context.ChangeTracker.Entries().Count());
    }

    [TestMethod]
    public async Task StartGameAsync_SuspendedParticipant_ReleasesRoomReservation()
    {
        // Arrange
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>()
            .UseSqlite("Data Source=:memory:").Options;
        await using var dbContext = new FailingAtariGoDbContext(options);
        var roomsService = new RoomsService(TimeProvider.System,
            new SessionConnectionRegistry(), NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(roomsService);
        var sanctions = new AllowAllAccountSanctionService { IsSuspended = true };
        using var operations = new GameOperationGate();
        var service = new GameLifecycleService(roomsService, dbContext,
            TimeProvider.System, sanctions,
            new GameSessionRegistry(TimeProvider.System, operations));
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);

        // Act
        RoomOperationResult result = await service.StartGameAsync(
            request, CancellationToken.None);
        RoomStartReservationResult retry = roomsService.ReserveStart(request);
        roomsService.CancelStart(retry.Reservation!);

        // Assert
        Assert.AreEqual(RoomOperationStatus.AccountRestricted, result.Status);
        Assert.AreEqual(RoomOperationStatus.Success, retry.Status);
        Assert.IsNull(result.Room?.GameId);
    }

    [TestMethod]
    public async Task StartGameAsync_PersistenceFails_ClearsTrackedGraphAndReleasesRoomAsync()
    {
        // Arrange
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using var dbContext = new FailingAtariGoDbContext(options);
        var roomsService = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(roomsService);
        using var operations = new GameOperationGate();
        var service = new GameLifecycleService(roomsService, dbContext,
            TimeProvider.System, new AllowAllAccountSanctionService(),
            new GameSessionRegistry(TimeProvider.System, operations));
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);

        // Act
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
            service.StartGameAsync(request, CancellationToken.None));
        RoomStartReservationResult retry = roomsService.ReserveStart(request);
        roomsService.CancelStart(retry.Reservation!);

        // Assert
        Assert.AreEqual(0, dbContext.ChangeTracker.Entries().Count());
        Assert.AreEqual(RoomOperationStatus.Success, retry.Status);
        Assert.AreEqual(room, retry.Room);
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task StartGameAsync_ConfirmationFails_RetryPublishesSavedGameAsync()
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedPrivatePlayersAsync(context, database.Time.GetUtcNow().UtcDateTime);
        using var connections = new SessionConnectionRegistry();
        var rooms = new RoomsService(database.Time, connections, NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(rooms);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        var failingRooms = new FailingRoomConfirmationService(rooms);
        var service = new GameLifecycleService(failingRooms, context, database.Time,
            new AllowAllAccountSanctionService(), database.Registry);

        // Act
        PrivateGameConfirmationException failure =
            await Assert.ThrowsAsync<PrivateGameConfirmationException>(() =>
                service.StartGameAsync(request, CancellationToken.None));
        Game saved = await QueryPrivateGameAsync(context);
        GameRuntimeState? pendingProgress = database.Registry.GetProgress(
            saved.GameId, saved.StateVersion);
        database.Time.Advance(TimeSpan.FromSeconds(15));
        failingRooms.FailConfirmation = false;
        await using AtariGoDbContext retryContext = database.CreateContext();
        var retry = new GameLifecycleService(failingRooms, retryContext, database.Time,
            new AllowAllAccountSanctionService(), database.Registry);
        RoomOperationResult completed = await retry.StartGameAsync(request, CancellationToken.None);

        // Assert
        Assert.AreEqual(saved.GameId, failure.GameId);
        Assert.IsNull(pendingProgress);
        Assert.AreEqual(RoomOperationStatus.Success, completed.Status);
        Assert.AreEqual(saved.GameId, completed.Room?.GameId);
        Assert.AreEqual(saved.GameId, (await QueryPrivateGameAsync(retryContext)).GameId);
        DateTime deadline = database.Time.GetUtcNow().UtcDateTime
            .AddSeconds(GameRuntimeState.ConnectionGraceSeconds);
        Assert.AreEqual(deadline,
            database.Registry.GetProgress(saved.GameId, saved.StateVersion)?.DeadlineUtc);
    }

    [TestMethod]
    [TestCategory("Integration")]
    [DataRow(false, PrivateRoomNotice.StartExpired)]
    [DataRow(true, PrivateRoomNotice.SavedStartDisconnected)]
    public async Task StartGameAsync_RecoveryEnds_CancelsSavedGameBeforeClosingRoomAsync(
        bool playerDisconnects, PrivateRoomNotice expectedNotice)
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await SeedPrivatePlayersAsync(context, database.Time.GetUtcNow().UtcDateTime);
        using var connections = new SessionConnectionRegistry();
        var rooms = new RoomsService(database.Time, connections, NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(rooms);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        var failingRooms = new FailingRoomConfirmationService(rooms);
        var service = new GameLifecycleService(failingRooms, context, database.Time,
            new AllowAllAccountSanctionService(), database.Registry);
        await Assert.ThrowsAsync<PrivateGameConfirmationException>(() =>
            service.StartGameAsync(request, CancellationToken.None));
        Game saved = await QueryPrivateGameAsync(context);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var observation = new RoomObservation(room.Host.UserId, room.RoomId, 0);
        await using IAsyncEnumerator<RoomOperationResult> observer = rooms.WatchRoomAsync(
            observation, timeout.Token).GetAsyncEnumerator();
        Assert.IsTrue(await observer.MoveNextAsync());

        // Act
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
        await database.Coordinator.CancelUnconfirmedPrivateGameAsync(saved.GameId,
            CancellationToken.None);
        rooms.CloseCancelledStart(cancellation);

        // Assert
        Assert.AreEqual(0, expiredEarly);
        Assert.AreEqual(saved.GameId, cancellation.SavedGameId);
        Assert.AreEqual(RoomOperationStatus.StartInProgress, competing);
        Assert.AreEqual(GameRuntimeState.Cancelled, (await QueryPrivateGameAsync(context)).State);
        Assert.AreEqual(RoomOperationStatus.NotFound, rooms.ReserveStart(request).Status);
        Assert.IsTrue(await observer.MoveNextAsync());
        Assert.AreEqual(expectedNotice, observer.Current.Room?.Notice);
        Assert.IsTrue(observer.Current.Room?.IsClosed);
    }

    private static async Task SeedPrivatePlayersAsync(AtariGoDbContext context, DateTime now)
    {
        context.Users.AddRange(
            new User { UserId = 1, UserName = "Host", Email = "host@example.test",
                State = "Active", RegistrationDate = now },
            new User { UserId = 2, UserName = "Opponent", Email = "opponent@example.test",
                State = "Active", RegistrationDate = now });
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
        RoomOperationResult joined = service.JoinRoom(
            new LobbyParticipant(2, "Opponent"), locator);
        return joined.Room!;
    }

    private sealed class FailingAtariGoDbContext : AtariGoDbContext
    {
        public FailingAtariGoDbContext(DbContextOptions<AtariGoDbContext> options)
            : base(options)
        {
        }

        public override Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("Simulated persistence failure.");
        }
    }
}
