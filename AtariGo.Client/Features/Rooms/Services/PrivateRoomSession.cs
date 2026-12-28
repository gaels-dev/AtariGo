using System.Diagnostics;
using System.IO;

using Grpc.Core;

using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;
using AtariGo.Contracts.Validation;

namespace AtariGo.Client.Features.Rooms.Services;

public sealed class PrivateRoomSession : IPrivateRoomSession
{
    private static readonly TimeSpan reconnectDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan recoveryTimeout = TimeSpan.FromSeconds(30);

    private readonly IRoomsClient _client;
    private readonly TimeProvider _timeProvider;
    private readonly object _sync = new object();
    private readonly CancellationTokenSource _lifetimeCancellation = new CancellationTokenSource();
    private readonly CancellationToken _lifetimeToken;
    private readonly int _roomId;
    private RoomSnapshot _room;
    private Task? _observationTask;
    private bool _isSynchronized = true;
    private bool _isDisposed;
    private ClientFailureReason _failure;
    private bool _roomConnectionLost;
    private bool _isStartRecovery;

    public PrivateRoomSession(IRoomsClient client, RoomSnapshot room,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(room);
        _client = client;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _room = room.Clone();
        _roomId = room.RoomId;
        _lifetimeToken = _lifetimeCancellation.Token;
    }

    public event Action<PrivateRoomSessionUpdate>? Updated;

    public RoomSnapshot Room
    {
        get
        {
            lock (_sync)
            {
                return _room.Clone();
            }
        }
    }

