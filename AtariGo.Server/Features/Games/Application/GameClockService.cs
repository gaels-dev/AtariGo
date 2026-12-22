using Microsoft.EntityFrameworkCore;

using AtariGo.Contracts.Diagnostics;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Infrastructure.Configuration;

namespace AtariGo.Server.Features.Games.Application;

public sealed class GameClockService : BackgroundService
{
    private const int PollMilliseconds = 1000;
    private readonly GameCoordinator _coordinator;
    private readonly IGameSessionRegistry _registry;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<GameClockService> _logger;

    public GameClockService(GameCoordinator coordinator,
        IGameSessionRegistry registry, TimeProvider timeProvider, ILogger<GameClockService> logger)
    {
        ArgumentNullException.ThrowIfNull(coordinator);
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);
        _coordinator = coordinator;
        _registry = registry;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public bool IsDatabaseReady { private get; init; } = true;

    private async Task AdvanceDueGamesAsync(CancellationToken cancellationToken)
    {
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        IReadOnlyList<long> due = _registry.GetDueGames(now);
        foreach (long gameId in due)
        {
            await AdvanceGameAsync(gameId, cancellationToken);
        }
        _registry.PruneIdleSessions();
    }

    private async Task AdvanceGameAsync(long gameId, CancellationToken cancellationToken)
    {
        try
        {
            await _coordinator.AdvanceAsync(gameId, cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            _logger.LogWarning("A concurrent game transition will be reloaded. Game: {GameId}. "
                + "{ExceptionTrace}", gameId, DiagnosticLogFormatter.FormatException(exception));
        }
        catch (System.Data.Common.DbException exception)
        {
            DatabaseConnectionSettings.ReportOperationFailure(exception, _logger,
                $"Advance game clock; GameId: {gameId}");
        }
        catch (DbUpdateException exception)
        {
            DatabaseConnectionSettings.ReportOperationFailure(exception, _logger,
                $"Persist game clock transition; GameId: {gameId}");
        }
    }

    public override Task StartAsync(CancellationToken cancellationToken)
    {
        return IsDatabaseReady ? base.StartAsync(cancellationToken) : Task.CompletedTask;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new PeriodicTimer(
            TimeSpan.FromMilliseconds(PollMilliseconds), _timeProvider);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await AdvanceDueGamesAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Game clock supervision stopped.");
        }
    }
}
