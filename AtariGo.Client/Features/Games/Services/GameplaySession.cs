using System.Diagnostics;
using System.IO;
using System.Net.NetworkInformation;

using Grpc.Core;

using AtariGo.Client.Shared.Services;
using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Games.Services;

public sealed partial class GameplaySession : IGameplaySession
{
    private const long UninitializedVersion = -1;
    private const int UnsentAttempt = -1;
    private const int InitialAttemptNumber = 1;
    private const int FirstRetryAttemptNumber = 2;
    private const int FailureLogInterval = 10;

    private static readonly TimeSpan reconnectDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan recoveryTimeout = TimeSpan.FromSeconds(30);

    private readonly IGameSessionClient _client;
    private readonly TimeProvider _timeProvider;
    private readonly bool _monitorNetworkAvailability;
    private readonly object _sync = new object();
    private readonly CancellationTokenSource _lifetimeCancellation = new CancellationTokenSource();
    private readonly CancellationToken _lifetimeToken;
    private TaskCompletionSource _retrySignal = new TaskCompletionSource(
        TaskCreationOptions.RunContinuationsAsynchronously);
    private IGameSessionStream? _stream;
    private CancellationTokenSource? _attempt;
    private GameSessionClientEvent? _pendingAction;
    private GameSessionServerEvent? _lastSnapshot;
    private Task? _runTask;
    private long _gameId;
    private long _version = UninitializedVersion;
    private int _attemptNumber;
    private int _sentAttempt = UnsentAttempt;
    private bool _isDisposed;
    private bool _isFinished;
    private ITimer? _recoveryTimer;
    private long _recoveryVersion;
    private GameplayConnectionState _state = GameplayConnectionState.Connecting;
    private ClientFailureReason _failure;

    public GameplaySession(IGameSessionClient client, bool monitorNetworkAvailability = false,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(client);
        _client = client;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _monitorNetworkAvailability = monitorNetworkAvailability;
        _lifetimeToken = _lifetimeCancellation.Token;
    }

    public event Action<GameplaySessionUpdate>? Updated;

    public GameplaySessionUpdate? GetCurrentSnapshot()
    {
        lock (_sync)
        {
            if (_state != GameplayConnectionState.Connected || _lastSnapshot is null)
            {
                return null;
            }
            return CreateUpdate() with { ServerEvent = _lastSnapshot.Clone() };
        }
    }

