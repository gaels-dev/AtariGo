using AtariGo.GameLogic.Models;
using AtariGo.Server.Features.Games.Application.Persistence;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Games.Application.Transitions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Features.Games.Application;

public sealed class GameCommandService
{
    private const int MaximumActionIdLength = 64;

    private readonly GamePersistenceService _store;
    private readonly GameActionProcessor _processor;
    private readonly TimeProvider _timeProvider;
    private readonly IGameSessionRegistry _registry;

    public GameCommandService(GamePersistenceService store, GameActionProcessor processor,
        TimeProvider timeProvider, IGameSessionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(processor);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(registry);
        _store = store;
        _processor = processor;
        _timeProvider = timeProvider;
        _registry = registry;
    }

    public async Task<GameOperationContext> LoadAsync(long gameId,
        CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gameId);
        Game game = await _store.LoadAsync(gameId, cancellationToken);
        GameRuntimeState persisted = await _store.ReadAsync(game, cancellationToken);
        GameRuntimeState progress = _registry.GetProgress(gameId, game.StateVersion)
            ?? persisted;
        return new GameOperationContext(game, progress);
    }

    public async Task<GameOperationResult> AdvanceAsync(GameOperationContext operation,
        Func<bool> areBothConnected)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(areBothConnected);
        Game game = operation.Game;
        GameRuntimeState runtime = operation.Progress;
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        GameRuntimeState available = ResolveAvailability(operation);
        if (available != runtime)
        {
            await _store.SaveAsync(game, available, CancellationToken.None);
            return CreateResult(game, available);
        }
        if (runtime.Status == GameRuntimeState.Waiting && runtime.PublicEntry is not null)
        {
            return await AdvancePublicEntryAsync(operation, now);
        }
        GameConnectionPresence presence = _registry.GetPresence(game.GameId);
        int seconds = game.GameConfiguration.TurnTimeSeconds;
        GameRuntimeState confirmation = GameTurnConfirmationRules.Expire(runtime, now);
        GameRuntimeState resolved = GameConnectionRules.Resolve(confirmation, now, presence);
        GameRuntimeState next = GameClock.Advance(resolved, now, seconds);
        bool turnChanged = next.Board.TurnNumber != resolved.Board.TurnNumber;
        if (areBothConnected())
        {
            next = GameStateTransitions.Start(next, now, seconds);
        }
        if (next.Status == GameRuntimeState.Playing && turnChanged)
        {
            next = GameTurnConfirmationRules.Begin(next,
                new GameTurnConfirmationContext(game.StateVersion + 1, now, seconds));
        }
        if (next != runtime)
        {
            await _store.SaveAsync(game, next, CancellationToken.None);
        }
        return CreateResult(game, next);
    }

    internal async Task<GameOperationResult> CancelUnconfirmedPrivateGameAsync(
        GameOperationContext operation, CancellationToken cancellationToken)
    {
        Game game = operation.Game;
        GameRuntimeState progress = operation.Progress;
        if (game.GameType != DatabaseValues.GameTypes.Private
            || progress.Status is not (GameRuntimeState.Waiting or GameRuntimeState.Cancelled))
        {
            throw new InvalidOperationException(
                "Only an unconfirmed private game can be cancelled.");
        }
        if (progress.Status == GameRuntimeState.Waiting)
        {
            progress = GameClock.CancelWaiting(progress);
            await _store.SaveAsync(game, progress, cancellationToken);
        }
        return CreateResult(game, progress);
    }

    public void EnsureReconnectAllowed(GameOperationContext operation, string playerKey)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentException.ThrowIfNullOrWhiteSpace(playerKey);
        StoneColor color = GetPlayerColor(operation.Game, playerKey);
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        if (GameConnectionRules.HasExpiredGrace(operation.Progress, color, now))
        {
            throw new TimeoutException("The reconnection grace period expired.");
        }
    }

    internal Task<GameOperationResult> ConfirmPublicEntryAsync(GameOperationContext operation,
        GameSessionConnection connection)
    {
        GameRuntimeState runtime = operation.Progress;
        if (runtime.Status != GameRuntimeState.Waiting || runtime.PublicEntry is null)
        {
            return Task.FromResult(CreateResult(operation.Game, runtime));
        }
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        runtime.PublicEntry.Confirm(connection, now);
        return AdvancePublicEntryAsync(operation, now);
    }

    public Task<GameOperationResult> PlayerConnectedAsync(GameOperationContext operation,
        string playerKey)
    {
        return UpdateConnectionAsync(operation, playerKey, true);
    }

    public Task<GameOperationResult> PlayerDisconnectedAsync(GameOperationContext operation,
        string playerKey)
    {
        return UpdateConnectionAsync(operation, playerKey, false);
    }

    public async Task<GameOperationResult> AcknowledgeTurnAsync(
        GameOperationContext operation, string playerKey, long version)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentException.ThrowIfNullOrWhiteSpace(playerKey);
        StoneColor color = GetPlayerColor(operation.Game, playerKey);
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        int seconds = operation.Game.GameConfiguration.TurnTimeSeconds;
        GameRuntimeState next = GameTurnConfirmationRules.Acknowledge(
            operation.Progress, color, new GameTurnConfirmationContext(version, now, seconds));
        if (next != operation.Progress)
        {
            await _store.SaveAsync(operation.Game, next, CancellationToken.None);
        }
        return CreateResult(operation.Game, next);
    }

    public async Task<GameOperationResult> ProcessAsync(GameSessionConnection connection,
        GameActionCommand command, Func<bool> areBothConnected)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(areBothConnected);
        if (command.ActionId.Length > MaximumActionIdLength
            || !Guid.TryParseExact(command.ActionId, "N", out _))
        {
            return new GameOperationResult
            {
                GameId = connection.GameId,
                ActionResult = new GameActionResult
                {
                    ActionId = command.ActionId,
                    Rejection = "InvalidAction"
                }
            };
        }
        GameOperationContext operation = await LoadAsync(connection.GameId,
            CancellationToken.None);
        GameActionContext context = CreateActionContext(operation, connection, command);
        GameActionResult? previous = _registry.FindAction(context);
        GameOperationResult outcome;
        if (previous is not null)
        {
            GameOperationResult advanced = await AdvanceAsync(operation, areBothConnected);
            outcome = advanced with
            {
                ActionResult = previous
            };
        }
        else
        {
            outcome = await ProcessNewActionAsync(operation, context);
        }
        return outcome;
    }

    private async Task<GameOperationResult> AdvancePublicEntryAsync(GameOperationContext operation,
        DateTime now)
    {
        Game game = operation.Game;
        GameRuntimeState runtime = operation.Progress;
        PublicGameEntry entry = runtime.PublicEntry!;
        GameConnectionPresence presence = entry.GetConfirmedPlayers(_registry.IsCurrent);
        GameRuntimeState next = runtime;
        if (entry.IsCancelled || now >= entry.ExpiresAtUtc)
        {
            next = GameClock.CancelWaiting(runtime);
        }
        else if (now >= entry.StartsAtUtc && presence.BlackConnected && presence.WhiteConnected)
        {
            next = GameStateTransitions.Start(runtime, now, game.GameConfiguration.TurnTimeSeconds);
        }
        if (next != runtime)
        {
            await _store.SaveAsync(game, next, CancellationToken.None);
        }
        return CreateResult(game, next);
    }

    private GameRuntimeState ResolveAvailability(GameOperationContext operation)
    {
        GameRuntimeState runtime = operation.Progress;
        if (runtime.IsTerminal)
        {
            return runtime;
        }
        if (_registry.GetProgress(operation.Game.GameId, operation.Version) is null)
        {
            return runtime with
            {
                Status = GameRuntimeState.Cancelled,
                EndReason = DatabaseValues.GameEndReasons.ServerRestart
            };
        }
        GameConnectionPresence presence = _registry.GetPresence(operation.Game.GameId);
        if (HasLostConnections(runtime, presence))
        {
            return runtime with
            {
                Status = GameRuntimeState.Cancelled,
                EndReason = DatabaseValues.GameEndReasons.BothDisconnected
            };
        }
        return runtime;
    }

    private static bool HasLostConnections(GameRuntimeState runtime,
        GameConnectionPresence presence)
    {
        return runtime.Status == GameRuntimeState.Playing && !presence.BlackConnected
            && !presence.WhiteConnected && !runtime.BlackReconnectDeadlineUtc.HasValue
            && !runtime.WhiteReconnectDeadlineUtc.HasValue;
    }

    private async Task<GameOperationResult> UpdateConnectionAsync(GameOperationContext operation,
        string playerKey, bool connected)
    {
        StoneColor color = GetPlayerColor(operation.Game, playerKey);
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        GameRuntimeState current = operation.Progress;
        GameRuntimeState next = connected
            ? GameConnectionRules.Reconnect(current, color, now)
            : GameConnectionRules.Disconnect(current, color, now);
        if (next != current)
        {
            GameConnectionPresence presence = _registry.GetPresence(operation.Game.GameId);
            if (!connected)
            {
                presence = color == StoneColor.Black
                    ? presence with { BlackConnected = false }
                    : presence with { WhiteConnected = false };
            }
            next = GameConnectionRules.Resolve(next, now, presence);
            await _store.SaveAsync(operation.Game, next, CancellationToken.None);
        }
        return CreateResult(operation.Game, next);
    }

    private static StoneColor GetPlayerColor(Game game, string playerKey)
    {
        GamePlayer player = game.GamePlayers.Single(participant =>
            GetPlayerKey(participant) == playerKey);
        if (player.StoneColor == GameSessionRules.BlackStoneColor)
        {
            return StoneColor.Black;
        }
        return StoneColor.White;
    }

    private async Task<GameOperationResult> ProcessNewActionAsync(GameOperationContext operation,
        GameActionContext context)
    {
        context.Now = _timeProvider.GetUtcNow().UtcDateTime;
        GameActionResult result = _processor.Apply(context);
        if (result.IsAccepted && !context.Command.IsSurrender
            && context.Runtime.Status == GameRuntimeState.Playing)
        {
            context.Runtime = GameTurnConfirmationRules.Begin(context.Runtime,
                new GameTurnConfirmationContext(operation.Version + 1, context.Now,
                    operation.Game.GameConfiguration.TurnTimeSeconds));
        }
        bool stateChanged = context.Runtime != operation.Progress;
        long nextVersion = operation.Version;
        if (stateChanged)
        {
            nextVersion++;
        }
        result = result with
        {
            Version = nextVersion
        };
        await _store.SaveActionAsync(context, result, operation.Progress);
        return CreateResult(operation.Game, context.Runtime) with
        {
            ActionResult = result
        };
    }

    private static GameActionContext CreateActionContext(GameOperationContext operation,
        GameSessionConnection connection, GameActionCommand command)
    {
        GamePlayer player = operation.Game.GamePlayers.Single(participant =>
            GetPlayerKey(participant) == connection.PlayerKey);
        return new GameActionContext
        {
            Command = command,
            Game = operation.Game,
            Runtime = operation.Progress,
            Player = player
        };
    }

    private static GameOperationResult CreateResult(Game game, GameRuntimeState progress)
    {
        return new GameOperationResult
        {
            GameId = game.GameId,
            Progress = progress,
            Version = game.StateVersion
        };
    }

    private static string GetPlayerKey(GamePlayer player)
    {
        return player.UserId.HasValue
            ? GameSessionRules.CreateUserKey(player.UserId.Value)
            : GameSessionRules.CreateGuestKey(player.GuestIdentityId!.Value);
    }
}
