using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Features.Games.Application;

public sealed class GameLifecycleService : IGameLifecycleService
{
    private const byte HostTurnOrder = 1;
    private const byte OpponentTurnOrder = 2;

    private readonly IRoomsService _roomsService;
    private readonly AtariGoDbContext _dbContext;
    private readonly TimeProvider _timeProvider;
    private readonly IAccountSanctionService _sanctions;
    private readonly IGameSessionRegistry _registry;

    public GameLifecycleService(
        IRoomsService roomsService,
        AtariGoDbContext dbContext,
        TimeProvider timeProvider,
        IAccountSanctionService sanctions,
        IGameSessionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(roomsService);
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(sanctions);
        ArgumentNullException.ThrowIfNull(registry);

        _roomsService = roomsService;
        _dbContext = dbContext;
        _timeProvider = timeProvider;
        _sanctions = sanctions;
        _registry = registry;
    }

    public async Task<RoomOperationResult> StartGameAsync(
        RoomStartRequest startRequest,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        RoomStartReservationResult result = _roomsService.ReserveStart(startRequest);
        RoomStartReservation? reservation = result.Reservation;
        if (result.Status != RoomOperationStatus.Success || reservation is null)
        {
            return new RoomOperationResult(result.Status, result.Room);
        }

        PrivateRoomNotice cancellationNotice = PrivateRoomNotice.None;
        try
        {
            List<int> suspendedUserIds = await FindSuspendedUserIdsAsync(
                reservation.Room.Host.UserId, reservation.Room.Opponent?.UserId, cancellationToken);
            if (suspendedUserIds.Count > 0)
            {
                cancellationNotice = PrivateRoomNotice.ParticipantSuspended;
                return new RoomOperationResult(
                    RoomOperationStatus.AccountRestricted, result.Room);
            }

            return await StartReservedGameAsync(reservation, cancellationToken);
        }
        catch
        {
            _dbContext.ChangeTracker.Clear();
            throw;
        }
        finally
        {
            _roomsService.CancelStart(reservation, cancellationNotice);
        }
    }

    public async Task<long> StartPublicGameAsync(
        PublicMatchStartRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        List<int> suspendedUserIds = await FindSuspendedUserIdsAsync(request.BlackPlayer.UserId,
            request.WhitePlayer.UserId, cancellationToken);
        if (suspendedUserIds.Count > 0)
        {
            throw new AccountSuspendedException(suspendedUserIds);
        }
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        var game = new Game
        {
            GameConfiguration = CreateConfiguration(request.Configuration),
            GameType = DatabaseValues.GameTypes.Public,
            State = DatabaseValues.GameStates.InProgress,
            StartedAt = now
        };
        game.GamePlayers.Add(CreateGamePlayer(
            request.BlackPlayer,
            HostTurnOrder,
            now));
        game.GamePlayers.Add(CreateGamePlayer(
            request.WhitePlayer,
            OpponentTurnOrder,
            now));

        _dbContext.Games.Add(game);
        game.State = GameRuntimeState.Waiting;
        await _dbContext.SaveChangesAsync(cancellationToken);
        RegisterProgress(game, now, request.Entry);
        return game.GameId;
    }

    private async Task<RoomOperationResult> StartReservedGameAsync(
        RoomStartReservation reservation, CancellationToken cancellationToken)
    {
        if (!await _roomsService.WaitForStartConfirmationAsync(reservation, cancellationToken))
        {
            return new RoomOperationResult(RoomOperationStatus.StartInterrupted);
        }
        cancellationToken.ThrowIfCancellationRequested();
        if (reservation.SavedGameId is long savedGameId)
        {
            Game saved = await LoadSavedGameAsync(savedGameId, cancellationToken);
            return ConfirmSavedGame(reservation, saved);
        }

        Game game = await PersistGameAsync(reservation.Room, CancellationToken.None);
        _roomsService.RecordSavedStart(reservation, game.GameId);
        return ConfirmSavedGame(reservation, game);
    }

    private Task<Game> LoadSavedGameAsync(long gameId, CancellationToken cancellationToken)
    {
        return _dbContext.Games.AsNoTracking().Include(game => game.GameConfiguration)
            .SingleAsync(game => game.GameId == gameId, cancellationToken);
    }

