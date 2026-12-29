using System.Runtime.CompilerServices;
using System.Security.Cryptography;

using AtariGo.Contracts.Validation;
using AtariGo.Server.Features.Rooms.Application.Invitations;

namespace AtariGo.Server.Features.Rooms.Application;

public sealed class RoomsService : IRoomsService
{
    private const string InvitationCodeAlphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    private const int InvitationLifetimeMinutes = 2;
    private const int RoomLifetimeHours = 1;
    private const int StartConfirmationSeconds = 3;
    private const int StartRecoverySeconds = 30;

    private static readonly TimeSpan roomLifetime = TimeSpan.FromHours(RoomLifetimeHours);

    private static readonly TimeSpan invitationLifetime =
        TimeSpan.FromMinutes(InvitationLifetimeMinutes);

    private readonly object _roomLock = new object();
    private readonly Dictionary<int, RoomEntry> _rooms = new Dictionary<int, RoomEntry>();
    private readonly Dictionary<string, RoomEntry> _codes =
        new Dictionary<string, RoomEntry>(StringComparer.OrdinalIgnoreCase);
    private readonly TimeProvider _timeProvider;
    private readonly RoomInvitationRegistry _invitations;
    private readonly IRoomInvitationNotifier _invitationNotifier;
    private int _lastRoomId;

