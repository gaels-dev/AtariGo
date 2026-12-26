using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Infrastructure.Diagnostics;

namespace AtariGo.Server.Features.Rooms.Application;

public sealed class RoomStateExpiryService : BackgroundService
{
    private const int ExpiryCheckIntervalSeconds = 1;

    private static readonly TimeSpan expiryCheckInterval =
        TimeSpan.FromSeconds(ExpiryCheckIntervalSeconds);

    private readonly IRoomsService _roomsService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RoomStateExpiryService> _logger;
    private readonly GameCoordinator _games;
    private readonly ISessionConnectionRegistry _connections;

    public RoomStateExpiryService(
        IRoomsService roomsService,
        TimeProvider timeProvider,
        ILogger<RoomStateExpiryService> logger,
        GameCoordinator games,
        ISessionConnectionRegistry connections)
    {
        ArgumentNullException.ThrowIfNull(roomsService);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(games);
        ArgumentNullException.ThrowIfNull(connections);
        _roomsService = roomsService;
        _timeProvider = timeProvider;
        _logger = logger;
        _games = games;
        _connections = connections;
    }

    private void HandlePlayerDisconnected(int userId)
    {
        try
        {
            _roomsService.PlayerDisconnected(userId);
        }
        catch (Exception exception)
        {
            ServerFailureDiagnostics.Report(_logger, exception, "Clean up private room");
        }
    }

    internal async Task CancelExpiredStartsAsync(CancellationToken stoppingToken)
    {
        foreach (RoomStartReservation reservation in _roomsService.ReserveExpiredStarts())
        {
            await CancelExpiredStartAsync(reservation, stoppingToken);
        }
    }

    private async Task CancelExpiredStartAsync(RoomStartReservation reservation,
        CancellationToken stoppingToken)
    {
        long gameId = reservation.SavedGameId!.Value;
        try
        {
            await _games.CancelUnconfirmedPrivateGameAsync(gameId, stoppingToken);
            _roomsService.CloseCancelledStart(reservation);
        }
        catch (Exception exception) when (exception is not OperationCanceledException
            || !stoppingToken.IsCancellationRequested)
        {
            ServerFailureDiagnostics.Report(_logger, exception,
                $"Cancel unconfirmed private game {gameId}");
        }
        finally
        {
            _roomsService.CancelStart(reservation);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(expiryCheckInterval, _timeProvider);
        _connections.PlayerDisconnected += HandlePlayerDisconnected;
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                _roomsService.RemoveExpiredRoomsAndInvitations();
                await CancelExpiredStartsAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Room state expiry worker stopped with the host.");
        }
        finally
        {
            _connections.PlayerDisconnected -= HandlePlayerDisconnected;
        }
    }
}