    public Task RunAsync(long gameId, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gameId);
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_isDisposed || _isClosing, this);
            if (_runTask is not null)
            {
                if (_gameId != gameId)
                {
                    throw new InvalidOperationException("A gameplay session belongs to one game.");
                }
                return _runTask;
            }
            _gameId = gameId;
            _runTask = RunCoreAsync(cancellationToken);
            return _runTask;
        }
    }

    public async Task SubmitMoveAsync(int row, int column, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, GameRules.BoardSize);
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, GameRules.BoardSize);
        using CancellationTokenSource operation = CreateCancellation(cancellationToken);
        operation.Token.ThrowIfCancellationRequested();
        bool queued;
        lock (_sync)
        {
            queued = SetPendingAction(new GameSessionClientEvent
            {
                SubmitMove = new SubmitGameMove
                {
                    ActionId = Guid.NewGuid().ToString("N"),
                    ExpectedVersion = _version,
                    Row = row,
                    Column = column
                }
            });
        }
        if (queued)
        {
            PublishCurrent();
            await SendPendingAsync(operation.Token).ConfigureAwait(false);
        }
    }

    public async Task SurrenderAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource operation = CreateCancellation(cancellationToken);
        operation.Token.ThrowIfCancellationRequested();
        bool queued;
        lock (_sync)
        {
            queued = SetPendingAction(new GameSessionClientEvent
            {
                Surrender = new SurrenderGame { ActionId = Guid.NewGuid().ToString("N") }
            });
        }
        if (queued)
        {
            PublishCurrent();
            await SendPendingAsync(operation.Token).ConfigureAwait(false);
        }
    }

    public async Task<bool> SendChatAsync(string text, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        using CancellationTokenSource operation = CreateCancellation(cancellationToken);
        IGameSessionStream? stream;
        CancellationTokenSource? attempt;
        lock (_sync)
        {
            if (_isExiting)
            {
                return false;
            }
            stream = _state == GameplayConnectionState.Connected ? _stream : null;
            attempt = _attempt;
        }
        if (stream is null || attempt is null)
        {
            return false;
        }
        bool sent = false;
        try
        {
            await stream.SendChatMessageAsync(text, operation.Token).ConfigureAwait(false);
            operation.Token.ThrowIfCancellationRequested();
            sent = true;
        }
        catch (Exception exception) when (IsTransportFailure(exception))
        {
            HandleFailure(attempt, exception, true);
        }
        return sent;
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_isDisposed)
            {
                return;
            }
            _isDisposed = true;
            ClearRecoveryDeadline();
            _pendingAction = null;
            SignalExitStateChanged();
        }
        try
        {
            _lifetimeCancellation.Cancel();
        }
        finally
        {
            _lifetimeCancellation.Dispose();
        }
    }

    public void RetryConnection()
    {
        CancellationTokenSource? attempt;
        lock (_sync)
        {
            if (_isDisposed || _isClosing || _state is GameplayConnectionState.Connected
                or GameplayConnectionState.Closed)
            {
                return;
            }
            _retrySignal.TrySetResult();
            attempt = _attempt;
        }
        if (attempt is not null)
        {
            try
            {
                attempt.Cancel();
            }
            catch (ObjectDisposedException)
            {
                Trace.TraceInformation("A completed game connection attempt was replaced.");
            }
        }
    }

    private CancellationTokenSource CreateCancellation(CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_isDisposed || _isClosing, this);
            return CancellationTokenSource.CreateLinkedTokenSource(
                _lifetimeToken, cancellationToken);
        }
    }

    private async Task RunCoreAsync(CancellationToken cancellationToken)
    {
        await Task.Yield();
        if (_monitorNetworkAvailability)
        {
            NetworkChange.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;
        }
        try
        {
            using CancellationTokenSource lifetime = CreateCancellation(cancellationToken);
            CancellationToken token = lifetime.Token;
            bool retry = true;
            while (retry && !token.IsCancellationRequested && CanContinueConnection())
            {
                retry = await TryReadAsync(token).ConfigureAwait(false);
                if (retry)
                {
                    await WaitForRetryAsync(token).ConfigureAwait(false);
                }
            }
        }
        catch (Exception exception) when (_lifetimeToken.IsCancellationRequested
            || GrpcCallPolicy.IsRequestedCancellation(exception, cancellationToken))
        {
            Trace.TraceInformation("Gameplay session stopped with its owner.");
        }
        catch (Exception exception)
        {
            Trace.TraceWarning("Gameplay session failed.");
            lock (_sync)
            {
                _state = GameplayConnectionState.Closed;
                _failure = GrpcClientFailures.GetReason(exception);
            }
            PublishCurrent();
        }
        finally
        {
            if (_monitorNetworkAvailability)
            {
                NetworkChange.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged;
            }
        }
    }

    private bool CanContinueConnection()
    {
        lock (_sync)
        {
            return !_isDisposed && !_isClosing && _state != GameplayConnectionState.Closed;
        }
    }

    private void OnNetworkAvailabilityChanged(object? sender,
        NetworkAvailabilityEventArgs eventArgs)
    {
        if (eventArgs.IsAvailable)
        {
            RetryConnection();
            return;
        }
        CancellationTokenSource? attempt;
        lock (_sync)
        {
            if (_isClosing)
            {
                return;
            }
            attempt = _state == GameplayConnectionState.Closed ? null : _attempt;
        }
        if (attempt is not null)
        {
            HandleFailure(attempt, new IOException("The local network is unavailable."), false);
        }
    }

    private async Task WaitForRetryAsync(CancellationToken cancellationToken)
    {
        Task signal;
        lock (_sync)
        {
            signal = _retrySignal.Task;
        }
        Task delay = Task.Delay(reconnectDelay, cancellationToken);
        await Task.WhenAny(delay, signal).WaitAsync(cancellationToken).ConfigureAwait(false);
        lock (_sync)
        {
            if (ReferenceEquals(signal, _retrySignal.Task))
            {
                _retrySignal = new TaskCompletionSource(
                    TaskCreationOptions.RunContinuationsAsynchronously);
            }
        }
    }

    private async Task<bool> TryReadAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource attempt =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (!StartConnectionAttempt(attempt))
        {
            return false;
        }
        try
        {
            await ReadEventsAsync(attempt.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (attempt.IsCancellationRequested)
        {
            Trace.TraceInformation("Gameplay connection attempt stopped.");
        }
        catch (RpcException exception)
        {
            HandleFailure(attempt, exception, false);
        }
        catch (IOException exception)
        {
            HandleFailure(attempt, exception, false);
        }
        catch (ObjectDisposedException exception)
        {
            HandleFailure(attempt, exception, false);
        }
        finally
        {
            FinishConnectionAttempt();
        }
        lock (_sync)
        {
            return !_isDisposed && !_isClosing && !cancellationToken.IsCancellationRequested
                && _state != GameplayConnectionState.Closed;
        }
    }

    private bool StartConnectionAttempt(CancellationTokenSource attempt)
    {
        lock (_sync)
        {
            if (_isDisposed || _isClosing || _state == GameplayConnectionState.Closed)
            {
                return false;
            }
            _attempt = attempt;
            _attemptNumber++;
            _state = GameplayConnectionState.Connecting;
            _failure = ClientFailureReason.None;
            if (ShouldLogAttempt(FirstRetryAttemptNumber))
            {
                Trace.TraceInformation("Retrying game stream. Attempt: {0}.", _attemptNumber);
            }
        }
        PublishCurrent(connectionStarted: true);
        return true;
    }

    private void FinishConnectionAttempt()
    {
        lock (_sync)
        {
            _stream = null;
            _attempt = null;
            if (_isClosing)
            {
                _state = GameplayConnectionState.Closed;
            }
            else if (_state != GameplayConnectionState.Closed)
            {
                _state = GameplayConnectionState.Recovering;
            }
        }
        PublishCurrent();
    }

    private bool ShouldLogAttempt(int firstLoggedAttempt)
    {
        return _attemptNumber == firstLoggedAttempt || _attemptNumber % FailureLogInterval == 0;
    }

    private async Task ReadEventsAsync(CancellationToken cancellationToken)
    {
        await using IGameSessionStream stream = await _client.ConnectAsync(_gameId,
            cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_sync)
        {
            _stream = stream;
        }
        bool restored = false;
        bool confirmedEntry = false;
        await foreach (GameSessionServerEvent serverEvent in stream.ReadEventsAsync(
            cancellationToken)
            .ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();
            bool acceptedSnapshot = ApplyEvent(serverEvent);
            if (!acceptedSnapshot)
            {
                continue;
            }
            GameSessionSnapshot snapshot = serverEvent.Snapshot;
            if (!confirmedEntry && snapshot.EntryConfirmationRequired)
            {
                confirmedEntry = true;
                await stream.SendEventAsync(new GameSessionClientEvent
                {
                    ConfirmGameEntry = new ConfirmGameEntry()
                }, cancellationToken).ConfigureAwait(false);
            }
            await AcknowledgeTurnAsync(stream, snapshot, cancellationToken).ConfigureAwait(false);
            if (!restored)
            {
                restored = true;
                await SendPendingAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        lock (_sync)
        {
            if (_isClosing)
            {
                return;
            }
        }
        throw new IOException("The game stream ended before the session was closed.");
    }

    private static async Task AcknowledgeTurnAsync(IGameSessionStream stream,
        GameSessionSnapshot snapshot, CancellationToken cancellationToken)
    {
        if (!snapshot.TurnConfirmationPending || !IsPlayersTurn(snapshot))
        {
            return;
        }
        await stream.SendEventAsync(new GameSessionClientEvent
        {
            AcknowledgeTurn = new AcknowledgeGameTurn { Version = snapshot.TurnConfirmationVersion }
        }, cancellationToken).ConfigureAwait(false);
    }

    private static bool IsPlayersTurn(GameSessionSnapshot snapshot)
    {
        return snapshot.PlayerStoneColor == "Black"
                && snapshot.CurrentTurn == GameStoneState.Black
            || snapshot.PlayerStoneColor == "White"
                && snapshot.CurrentTurn == GameStoneState.White;
    }

    private bool ApplyEvent(GameSessionServerEvent serverEvent)
    {
        bool isSnapshot = serverEvent.EventCase == GameSessionServerEvent.EventOneofCase.Snapshot;
        if (isSnapshot && !GameSessionSnapshotValidator.IsValid(serverEvent.Snapshot, _gameId))
        {
            PublishCurrent(invalidSnapshot: true);
            return false;
        }
        GameplaySessionUpdate update;
        lock (_sync)
        {
            if (!CanApplyEvent(serverEvent, isSnapshot))
            {
                return false;
            }
            if (isSnapshot)
            {
                ApplySnapshotState(serverEvent.Snapshot);
                _lastSnapshot = serverEvent.Clone();
            }
            bool matching = IsMatchingResult(serverEvent);
            bool surrender = matching && _pendingAction?.Surrender is not null;
            if (matching)
            {
                CompletePendingAction(serverEvent.ActionResult, surrender);
            }
            SignalExitStateChanged();
            update = CreateUpdate() with
            {
                ServerEvent = serverEvent.Clone(),
                IsMatchingActionResult = matching,
                IsSurrenderResult = surrender
            };
        }
        Updated?.Invoke(update);
        return isSnapshot;
    }

    private bool CanApplyEvent(GameSessionServerEvent serverEvent, bool isSnapshot)
    {
        return !_isDisposed && !_isClosing && _state != GameplayConnectionState.Closed
            && (!isSnapshot || serverEvent.Snapshot.Version >= _version);
    }

    private void ApplySnapshotState(GameSessionSnapshot snapshot)
    {
        ClearRecoveryDeadline();
        if (_state != GameplayConnectionState.Connected && _attemptNumber > 1)
        {
            Trace.TraceInformation("Game stream restored.");
        }
        _version = snapshot.Version;
        _isFinished = snapshot.Status is "Completed" or "Cancelled";
        _state = GameplayConnectionState.Connected;
        _failure = ClientFailureReason.None;
    }

    private void CompletePendingAction(GameActionResponse result, bool isSurrender)
    {
        _pendingAction = null;
        if (isSurrender && result.IsAccepted)
        {
            _exitSurrenderAccepted = true;
        }
    }

    private bool SetPendingAction(GameSessionClientEvent action)
    {
        if (_isDisposed || _isClosing || _isFinished || _pendingAction is not null
            || !CanQueueAction(action))
        {
            return false;
        }
        _pendingAction = action;
        _sentAttempt = UnsentAttempt;
        return true;
    }

    private bool IsMatchingResult(GameSessionServerEvent serverEvent)
    {
        if (serverEvent.EventCase != GameSessionServerEvent.EventOneofCase.ActionResult)
        {
            return false;
        }
        string? pendingId = _pendingAction?.SubmitMove?.ActionId
            ?? _pendingAction?.Surrender?.ActionId;
        return pendingId is not null && serverEvent.ActionResult.ActionId == pendingId;
    }

    private async Task SendPendingAsync(CancellationToken cancellationToken)
    {
        if (PreparePendingSend() is not { } pendingSend)
        {
            return;
        }
        CancellationToken attemptToken = pendingSend.AttemptToken;
        using CancellationTokenSource sendCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, attemptToken);
        try
        {
            await pendingSend.Stream.SendEventAsync(pendingSend.Action, sendCancellation.Token)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (attemptToken.IsCancellationRequested
            && !cancellationToken.IsCancellationRequested)
        {
            Trace.TraceInformation("Pending game action send stopped with its connection attempt.");
        }
        catch (Exception exception) when (IsTransportFailure(exception))
        {
            HandleFailure(pendingSend.Attempt, exception, false);
        }
    }

    private (IGameSessionStream Stream, CancellationTokenSource Attempt,
        CancellationToken AttemptToken, GameSessionClientEvent Action)? PreparePendingSend()
    {
        lock (_sync)
        {
            if (_isDisposed || _pendingAction is null || _stream is null || _attempt is null
                || _state != GameplayConnectionState.Connected || _sentAttempt == _attemptNumber)
            {
                return null;
            }
            CancellationToken attemptToken = _attempt.Token;
            GameSessionClientEvent action = _pendingAction.Clone();
            _sentAttempt = _attemptNumber;
            return (_stream, _attempt, attemptToken, action);
        }
    }

    private void HandleFailure(CancellationTokenSource attempt, Exception exception,
        bool chatSendFailed)
    {
        bool shouldLog;
        lock (_sync)
        {
            if (_isDisposed || _state == GameplayConnectionState.Closed
                || !ReferenceEquals(attempt, _attempt))
            {
                return;
            }
            _failure = GetConnectionFailureReason(exception);
            bool isPermanent = IsPermanentFailure(_failure);
            _state = GameplayConnectionState.Recovering;
            if (isPermanent)
            {
                ClearRecoveryDeadline();
                _state = GameplayConnectionState.Closed;
            }
            else if (!_isFinished)
            {
                StartRecoveryDeadline();
            }
            shouldLog = isPermanent || ShouldLogAttempt(InitialAttemptNumber);
            SignalExitStateChanged();
        }
        if (shouldLog)
        {
            Trace.TraceWarning("Game stream failed. Attempt: {0}.", _attemptNumber);
        }
        PublishCurrent(chatSendFailed: chatSendFailed);
        lock (_sync)
        {
            if (ReferenceEquals(attempt, _attempt))
            {
                attempt.Cancel();
            }
        }
    }

    private void StartRecoveryDeadline()
    {
        if (_recoveryTimer is not null)
        {
            return;
        }
        long version = ++_recoveryVersion;
        _recoveryTimer = _timeProvider.CreateTimer(_ => ExpireRecovery(version), null,
            recoveryTimeout, Timeout.InfiniteTimeSpan);
    }

    private void ClearRecoveryDeadline()
    {
        _recoveryVersion++;
        _recoveryTimer?.Dispose();
        _recoveryTimer = null;
    }

    private void ExpireRecovery(long version)
    {
        CancellationTokenSource? attempt;
        lock (_sync)
        {
            if (_isDisposed || _isClosing || _isFinished || _recoveryTimer is null
                || version != _recoveryVersion || _state == GameplayConnectionState.Closed)
            {
                return;
            }
            _state = GameplayConnectionState.Closed;
            _failure = ClientFailureReason.ConnectionRecoveryTimeout;
            _pendingAction = null;
            attempt = _attempt;
            _retrySignal.TrySetResult();
            ClearRecoveryDeadline();
            SignalExitStateChanged();
        }
        PublishCurrent();
        lock (_sync)
        {
            if (ReferenceEquals(attempt, _attempt))
            {
                attempt?.Cancel();
            }
        }
    }

    private static ClientFailureReason GetConnectionFailureReason(Exception exception)
    {
        if (exception is RpcException { StatusCode: StatusCode.FailedPrecondition }
            && !GrpcClientFailures.IsServerFailure(exception))
        {
            return ClientFailureReason.ReconnectionExpired;
        }
        return GrpcClientFailures.GetReason(exception);
    }

    private void PublishCurrent(bool chatSendFailed = false, bool invalidSnapshot = false,
        bool connectionStarted = false)
    {
        GameplaySessionUpdate update;
        lock (_sync)
        {
            if (_isDisposed || _isClosing)
            {
                return;
            }
            update = CreateUpdate() with
            {
                ChatSendFailed = chatSendFailed,
                InvalidSnapshot = invalidSnapshot,
                ConnectionStarted = connectionStarted
            };
        }
        Updated?.Invoke(update);
    }

    private GameplaySessionUpdate CreateUpdate()
    {
        return new GameplaySessionUpdate(_state, _failure, _pendingAction is not null);
    }

    private static bool IsTransportFailure(Exception exception)
    {
        return exception is RpcException or IOException or ObjectDisposedException;
    }

    private static bool IsPermanentFailure(ClientFailureReason failure)
    {
        return failure is ClientFailureReason.SessionExpired or ClientFailureReason.PermissionDenied
            or ClientFailureReason.InvalidRequest or ClientFailureReason.ConnectionReplaced
            or ClientFailureReason.ReconnectionExpired or ClientFailureReason.CredentialRevoked
            or ClientFailureReason.ServerUnavailable or ClientFailureReason.DatabaseUnavailable
            or ClientFailureReason.DatabaseSchemaMissing;
    }
}