    public Task WatchAsync(CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            if (_isDisposed)
            {
                return Task.CompletedTask;
            }
            if (_observationTask is null || _observationTask.IsCompleted)
            {
                _observationTask = ObserveAsync(cancellationToken);
            }
            return _observationTask;
        }
    }

    public async Task StartGameAsync(int captureGoal, CancellationToken cancellationToken)
    {
        if (!PrivateRoomCaptureGoalRules.IsValid(captureGoal))
        {
            throw new ArgumentOutOfRangeException(nameof(captureGoal));
        }
        using CancellationTokenSource operation = CreateCancellation(cancellationToken);
        CancellationToken token = operation.Token;
        token.ThrowIfCancellationRequested();
        try
        {
            bool confirmed = await ConfirmConfigurationAsync(captureGoal, token)
                .ConfigureAwait(false);
            if (confirmed)
            {
                RoomSnapshot room = Room;
                StartGameRequest request = new StartGameRequest
                {
                    RoomId = _roomId,
                    ExpectedRoomVersion = room.Version
                };
                token.ThrowIfCancellationRequested();
                await _client.StartGameAsync(request, token).ConfigureAwait(false);
            }
        }
        catch (Exception exception)
            when (GrpcClientFailures.IsTransportFailure(exception)
                && !GrpcClientFailures.IsAccountSuspension(exception)
                && !GrpcCallPolicy.IsRequestedCancellation(exception, token))
        {
            await RecoverStartAsync(GrpcClientFailures.GetReason(exception), token)
                .ConfigureAwait(false);
        }
        catch (IOException)
        {
            await RecoverStartAsync(ClientFailureReason.RequestFailed, token).ConfigureAwait(false);
        }
    }

    public async Task<bool> LeaveAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource operation = CreateCancellation(cancellationToken);
        CancellationToken token = operation.Token;
        bool left = false;
        try
        {
            await _client.LeaveRoomAsync(_roomId, token).ConfigureAwait(false);
            left = true;
        }
        catch (RpcException exception)
        {
            left = HandleLeaveFailure(exception);
        }
        catch (ClientRequestException exception)
        {
            left = HandleLeaveFailure(exception);
        }
        catch (OperationCanceledException exception) when (!token.IsCancellationRequested)
        {
            left = HandleLeaveFailure(exception);
        }
        catch (IOException)
        {
            ReportFailure(ClientFailureReason.RequestFailed, false, false);
        }
        token.ThrowIfCancellationRequested();
        return left;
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

    private CancellationTokenSource CreateCancellation(CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            return CancellationTokenSource.CreateLinkedTokenSource(
                _lifetimeToken, cancellationToken);
        }
    }

    private bool HandleLeaveFailure(Exception exception)
    {
        ClientFailureReason reason = GrpcClientFailures.GetReason(exception);
        if (reason == ClientFailureReason.NotFound)
        {
            return true;
        }
        ReportFailure(reason, false, false);
        return false;
    }

    private async Task ObserveAsync(CancellationToken cancellationToken)
    {
        await Task.Yield();
        try
        {
            using CancellationTokenSource observation = CreateCancellation(cancellationToken);
            CancellationToken token = observation.Token;
            bool fullSnapshot = false;
            bool finished = IsFinished(Room);
            PublishCurrent();
            if (!finished)
            {
                token.ThrowIfCancellationRequested();
                finished = await TryObserveAsync(fullSnapshot, token).ConfigureAwait(false);
                if (!finished)
                {
                    await RecoverObservationAsync(token).ConfigureAwait(false);
                }
            }
        }
        catch (Exception exception) when (_lifetimeToken.IsCancellationRequested
            || GrpcCallPolicy.IsRequestedCancellation(exception, cancellationToken))
        {
            Trace.TraceInformation("Room observation stopped with its owner.");
        }
        catch (Exception exception)
        {
            Trace.TraceWarning("Room observation failed.");
            ReportFailure(GrpcClientFailures.GetReason(exception), false, true);
        }
    }

    private async Task RecoverObservationAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource timeout = new CancellationTokenSource(
            recoveryTimeout, _timeProvider);
        using CancellationTokenSource recovery = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken, timeout.Token);
        try
        {
            bool finished = false;
            while (!finished)
            {
                ReportDisconnected();
                await Task.Delay(reconnectDelay, recovery.Token).ConfigureAwait(false);
                finished = await TryObserveAsync(true, recovery.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested
            && !cancellationToken.IsCancellationRequested)
        {
            FinishRecovery();
        }
        catch (RpcException) when (timeout.IsCancellationRequested
            && !cancellationToken.IsCancellationRequested)
        {
            FinishRecovery();
        }
        catch (ClientRequestException) when (timeout.IsCancellationRequested
            && !cancellationToken.IsCancellationRequested)
        {
            FinishRecovery();
        }
    }

    private void FinishRecovery()
    {
        ReportFailure(ClientFailureReason.Timeout, false, true);
        PublishCurrent(returnToLobby: true);
    }

    private async Task<bool> TryObserveAsync(bool fullSnapshot, CancellationToken token)
    {
        bool finished = false;
        try
        {
            WatchRoomRequest request = new WatchRoomRequest { RoomId = _roomId };
            if (!fullSnapshot)
            {
                request.FromVersion = Room.Version;
            }
            await foreach (RoomSnapshot room in _client.WatchRoomAsync(request, token)
                .ConfigureAwait(false))
            {
                token.ThrowIfCancellationRequested();
                finished = await ApplyObservedRoomAsync(room, token).ConfigureAwait(false);
                if (finished)
                {
                    break;
                }
            }
        }
        catch (RpcException exception)
            when (!GrpcCallPolicy.IsRequestedCancellation(exception, token))
        {
            finished = HandleObservationFailure(exception);
        }
        catch (ClientRequestException exception)
            when (!GrpcCallPolicy.IsRequestedCancellation(exception, token))
        {
            finished = HandleObservationFailure(exception);
        }
        catch (OperationCanceledException exception) when (!token.IsCancellationRequested)
        {
            finished = HandleObservationFailure(exception);
        }
        catch (IOException)
        {
            _roomConnectionLost = true;
            ReportFailure(ClientFailureReason.RequestFailed, false, true);
        }
        return finished;
    }

    private bool HandleObservationFailure(Exception exception)
    {
        ClientFailureReason reason = GrpcClientFailures.GetReason(exception);
        _roomConnectionLost |= reason is ClientFailureReason.Unavailable
            or ClientFailureReason.Timeout or ClientFailureReason.Cancelled;
        ReportFailure(reason, false, true);
        return reason is ClientFailureReason.SessionExpired
            or ClientFailureReason.PermissionDenied or ClientFailureReason.NotFound;
    }

    private async Task<bool> ApplyObservedRoomAsync(RoomSnapshot room, CancellationToken token)
    {
        if (!ApplyRoom(room))
        {
            return false;
        }
        if (IsFinished(room))
        {
            return true;
        }
        if (_roomConnectionLost)
        {
            await LeaveAfterReconnectAsync(token).ConfigureAwait(false);
            PublishCurrent(returnToLobby: true);
            return true;
        }
        if (room.StartAttemptId.Length != 0)
        {
            await ConfirmRoomStartAsync(room, token).ConfigureAwait(false);
        }
        return false;
    }

    private async Task LeaveAfterReconnectAsync(CancellationToken token)
    {
        try
        {
            await _client.LeaveRoomAsync(_roomId, token).ConfigureAwait(false);
        }
        catch (Exception exception) when (GrpcClientFailures.IsTransportFailure(exception)
            && GrpcClientFailures.GetReason(exception) is ClientFailureReason.NotFound
                or ClientFailureReason.PermissionDenied or ClientFailureReason.RequestFailed)
        {
            Trace.TraceInformation("The reconnected client has already left the private room.");
        }
    }

    private async Task ConfirmRoomStartAsync(RoomSnapshot room, CancellationToken token)
    {
        var request = new ConfirmRoomStartRequest
        {
            RoomId = room.RoomId,
            AttemptId = room.StartAttemptId
        };
        try
        {
            await _client.ConfirmRoomStartAsync(request, token).ConfigureAwait(false);
        }
        catch (Exception exception) when (GrpcClientFailures.IsTransportFailure(exception)
            && !GrpcCallPolicy.IsRequestedCancellation(exception, token))
        {
            Trace.TraceInformation("Room start confirmation ended.");
        }
    }

    private async Task<bool> ConfirmConfigurationAsync(int captureGoal, CancellationToken token)
    {
        RoomSnapshot room = Room;
        if (captureGoal != room.Configuration.CaptureGoal)
        {
            RoomConfiguration configuration = room.Configuration.Clone();
            configuration.CaptureGoal = captureGoal;
            UpdateRoomConfigurationRequest request = new UpdateRoomConfigurationRequest
            {
                RoomId = _roomId,
                Configuration = configuration,
                ExpectedVersion = room.Version
            };
            RoomSnapshot confirmed = await _client.UpdateRoomConfigurationAsync(request, token)
                .ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            ApplyRoom(confirmed);
        }
        RoomSnapshot current = Room;
        return current.State == RoomState.Waiting
            && current.Configuration.CaptureGoal == captureGoal
            && current.Participants.Any(participant => !participant.IsHost);
    }

    private async Task RecoverStartAsync(ClientFailureReason failure, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        ReportFailure(failure, true, true);
        try
        {
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(
                token);
            timeout.CancelAfter(TimeSpan.FromSeconds(GrpcCallPolicy.RequestTimeoutSeconds));
            WatchRoomRequest request = new WatchRoomRequest { RoomId = _roomId };
            await foreach (RoomSnapshot room in _client.WatchRoomAsync(request, timeout.Token)
                .ConfigureAwait(false))
            {
                timeout.Token.ThrowIfCancellationRequested();
                if (ApplyRoom(room))
                {
                    ReportFailure(failure, true, false);
                    break;
                }
            }
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            Trace.TraceWarning("Room state recovery failed.");
            ReportFailure(GrpcClientFailures.GetReason(exception), false, true);
        }
    }

    private bool ApplyRoom(RoomSnapshot room)
    {
        lock (_sync)
        {
            if (_isDisposed || room.RoomId != _roomId || room.Version < _room.Version)
            {
                return false;
            }
            _room = room.Clone();
            if (!_isSynchronized)
            {
                _failure = ClientFailureReason.None;
                _isStartRecovery = false;
            }
            _isSynchronized = true;
        }
        PublishCurrent();
        return true;
    }

    private void ReportDisconnected()
    {
        lock (_sync)
        {
            if (_failure == ClientFailureReason.None)
            {
                _failure = ClientFailureReason.Unavailable;
            }
            _isSynchronized = false;
        }
        PublishCurrent();
    }

    private void ReportFailure(ClientFailureReason failure, bool isStartRecovery,
        bool loseSynchronization)
    {
        lock (_sync)
        {
            _failure = failure;
            _isStartRecovery = isStartRecovery;
            if (loseSynchronization)
            {
                _isSynchronized = false;
            }
        }
        PublishCurrent();
    }

    private void PublishCurrent(bool returnToLobby = false)
    {
        PrivateRoomSessionUpdate update;
        lock (_sync)
        {
            if (_isDisposed)
            {
                return;
            }
            update = new PrivateRoomSessionUpdate(_room.Clone(), _isSynchronized, _failure)
            {
                IsStartRecovery = _isStartRecovery,
                ReturnToLobby = returnToLobby
            };
        }
        Updated?.Invoke(update);
    }

    private static bool IsFinished(RoomSnapshot room)
    {
        return room.State == RoomState.Closed
            || (room.State == RoomState.Started && room.GameId > 0);
    }
}