    private RoomOperationResult ConfirmSavedGame(RoomStartReservation reservation, Game game)
    {
        Action initializeGame = () => RegisterProgress(game, _timeProvider.GetUtcNow().UtcDateTime);
        try
        {
            RoomOperationResult completed = CompleteStartWithRetry(reservation, game.GameId,
                initializeGame);
            if (completed.Status is not (RoomOperationStatus.Success
                or RoomOperationStatus.StartInterrupted))
            {
                throw new InvalidOperationException(
                    $"Room confirmation returned {completed.Status}.");
            }

            return completed;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new PrivateGameConfirmationException(game.GameId, exception);
        }
    }

    private RoomOperationResult CompleteStartWithRetry(RoomStartReservation reservation,
        long gameId, Action initializeGame)
    {
        try
        {
            return _roomsService.CompleteStart(reservation, gameId, initializeGame);
        }
        catch (InvalidOperationException)
        {
            return _roomsService.CompleteStart(reservation, gameId, initializeGame);
        }
    }

    private async Task<List<int>> FindSuspendedUserIdsAsync(int? firstUserId,
        int? secondUserId, CancellationToken cancellationToken)
    {
        List<int> suspendedUserIds = new List<int>();
        if (firstUserId is int first
            && await _sanctions.HasActiveSuspensionAsync(first, cancellationToken))
        {
            suspendedUserIds.Add(first);
        }
        if (secondUserId is int second && secondUserId != firstUserId
            && await _sanctions.HasActiveSuspensionAsync(second, cancellationToken))
        {
            suspendedUserIds.Add(second);
        }
        return suspendedUserIds;
    }

    private async Task<Game> PersistGameAsync(
        PrivateRoom lobby,
        CancellationToken cancellationToken)
    {
        LobbyParticipant opponent = lobby.Opponent
            ?? throw new InvalidOperationException("The room requires an opponent.");
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        var room = new Room
        {
            InvitationCode = lobby.InvitationCode,
            CreatorId = lobby.Host.UserId,
            State = DatabaseValues.RoomStates.Active,
            CreatedAt = now
        };
        var game = new Game
        {
            Room = room,
            GameConfiguration = CreateConfiguration(lobby.Configuration),
            GameType = DatabaseValues.GameTypes.Private,
            State = DatabaseValues.GameStates.InProgress,
            StartedAt = now
        };
        game.GamePlayers.Add(new GamePlayer
        {
            UserId = lobby.Host.UserId,
            StoneColor = DatabaseValues.StoneColors.Black,
            TurnOrder = HostTurnOrder,
            JoinedAt = now
        });
        game.GamePlayers.Add(new GamePlayer
        {
            UserId = opponent.UserId,
            StoneColor = DatabaseValues.StoneColors.White,
            TurnOrder = OpponentTurnOrder,
            JoinedAt = now
        });

        _dbContext.Games.Add(game);
        game.State = GameRuntimeState.Waiting;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return game;
    }

    private static GameConfiguration CreateConfiguration(LobbyConfiguration configuration)
    {
        return new GameConfiguration
        {
            CaptureGoal = checked((byte)configuration.CaptureGoal),
            GameTimeSeconds = configuration.GameTimeSeconds,
            TurnTimeSeconds = configuration.TurnTimeSeconds
        };
    }

    private void RegisterProgress(Game game, DateTime now, PublicGameEntry? entry = null)
    {
        GameRuntimeState progress = GameRuntimeState.CreateInitial(
            game.GameConfiguration.CaptureGoal, now);
        if (entry is not null)
        {
            progress = progress with { PublicEntry = entry, DeadlineUtc = entry.ExpiresAtUtc };
        }
        _registry.StoreProgress(game.GameId, progress, game.StateVersion);
    }

    private static GamePlayer CreateGamePlayer(
        MatchmakingPlayer player,
        byte turnOrder,
        DateTime joinedAt)
    {
        return new GamePlayer
        {
            UserId = player.UserId,
            GuestName = player.GuestName,
            GuestIdentityId = player.GuestIdentityId,
            StoneColor = turnOrder == HostTurnOrder
                ? DatabaseValues.StoneColors.Black : DatabaseValues.StoneColors.White,
            TurnOrder = turnOrder,
            JoinedAt = joinedAt
        };
    }
}