    public RoomsService(
        TimeProvider timeProvider,
        IRoomInvitationNotifier invitationNotifier,
        ILogger<RoomsService> logger)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(invitationNotifier);
        ArgumentNullException.ThrowIfNull(logger);
        _timeProvider = timeProvider;
        _invitationNotifier = invitationNotifier;
        _invitations = new RoomInvitationRegistry(invitationNotifier, logger);
    }

    public RoomOperationResult CreatePrivateRoom(
        LobbyParticipant host,
        LobbyConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(configuration);
        if (!IsValidConfiguration(configuration))
        {
            return new RoomOperationResult(RoomOperationStatus.InvalidConfiguration);
        }

        lock (_roomLock)
        {
            RemoveExpiredRooms();
            RoomEntry? existing = _rooms.Values.FirstOrDefault(
                entry => entry.Snapshot.Host.UserId == host.UserId
                    && entry.Snapshot.GameId is null);
            if (existing is not null)
            {
                return ReuseRoom(existing.Snapshot, configuration);
            }

            string invitationCode = CreateInvitationCode();
            int roomId = checked(_lastRoomId + 1);
            var room = new PrivateRoom(
                roomId, invitationCode, configuration)
            {
                Host = host
            };
            var entry = new RoomEntry(room, _timeProvider.GetUtcNow().Add(roomLifetime));
            _rooms.Add(roomId, entry);
            try
            {
                _codes.Add(invitationCode, entry);
            }
            catch
            {
                _rooms.Remove(roomId);
                throw;
            }

            _lastRoomId = roomId;
            return new RoomOperationResult(RoomOperationStatus.Success, room);
        }
    }

    public RoomOperationResult UpdateRoomConfiguration(
        UpdateRoomConfigurationCommand command,
        int userId)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Configuration);
        lock (_roomLock)
        {
            RemoveExpiredRooms();
            if (!_rooms.TryGetValue(command.RoomId, out RoomEntry? entry))
            {
                return new RoomOperationResult(RoomOperationStatus.NotFound);
            }

            RoomOperationStatus status = ValidateConfigurationUpdate(command, userId, entry);
            if (status != RoomOperationStatus.Success)
            {
                return new RoomOperationResult(status);
            }

            PrivateRoom room = entry.Snapshot;
            if (room.Configuration != command.Configuration)
            {
                entry.Publish(room with
                {
                    Configuration = command.Configuration,
                    Version = room.Version + 1
                });
            }

            return new RoomOperationResult(RoomOperationStatus.Success, entry.Snapshot);
        }
    }

    public RoomOperationResult JoinRoom(LobbyParticipant participant, RoomLocator locator)
    {
        ArgumentNullException.ThrowIfNull(participant);
        ArgumentNullException.ThrowIfNull(locator);
        lock (_roomLock)
        {
            RemoveExpiredRooms();
            RoomEntry? entry = FindRoom(locator);
            if (entry is null)
            {
                return new RoomOperationResult(RoomOperationStatus.NotFound);
            }

            PrivateRoom room = entry.Snapshot;
            bool isMember = IsMember(room, participant.UserId);
            if (!isMember && locator.RoomId > 0)
            {
                return new RoomOperationResult(RoomOperationStatus.NotMember);
            }

            return JoinParticipant(entry, participant, null);
        }
    }

    public RoomInvitationResult SendRoomInvitation(
        SendRoomInvitationCommand command,
        LobbyParticipant recipient,
        int senderId)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(recipient);
        lock (_roomLock)
        {
            RemoveExpiredRooms();
            if (!_rooms.TryGetValue(command.RoomId, out RoomEntry? room))
            {
                return new RoomInvitationResult(RoomInvitationOperationStatus.RoomUnavailable);
            }

            if (room.Snapshot.Host.UserId != senderId)
            {
                return new RoomInvitationResult(RoomInvitationOperationStatus.PermissionDenied);
            }

            if (!CanReceiveOpponent(room))
            {
                return new RoomInvitationResult(RoomInvitationOperationStatus.RoomUnavailable);
            }

            if (!command.SendByEmail && !_invitationNotifier.IsUserConnected(recipient.UserId))
            {
                return new RoomInvitationResult(RoomInvitationOperationStatus.RecipientOffline);
            }

            DateTimeOffset expiresAt = command.SendByEmail
                ? room.ExpiresAt : _timeProvider.GetUtcNow().Add(invitationLifetime);
            if (expiresAt > room.ExpiresAt)
            {
                expiresAt = room.ExpiresAt;
            }

            RoomInvitationEntry invitation = _invitations.Create(
                room.Snapshot, recipient, expiresAt);
            if (command.SendByEmail)
            {
                invitation = _invitations.ExtendExpiration(invitation, expiresAt);
            }
            return new RoomInvitationResult(RoomInvitationOperationStatus.Success, invitation);
        }
    }

    public IReadOnlyList<RoomInvitationEntry> ListRoomInvitations(int userId, int? roomId)
    {
        lock (_roomLock)
        {
            RemoveExpiredRooms();
            return _invitations.List(userId, roomId);
        }
    }

    public RoomInvitationResult RespondRoomInvitation(
        RespondRoomInvitationCommand command,
        LobbyParticipant participant)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(participant);
        lock (_roomLock)
        {
            RemoveExpiredRooms();
            RoomInvitationEntry? invitation = _invitations.Find(command.InvitationId);
            if (invitation is null)
            {
                return new RoomInvitationResult(RoomInvitationOperationStatus.NotFound);
            }

            if (invitation.Recipient.UserId != participant.UserId)
            {
                return new RoomInvitationResult(RoomInvitationOperationStatus.PermissionDenied);
            }

            if (invitation.State == RoomInvitationStatus.Accepted && command.Accept)
            {
                return GetAcceptedInvitation(invitation, participant.UserId);
            }

            if (invitation.State != RoomInvitationStatus.Pending)
            {
                return CreateRepeatedDecisionResult(invitation, command.Accept);
            }

            if (!command.Accept)
            {
                RoomInvitationEntry rejected = _invitations.Transition(
                    invitation, RoomInvitationStatus.Rejected);
                return new RoomInvitationResult(RoomInvitationOperationStatus.Success, rejected);
            }

            return AcceptRoomInvitation(invitation, participant);
        }
    }

    public RoomInvitationResult CancelRoomInvitation(long invitationId, int senderId)
    {
        lock (_roomLock)
        {
            RemoveExpiredRooms();
            RoomInvitationEntry? invitation = _invitations.Find(invitationId);
            if (invitation is null)
            {
                return new RoomInvitationResult(RoomInvitationOperationStatus.NotFound);
            }

            if (invitation.Sender.UserId != senderId)
            {
                return new RoomInvitationResult(RoomInvitationOperationStatus.PermissionDenied);
            }

            if (invitation.State == RoomInvitationStatus.Unavailable)
            {
                return new RoomInvitationResult(RoomInvitationOperationStatus.Success, invitation);
            }

            if (invitation.State != RoomInvitationStatus.Pending)
            {
                return new RoomInvitationResult(
                    RoomInvitationOperationStatus.InvitationUnavailable);
            }

            RoomInvitationEntry unavailable = _invitations.Transition(
                invitation, RoomInvitationStatus.Unavailable);
            return new RoomInvitationResult(RoomInvitationOperationStatus.Success, unavailable);
        }
    }

    public RoomInvitationEntry? FindRoomInvitation(long invitationId, int recipientId)
    {
        lock (_roomLock)
        {
            RemoveExpiredRooms();
            RoomInvitationEntry? invitation = _invitations.Find(invitationId);
            return invitation?.Recipient.UserId == recipientId ? invitation : null;
        }
    }

    public void RemoveExpiredRoomsAndInvitations()
    {
        lock (_roomLock)
        {
            RemoveExpiredRooms();
        }
    }

    public RoomOperationResult LeaveRoom(int userId, int roomId)
    {
        lock (_roomLock)
        {
            RemoveExpiredRooms();
            if (!_rooms.TryGetValue(roomId, out RoomEntry? entry))
            {
                return new RoomOperationResult(RoomOperationStatus.NotFound);
            }

            PrivateRoom room = entry.Snapshot;
            if (!IsMember(room, userId))
            {
                return new RoomOperationResult(RoomOperationStatus.NotMember);
            }

            if (TryLeaveDuringStart(entry, userId))
            {
                return new RoomOperationResult(RoomOperationStatus.Success, room);
            }
            if (entry.IsStarting || room.GameId is not null)
            {
                return new RoomOperationResult(RoomOperationStatus.StartInProgress);
            }

            if (room.Host.UserId == userId)
            {
                CloseRoom(entry, PrivateRoomNotice.HostClosedRoom);
            }
            else
            {
                entry.Publish(room with
                {
                    Opponent = null,
                    Version = room.Version + 1
                });
            }

            return new RoomOperationResult(RoomOperationStatus.Success, entry.Snapshot);
        }
    }

    public RoomStartReservationResult ReserveStart(RoomStartRequest startRequest)
    {
        ArgumentNullException.ThrowIfNull(startRequest);
        lock (_roomLock)
        {
            RemoveExpiredRooms();
            if (!_rooms.TryGetValue(startRequest.RoomId, out RoomEntry? entry))
            {
                return new RoomStartReservationResult(RoomOperationStatus.NotFound);
            }

            PrivateRoom snapshot = entry.Snapshot;
            RoomOperationStatus status = ValidateStart(startRequest, entry);
            if (status != RoomOperationStatus.Success)
            {
                return new RoomStartReservationResult(status, snapshot);
            }

            if (snapshot.GameId is not null)
            {
                return new RoomStartReservationResult(status, snapshot);
            }

            RoomStartReservation reservation = ClaimStart(entry,
                startRequest.RequirePlayerConfirmation);
            return new RoomStartReservationResult(status, reservation.Room, reservation);
        }
    }

    public RoomOperationStatus ConfirmStart(int roomId, Guid attemptId, int userId)
    {
        lock (_roomLock)
        {
            if (!_rooms.TryGetValue(roomId, out RoomEntry? entry))
            {
                return RoomOperationStatus.NotFound;
            }
            if (!IsMember(entry.Snapshot, userId))
            {
                return RoomOperationStatus.NotMember;
            }

            RoomStartConfirmation? confirmation = entry.StartConfirmation;
            if (entry.StartReservationId != attemptId || confirmation is null
                || entry.PendingDeparture != PrivateRoomNotice.None
                || _timeProvider.GetUtcNow() >= confirmation.Deadline)
            {
                return RoomOperationStatus.StartInterrupted;
            }

            confirmation.Confirm(entry.Snapshot.Host.UserId == userId);
            return RoomOperationStatus.Success;
        }
    }

    public async Task<bool> WaitForStartConfirmationAsync(RoomStartReservation reservation,
        CancellationToken cancellationToken)
    {
        RoomStartConfirmation? confirmation = reservation.Confirmation;
        if (confirmation is null)
        {
            return true;
        }

        await WaitForConfirmationSignalAsync(confirmation, cancellationToken);
        return ResolveStartConfirmation(reservation, confirmation);
    }

    public void RecordSavedStart(RoomStartReservation reservation, long gameId)
    {
        ArgumentNullException.ThrowIfNull(reservation);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gameId);
        lock (_roomLock)
        {
            if (!_rooms.TryGetValue(reservation.Room.RoomId, out RoomEntry? entry)
                || !IsCurrentStart(entry, reservation)
                || (entry.SavedStartGameId is long savedGameId && savedGameId != gameId))
            {
                throw new InvalidOperationException(
                    "The saved game does not match the reservation.");
            }

            entry.SavedStartGameId = gameId;
        }
    }

    public RoomOperationResult CompleteStart(
        RoomStartReservation reservation,
        long gameId,
        Action? initializeGame = null)
    {
        ArgumentNullException.ThrowIfNull(reservation);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gameId);
        lock (_roomLock)
        {
            if (!_rooms.TryGetValue(reservation.Room.RoomId, out RoomEntry? entry))
            {
                return new RoomOperationResult(RoomOperationStatus.NotFound);
            }

            PrivateRoom currentRoom = entry.Snapshot;
            if (currentRoom.GameId == gameId
                && entry.CompletedStartReservationId == reservation.ReservationId)
            {
                return new RoomOperationResult(RoomOperationStatus.Success, currentRoom);
            }

            RoomOperationStatus status = ValidateStartCompletion(entry, reservation, gameId);
            if (status != RoomOperationStatus.Success)
            {
                return new RoomOperationResult(status, currentRoom);
            }

            PrivateRoom startedRoom = currentRoom with
            {
                GameId = gameId,
                StartAttemptId = null,
                Notice = PrivateRoomNotice.None,
                Version = currentRoom.Version + 1
            };
            _invitations.Invalidate(currentRoom.RoomId);
            initializeGame?.Invoke();
            entry.CompletedStartReservationId = reservation.ReservationId;
            entry.StartReservationId = null;
            entry.SavedStartGameId = null;
            entry.StartRecoveryDeadline = null;
            entry.StartConfirmation = null;
            entry.Publish(startedRoom);
            return new RoomOperationResult(RoomOperationStatus.Success, startedRoom);
        }
    }

    public void CancelStart(RoomStartReservation reservation,
        PrivateRoomNotice notice = PrivateRoomNotice.None)
    {
        ArgumentNullException.ThrowIfNull(reservation);
        lock (_roomLock)
        {
            if (!_rooms.TryGetValue(reservation.Room.RoomId, out RoomEntry? entry)
                || entry.StartReservationId != reservation.ReservationId)
            {
                return;
            }

            ReleaseStart(entry, notice);
        }
    }

    public void PlayerDisconnected(int userId)
    {
        lock (_roomLock)
        {
            if (_invitationNotifier.IsUserConnected(userId))
            {
                return;
            }

            RoomEntry[] affected = _rooms.Values.Where(entry => entry.Snapshot.GameId is null
                && IsMember(entry.Snapshot, userId)).ToArray();
            foreach (RoomEntry entry in affected)
            {
                RecordDeparture(entry, userId);
            }
        }
    }

    public IReadOnlyList<RoomStartReservation> ReserveExpiredStarts()
    {
        lock (_roomLock)
        {
            DateTimeOffset now = _timeProvider.GetUtcNow();
            return _rooms.Values.Where(entry => CanCancelSavedStart(entry, now))
                .Select(entry => ClaimStart(entry, false)).ToArray();
        }
    }

    public void CloseCancelledStart(RoomStartReservation reservation)
    {
        ArgumentNullException.ThrowIfNull(reservation);
        lock (_roomLock)
        {
            if (_rooms.TryGetValue(reservation.Room.RoomId, out RoomEntry? entry)
                && IsCurrentStart(entry, reservation))
            {
                PrivateRoomNotice notice = entry.PendingDeparture == PrivateRoomNotice.None
                    ? PrivateRoomNotice.StartExpired : PrivateRoomNotice.SavedStartDisconnected;
                CloseRoom(entry, notice);
            }
        }
    }

    public async IAsyncEnumerable<RoomOperationResult> WatchRoomAsync(
        RoomObservation observation,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(observation);
        RoomEntry? entry = FindRoomById(observation.RoomId);
        if (entry is null)
        {
            yield return new RoomOperationResult(RoomOperationStatus.NotFound);
            yield break;
        }

        bool isWatching = true;
        while (isWatching)
        {
            RoomOperationResult result = await ReadRoomAsync(
                observation, entry, cancellationToken);
            yield return result;

            PrivateRoom? snapshot = result.Room;
            isWatching = snapshot is not null && !snapshot.IsClosed && snapshot.GameId is null
                && IsMember(snapshot, observation.UserId);
            if (snapshot is not null)
            {
                observation = observation with
                {
                    FromVersion = snapshot.Version
                };
            }
        }
    }

    private RoomOperationResult JoinParticipant(
        RoomEntry entry,
        LobbyParticipant participant,
        long? acceptedInvitationId)
    {
        PrivateRoom room = entry.Snapshot;
        if (IsMember(room, participant.UserId))
        {
            return new RoomOperationResult(RoomOperationStatus.Success, room);
        }

        if (!CanReceiveOpponent(entry))
        {
            return new RoomOperationResult(RoomOperationStatus.Full);
        }

        bool hasAnotherRoom = _rooms.Values.Any(other => other.Snapshot.RoomId != room.RoomId
            && other.Snapshot.GameId is null && IsMember(other.Snapshot, participant.UserId));
        if (hasAnotherRoom)
        {
            return new RoomOperationResult(RoomOperationStatus.AlreadyHosting);
        }

        entry.Publish(room with
        {
            Opponent = participant,
            Notice = PrivateRoomNotice.None,
            Version = room.Version + 1
        });
        _invitations.Invalidate(room.RoomId, acceptedInvitationId);
        return new RoomOperationResult(RoomOperationStatus.Success, entry.Snapshot);
    }

    private static bool CanReceiveOpponent(RoomEntry entry)
    {
        PrivateRoom room = entry.Snapshot;
        return !entry.IsStarting && !room.IsClosed && room.GameId is null
            && room.Opponent is null;
    }

    private RoomInvitationResult AcceptRoomInvitation(
        RoomInvitationEntry invitation,
        LobbyParticipant participant)
    {
        if (!_rooms.TryGetValue(invitation.RoomId, out RoomEntry? entry))
        {
            return new RoomInvitationResult(RoomInvitationOperationStatus.RoomUnavailable);
        }

        RoomOperationResult joined = JoinParticipant(entry, participant, invitation.InvitationId);
        if (joined.Status == RoomOperationStatus.AlreadyHosting)
        {
            return new RoomInvitationResult(RoomInvitationOperationStatus.AlreadyInRoom);
        }

        if (joined.Status != RoomOperationStatus.Success)
        {
            _invitations.Transition(invitation, RoomInvitationStatus.Unavailable);
            return new RoomInvitationResult(RoomInvitationOperationStatus.RoomUnavailable);
        }

        RoomInvitationEntry accepted = _invitations.Transition(
            invitation, RoomInvitationStatus.Accepted);
        return new RoomInvitationResult(
            RoomInvitationOperationStatus.Success, accepted, joined.Room);
    }

    private RoomInvitationResult GetAcceptedInvitation(RoomInvitationEntry invitation, int userId)
    {
        if (_rooms.TryGetValue(invitation.RoomId, out RoomEntry? room)
            && IsMember(room.Snapshot, userId))
        {
            return new RoomInvitationResult(
                RoomInvitationOperationStatus.Success, invitation, room.Snapshot);
        }

        return new RoomInvitationResult(RoomInvitationOperationStatus.RoomUnavailable);
    }

    private static RoomInvitationResult CreateRepeatedDecisionResult(
        RoomInvitationEntry invitation,
        bool accept)
    {
        bool repeatedRejection = !accept && invitation.State == RoomInvitationStatus.Rejected;
        return new RoomInvitationResult(repeatedRejection
            ? RoomInvitationOperationStatus.Success
            : RoomInvitationOperationStatus.InvitationUnavailable, invitation);
    }

    private static RoomOperationStatus ValidateConfigurationUpdate(
        UpdateRoomConfigurationCommand command,
        int userId,
        RoomEntry entry)
    {
        PrivateRoom room = entry.Snapshot;
        if (room.Host.UserId != userId)
        {
            return RoomOperationStatus.HostRequired;
        }

        if (room.IsClosed || entry.IsStarting || room.GameId is not null)
        {
            return RoomOperationStatus.StartInProgress;
        }

        if (room.Version != command.ExpectedVersion)
        {
            return RoomOperationStatus.VersionMismatch;
        }

        return IsValidConfiguration(command.Configuration)
            ? RoomOperationStatus.Success
            : RoomOperationStatus.InvalidConfiguration;
    }

    private RoomOperationStatus ValidateStart(RoomStartRequest request, RoomEntry entry)
    {
        PrivateRoom room = entry.Snapshot;
        if (room.Host.UserId != request.UserId)
        {
            return RoomOperationStatus.NotMember;
        }

        if (room.GameId is not null)
        {
            return RoomOperationStatus.Success;
        }

        if (entry.StartReservationId is not null
            || CanCancelSavedStart(entry, _timeProvider.GetUtcNow()))
        {
            return RoomOperationStatus.StartInProgress;
        }

        if (entry.SavedStartGameId is null && room.Version != request.ExpectedVersion)
        {
            return RoomOperationStatus.VersionMismatch;
        }

        if (room.Opponent is null)
        {
            return RoomOperationStatus.CannotStart;
        }

        return RoomOperationStatus.Success;
    }

    private async Task WaitForConfirmationSignalAsync(RoomStartConfirmation confirmation,
        CancellationToken cancellationToken)
    {
        TimeSpan remaining = confirmation.Deadline - _timeProvider.GetUtcNow();
        if (remaining <= TimeSpan.Zero)
        {
            return;
        }

        try
        {
            await confirmation.Ready.WaitAsync(remaining, _timeProvider, cancellationToken);
        }
        catch (TimeoutException)
        {
            cancellationToken.ThrowIfCancellationRequested();
        }
    }

    private bool ResolveStartConfirmation(RoomStartReservation reservation,
        RoomStartConfirmation confirmation)
    {
        lock (_roomLock)
        {
            if (!_rooms.TryGetValue(reservation.Room.RoomId, out RoomEntry? entry)
                || !IsCurrentStart(entry, reservation)
                || entry.PendingDeparture != PrivateRoomNotice.None)
            {
                return false;
            }
            if (confirmation.IsReady)
            {
                return true;
            }

            entry.PendingDeparture = confirmation.HostConfirmed
                ? PrivateRoomNotice.OpponentDisconnected : PrivateRoomNotice.HostDisconnected;
            return false;
        }
    }

    private static RoomOperationStatus ValidateStartCompletion(RoomEntry entry,
        RoomStartReservation reservation, long gameId)
    {
        if (!IsCurrentStart(entry, reservation)
            || (entry.SavedStartGameId is long savedGameId && savedGameId != gameId))
        {
            return RoomOperationStatus.StartInProgress;
        }
        if (entry.PendingDeparture != PrivateRoomNotice.None
            || entry.StartConfirmation is { IsReady: false })
        {
            return RoomOperationStatus.StartInterrupted;
        }
        return RoomOperationStatus.Success;
    }

    private static bool IsCurrentStart(RoomEntry entry, RoomStartReservation reservation)
    {
        return entry.StartReservationId == reservation.ReservationId
            && entry.Snapshot == reservation.Room;
    }

    private RoomStartReservation ClaimStart(RoomEntry entry, bool requireConfirmation)
    {
        Guid attemptId = Guid.NewGuid();
        entry.StartReservationId = attemptId;
        if (requireConfirmation)
        {
            DateTimeOffset deadline = _timeProvider.GetUtcNow()
                .AddSeconds(StartConfirmationSeconds);
            entry.StartConfirmation = new RoomStartConfirmation(deadline);
            PrivateRoom snapshot = entry.Snapshot;
            entry.Publish(snapshot with
            {
                StartAttemptId = attemptId,
                Notice = PrivateRoomNotice.None,
                Version = snapshot.Version + 1
            });
        }

        return new RoomStartReservation(attemptId, entry.Snapshot, entry.SavedStartGameId)
        {
            Confirmation = entry.StartConfirmation
        };
    }

    private void ReleaseStart(RoomEntry entry, PrivateRoomNotice notice = PrivateRoomNotice.None)
    {
        entry.StartReservationId = null;
        entry.StartConfirmation = null;
        DateTimeOffset now = _timeProvider.GetUtcNow();
        if (entry.SavedStartGameId is not null)
        {
            entry.StartRecoveryDeadline ??= now.AddSeconds(StartRecoverySeconds);
            PublishStartNotice(entry, PrivateRoomNotice.StartRecovery);
        }
        else if (entry.PendingDeparture != PrivateRoomNotice.None)
        {
            ApplyDeparture(entry);
        }
        else if (entry.ExpiresAt <= now)
        {
            CloseRoom(entry, PrivateRoomNotice.RoomExpired);
        }
        else if (entry.Snapshot.StartAttemptId is not null || notice != PrivateRoomNotice.None)
        {
            PublishStartNotice(entry, notice);
        }
    }

    private static void PublishStartNotice(RoomEntry entry, PrivateRoomNotice notice)
    {
        PrivateRoom room = entry.Snapshot;
        if (room.StartAttemptId is null && room.Notice == notice)
        {
            return;
        }
        entry.Publish(room with
        {
            StartAttemptId = null,
            Notice = notice,
            Version = room.Version + 1
        });
    }

    private static bool CanCancelSavedStart(RoomEntry entry, DateTimeOffset now)
    {
        return entry.SavedStartGameId is not null && entry.StartReservationId is null
            && (entry.PendingDeparture != PrivateRoomNotice.None
                || entry.StartRecoveryDeadline <= now);
    }

    private void RecordDeparture(RoomEntry entry, int userId)
    {
        bool isHost = entry.Snapshot.Host.UserId == userId;
        if (isHost || entry.PendingDeparture == PrivateRoomNotice.None)
        {
            entry.PendingDeparture = isHost
                ? PrivateRoomNotice.HostDisconnected : PrivateRoomNotice.OpponentDisconnected;
        }
        entry.StartConfirmation?.Interrupt();
        if (!entry.IsStarting)
        {
            ApplyDeparture(entry);
        }
    }

    private bool TryLeaveDuringStart(RoomEntry entry, int userId)
    {
        if (entry.Snapshot.GameId is not null
            || (entry.StartConfirmation is null && entry.SavedStartGameId is null))
        {
            return false;
        }
        RecordDeparture(entry, userId);
        return true;
    }

    private void ApplyDeparture(RoomEntry entry)
    {
        PrivateRoomNotice notice = entry.PendingDeparture;
        entry.PendingDeparture = PrivateRoomNotice.None;
        if (notice == PrivateRoomNotice.HostDisconnected)
        {
            CloseRoom(entry, notice);
            return;
        }

        PrivateRoom room = entry.Snapshot;
        entry.Publish(room with
        {
            Opponent = null,
            StartAttemptId = null,
            Notice = notice,
            Version = room.Version + 1
        });
    }

    private static RoomOperationResult ReuseRoom(
        PrivateRoom room,
        LobbyConfiguration configuration)
    {
        if (room.Configuration != configuration)
        {
            return new RoomOperationResult(RoomOperationStatus.AlreadyHosting);
        }

        return new RoomOperationResult(RoomOperationStatus.Success, room);
    }

    private RoomEntry? FindRoomById(int roomId)
    {
        lock (_roomLock)
        {
            RemoveExpiredRooms();
            _rooms.TryGetValue(roomId, out RoomEntry? entry);
            return entry;
        }
    }

    private async Task<RoomOperationResult> ReadRoomAsync(
        RoomObservation observation,
        RoomEntry entry,
        CancellationToken cancellationToken)
    {
        Task<PrivateRoom> nextSnapshot;
        lock (_roomLock)
        {
            PrivateRoom snapshot = entry.Snapshot;
            if (!IsMember(snapshot, observation.UserId))
            {
                return new RoomOperationResult(RoomOperationStatus.NotMember);
            }

            if (snapshot.Version != observation.FromVersion || snapshot.IsClosed
                || snapshot.GameId is not null)
            {
                return new RoomOperationResult(RoomOperationStatus.Success, snapshot);
            }

            nextSnapshot = entry.Changed.Task;
        }

        PrivateRoom changed = await WaitForSnapshotAsync(entry, nextSnapshot, cancellationToken);
        return new RoomOperationResult(RoomOperationStatus.Success, changed);
    }

    private static bool IsValidConfiguration(LobbyConfiguration configuration)
    {
        return PrivateRoomCaptureGoalRules.IsValid(configuration.CaptureGoal)
            && configuration.TurnTimeSeconds > 0
            && configuration.GameTimeSeconds >= 0;
    }

    private static bool IsMember(PrivateRoom room, int userId)
    {
        return room.Host.UserId == userId || room.Opponent?.UserId == userId;
    }

    private RoomEntry? FindRoom(RoomLocator locator)
    {
        RoomEntry? entry;
        if (locator.RoomId > 0)
        {
            _rooms.TryGetValue(locator.RoomId, out entry);
        }
        else
        {
            string code = locator.InvitationCode.Trim();
            if (!RoomInvitationCodeRules.IsValid(code))
            {
                return null;
            }
            _codes.TryGetValue(code, out entry);
        }

        return entry;
    }

    private string CreateInvitationCode()
    {
        string code;
        do
        {
            code = RandomNumberGenerator.GetString(InvitationCodeAlphabet,
                RoomInvitationCodeRules.GeneratedLength);
        }
        while (_codes.ContainsKey(code));

        return code;
    }

    private async Task<PrivateRoom> WaitForSnapshotAsync(
        RoomEntry entry,
        Task<PrivateRoom> nextSnapshot,
        CancellationToken cancellationToken)
    {
        PrivateRoom? snapshot = null;
        TimeSpan remaining = entry.ExpiresAt - _timeProvider.GetUtcNow();
        if (remaining > TimeSpan.Zero)
        {
            try
            {
                snapshot = await nextSnapshot.WaitAsync(
                    remaining, _timeProvider, cancellationToken);
            }
            catch (TimeoutException)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }
        }

        return snapshot ?? await CloseExpiredRoomAsync(entry, nextSnapshot)
            .WaitAsync(cancellationToken);
    }

    private Task<PrivateRoom> CloseExpiredRoomAsync(RoomEntry entry, Task<PrivateRoom> nextSnapshot)
    {
        lock (_roomLock)
        {
            if (!nextSnapshot.IsCompletedSuccessfully && !entry.IsStarting)
            {
                CloseRoom(entry, PrivateRoomNotice.RoomExpired);
            }

            return nextSnapshot;
        }
    }

    private void RemoveExpiredRooms()
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        _invitations.Expire(now);
        RoomEntry[] expiredRooms = _rooms.Values
            .Where(entry => !entry.IsStarting && entry.ExpiresAt <= now)
            .ToArray();
        foreach (RoomEntry entry in expiredRooms)
        {
            CloseRoom(entry, PrivateRoomNotice.RoomExpired);
        }
    }

    private void CloseRoom(RoomEntry entry, PrivateRoomNotice notice)
    {
        PrivateRoom room = entry.Snapshot;
        _invitations.Invalidate(room.RoomId);
        _rooms.Remove(room.RoomId);
        _codes.Remove(room.InvitationCode);
        entry.Publish(room with
        {
            IsClosed = true,
            StartAttemptId = null,
            Notice = notice,
            Version = room.Version + 1
        });
    }
}
