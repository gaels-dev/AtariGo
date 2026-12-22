using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Contracts.Validation;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Tests.RoomInvitations;

namespace AtariGo.Server.Tests.Rooms;

[TestClass]
[TestCategory("Unit")]
public sealed class RoomsServiceTests
{
    private const long SavedGameId = 42;

    [TestMethod]
    public async Task ReserveStart_RequiresFreshConfirmationsFromBothPlayersAsync()
    {
        // Arrange
        var time = new ManualTimeProvider();
        using var connections = new SessionConnectionRegistry();
        var service = new RoomsService(time, connections, NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId)
        {
            RequirePlayerConfirmation = true
        };
        RoomStartReservation start = service.ReserveStart(request).Reservation!;
        int opponentId = room.Opponent!.UserId;

        // Act
        RoomOperationStatus foreign = service.ConfirmStart(room.RoomId, start.ReservationId, 99);
        RoomOperationStatus stale = service.ConfirmStart(room.RoomId, Guid.NewGuid(), opponentId);
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        RoomOperationResult early = service.CompleteStart(start, SavedGameId);
        service.ConfirmStart(room.RoomId, start.ReservationId, opponentId);
        bool ready = await service.WaitForStartConfirmationAsync(start, CancellationToken.None);
        RoomOperationResult finished = service.CompleteStart(start, SavedGameId);

        // Assert
        Assert.AreEqual(start.ReservationId, start.Room.StartAttemptId);
        Assert.AreEqual(RoomOperationStatus.NotMember, foreign);
        Assert.AreEqual(RoomOperationStatus.StartInterrupted, stale);
        Assert.AreEqual(RoomOperationStatus.StartInterrupted, early.Status);
        Assert.IsTrue(ready);
        Assert.AreEqual(SavedGameId, finished.Room?.GameId);
        Assert.IsNull(finished.Room?.StartAttemptId);
    }

    [TestMethod]
    [DataRow(true, PrivateRoomNotice.OpponentDisconnected)]
    [DataRow(false, PrivateRoomNotice.HostDisconnected)]
    public async Task ReserveStart_MissingConfirmation_PublishesDepartureAsync(bool hostConfirms,
        PrivateRoomNotice expected)
    {
        // Arrange
        var time = new ManualTimeProvider();
        using var connections = new SessionConnectionRegistry();
        var service = new RoomsService(time, connections, NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        int confirmingPlayer = hostConfirms ? room.Host.UserId : room.Opponent!.UserId;
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId)
        {
            RequirePlayerConfirmation = true
        };
        RoomStartReservation start = service.ReserveStart(request).Reservation!;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using IAsyncEnumerator<RoomOperationResult> watcher = service.WatchRoomAsync(
            new RoomObservation(confirmingPlayer, room.RoomId, start.Room.Version), timeout.Token)
            .GetAsyncEnumerator();

        // Act
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, confirmingPlayer);
        time.Advance(TimeSpan.FromSeconds(3));
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);

        // Assert
        Assert.IsFalse(ready);
        Assert.IsTrue(await update);
        Assert.AreEqual(expected, watcher.Current.Room?.Notice);
        Assert.AreEqual(!hostConfirms, watcher.Current.Room?.IsClosed);
        Assert.IsNull(watcher.Current.Room?.GameId);
        if (hostConfirms)
        {
            Assert.IsNull(watcher.Current.Room?.Opponent);
        }
    }

    [TestMethod]
    [DataRow(true, PrivateRoomNotice.HostDisconnected)]
    [DataRow(false, PrivateRoomNotice.OpponentDisconnected)]
    public async Task PlayerDisconnected_WaitingRoom_NotifiesRemainingPlayerAsync(bool isHost,
        PrivateRoomNotice expected)
    {
        // Arrange
        using var connections = new SessionConnectionRegistry();
        var service = new RoomsService(TimeProvider.System, connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        int departed = isHost ? room.Host.UserId : room.Opponent!.UserId;
        int remaining = isHost ? room.Opponent!.UserId : room.Host.UserId;
        using SessionConnectionLease connection = connections.Register(
            new SessionConnectionInfo(departed, departed, "Player"))!;
        connections.PlayerDisconnected += service.PlayerDisconnected;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using IAsyncEnumerator<RoomOperationResult> watcher = service.WatchRoomAsync(
            new RoomObservation(remaining, room.RoomId, room.Version), timeout.Token)
            .GetAsyncEnumerator();

        // Act
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        connections.Remove(connection);

        // Assert
        Assert.IsTrue(await update);
        Assert.AreEqual(expected, watcher.Current.Room?.Notice);
        Assert.AreEqual(isHost, watcher.Current.Room?.IsClosed);
        if (!isHost)
        {
            Assert.IsNull(watcher.Current.Room?.Opponent);
        }
    }

    [TestMethod]
    [DataRow(1, RoomOperationStatus.Success)]
    [DataRow(3, RoomOperationStatus.Success)]
    [DataRow(5, RoomOperationStatus.Success)]
    [DataRow(-1, RoomOperationStatus.InvalidConfiguration)]
    [DataRow(0, RoomOperationStatus.InvalidConfiguration)]
    [DataRow(2, RoomOperationStatus.InvalidConfiguration)]
    [DataRow(4, RoomOperationStatus.InvalidConfiguration)]
    [DataRow(6, RoomOperationStatus.InvalidConfiguration)]
    [DataRow(int.MaxValue, RoomOperationStatus.InvalidConfiguration)]
    public void CreatePrivateRoom_CaptureGoal_EnforcesAllowedOptions(int goal,
        RoomOperationStatus expectedStatus)
    {
        // Arrange
        RoomsService service = new RoomsService(TimeProvider.System,
            new SessionConnectionRegistry(), NullLogger<RoomsService>.Instance);

        // Act
        RoomOperationResult result = service.CreatePrivateRoom(new LobbyParticipant(1, "Host"),
            new LobbyConfiguration(goal, 0, 30));

        // Assert
        Assert.AreEqual(expectedStatus, result.Status);
        if (expectedStatus == RoomOperationStatus.Success)
        {
            Assert.AreEqual(goal, result.Room?.Configuration.CaptureGoal);
        }
        else
        {
            Assert.IsNull(result.Room);
        }
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    [DataRow(5)]
    public void UpdateRoomConfiguration_HostCaptureGoal_ConfirmsAllowedSelection(int goal)
    {
        // Arrange
        RoomsService service = new RoomsService(TimeProvider.System,
            new SessionConnectionRegistry(), NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(room.RoomId,
            new LobbyConfiguration(goal, 0, 30), room.Version);

        // Act
        RoomOperationResult result = service.UpdateRoomConfiguration(command, room.Host.UserId);

        // Assert
        Assert.AreEqual(RoomOperationStatus.Success, result.Status);
        Assert.AreEqual(goal, result.Room?.Configuration.CaptureGoal);
    }

    [TestMethod]
    public void CreatePrivateRoom_NewRooms_GeneratesUniqueSixCharacterCodesThatAllowJoining()
    {
        RoomsService service = new RoomsService(TimeProvider.System,
            new SessionConnectionRegistry(), NullLogger<RoomsService>.Instance);
        HashSet<string> codes = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 1; index <= 32; index++)
        {
            PrivateRoom room = service.CreatePrivateRoom(new LobbyParticipant(index, "Host"),
                new LobbyConfiguration(1, 0, 30)).Room!;

            Assert.AreEqual(6, room.InvitationCode.Length);
            Assert.IsTrue(RoomInvitationCodeRules.IsValid(room.InvitationCode));
            Assert.IsTrue(codes.Add(room.InvitationCode));
        }
        PrivateRoom first = service.CreatePrivateRoom(new LobbyParticipant(100, "Host"),
            new LobbyConfiguration(1, 0, 30)).Room!;

        RoomOperationResult joined = service.JoinRoom(new LobbyParticipant(101, "Opponent"),
            new RoomLocator(0, first.InvitationCode));

        Assert.AreEqual(RoomOperationStatus.Success, joined.Status);
        Assert.AreEqual(first.RoomId, joined.Room!.RoomId);
    }

    [TestMethod]
    public async Task ReserveStart_ConcurrentRequests_PublishesOnlyConfirmedGameAsync()
    {
        // Arrange
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using IAsyncEnumerator<RoomOperationResult> observer = service.WatchRoomAsync(
            new RoomObservation(room.Opponent!.UserId, room.RoomId, room.Version),
            timeout.Token).GetAsyncEnumerator();
        int initializationCount = 0;
        Action initializeGame = () => initializationCount++;

        // Act
        Task<bool> nextUpdate = observer.MoveNextAsync().AsTask();
        RoomStartReservation reservation = service.ReserveStart(request).Reservation!;
        RoomStartReservationResult competingStart = service.ReserveStart(request);
        bool publishedBeforeSaving = nextUpdate.IsCompleted;
        RoomOperationResult confirmed = service.CompleteStart(reservation, SavedGameId,
            initializeGame);
        RoomOperationResult repeatedConfirmation = service.CompleteStart(
            reservation, SavedGameId, initializeGame);
        bool received = await nextUpdate;
        RoomStartReservationResult retried = service.ReserveStart(request);

        // Assert
        Assert.IsFalse(publishedBeforeSaving);
        Assert.AreEqual(RoomOperationStatus.StartInProgress, competingStart.Status);
        Assert.IsTrue(received);
        Assert.AreEqual(SavedGameId, confirmed.Room?.GameId);
        Assert.AreEqual(confirmed.Room, repeatedConfirmation.Room);
        Assert.AreEqual(RoomOperationStatus.Success, repeatedConfirmation.Status);
        Assert.AreEqual(1, initializationCount);
        Assert.AreEqual(confirmed.Room, observer.Current.Room);
        Assert.AreEqual(confirmed.Room, retried.Room);
        Assert.IsNull(retried.Reservation);
    }

    [TestMethod]
    public void ReserveStart_StaleVersionOrOpponent_RejectsStart()
    {
        // Arrange
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var stale = new RoomStartRequest(room.RoomId, room.Version - 1, room.Host.UserId);
        var opponent = new RoomStartRequest(room.RoomId, room.Version, room.Opponent!.UserId);

        // Act
        RoomStartReservationResult staleStart = service.ReserveStart(stale);
        RoomStartReservationResult opponentStart = service.ReserveStart(opponent);

        // Assert
        Assert.AreEqual(RoomOperationStatus.VersionMismatch, staleStart.Status);
        Assert.AreEqual(RoomOperationStatus.NotMember, opponentStart.Status);
    }

    [TestMethod]
    public void CancelStart_ActiveReservation_ReleasesForRetry()
    {
        // Arrange
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);

        // Act
        RoomStartReservation reservation = service.ReserveStart(request).Reservation!;
        service.CancelStart(reservation);
        RoomStartReservationResult retried = service.ReserveStart(request);
        RoomOperationResult confirmed = service.CompleteStart(
            retried.Reservation!, SavedGameId);

        // Assert
        Assert.AreEqual(RoomOperationStatus.Success, retried.Status);
        Assert.AreEqual(SavedGameId, confirmed.Room?.GameId);
    }

    [TestMethod]
    public void ReserveStart_SavedGameRetry_ProtectsCurrentReservation()
    {
        // Arrange
        using var connections = new SessionConnectionRegistry();
        var service = new RoomsService(TimeProvider.System, connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        RoomStartReservation original = service.ReserveStart(request).Reservation!;
        service.RecordSavedStart(original, SavedGameId);

        // Act
        RoomStartReservationResult active = service.ReserveStart(request);
        service.CancelStart(original);
        RoomStartReservation retry = service.ReserveStart(request).Reservation!;
        service.CancelStart(original);
        RoomStartReservationResult competing = service.ReserveStart(request);
        RoomOperationResult stale = service.CompleteStart(original, SavedGameId);
        RoomOperationResult wrongGame = service.CompleteStart(retry, SavedGameId + 1);
        RoomOperationResult confirmed = service.CompleteStart(retry, SavedGameId);

        // Assert
        Assert.AreEqual(RoomOperationStatus.StartInProgress, active.Status);
        Assert.AreEqual(SavedGameId, retry.SavedGameId);
        Assert.AreNotEqual(original.ReservationId, retry.ReservationId);
        Assert.AreEqual(RoomOperationStatus.StartInProgress, competing.Status);
        Assert.AreEqual(RoomOperationStatus.StartInProgress, stale.Status);
        Assert.AreEqual(RoomOperationStatus.StartInProgress, wrongGame.Status);
        Assert.AreEqual(RoomOperationStatus.Success, confirmed.Status);
        Assert.AreEqual(SavedGameId, confirmed.Room?.GameId);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_Host_UpdatesBothObserversAndStartConfigurationAsync()
    {
        // Arrange
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using IAsyncEnumerator<RoomOperationResult> host = service.WatchRoomAsync(
            new RoomObservation(room.Host.UserId, room.RoomId, room.Version), timeout.Token)
            .GetAsyncEnumerator();
        await using IAsyncEnumerator<RoomOperationResult> guest = service.WatchRoomAsync(
            new RoomObservation(room.Opponent!.UserId, room.RoomId, room.Version), timeout.Token)
            .GetAsyncEnumerator();
        Task<bool> hostUpdate = host.MoveNextAsync().AsTask();
        Task<bool> guestUpdate = guest.MoveNextAsync().AsTask();
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, 600, 30), room.Version);
        PrivateRoom? persisted = null;

        // Act
        RoomOperationResult updated = service.UpdateRoomConfiguration(command, room.Host.UserId);
        bool[] received = await Task.WhenAll(hostUpdate, guestUpdate);
        RoomStartReservation reservation = service.ReserveStart(
            new RoomStartRequest(room.RoomId, room.Version + 1, room.Host.UserId))
            .Reservation!;
        persisted = reservation.Room;
        RoomOperationResult started = service.CompleteStart(reservation, SavedGameId);

        // Assert
        Assert.IsTrue(received.All(value => value));
        Assert.AreEqual(RoomOperationStatus.Success, updated.Status);
        Assert.AreEqual(room.Version + 1, updated.Room?.Version);
        Assert.AreEqual(updated.Room, host.Current.Room);
        Assert.AreEqual(updated.Room, guest.Current.Room);
        Assert.AreEqual(command.Configuration, persisted?.Configuration);
        Assert.AreEqual(SavedGameId, started.Room?.GameId);
    }

    [TestMethod]
    [DataRow(2)]
    [DataRow(3)]
    public void UpdateRoomConfiguration_NonHost_RejectsAndPreservesRoom(int userId)
    {
        // Arrange
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, 600, 30), room.Version);

        // Act
        RoomOperationResult result = service.UpdateRoomConfiguration(command, userId);
        RoomOperationResult current = service.JoinRoom(
            room.Host, new RoomLocator(room.RoomId, string.Empty));

        // Assert
        Assert.AreEqual(RoomOperationStatus.HostRequired, result.Status);
        Assert.AreEqual(room, current.Room);
    }

    [TestMethod]
    [DataRow(2, 600, 30)]
    [DataRow(3, 600, 0)]
    [DataRow(3, -1, 30)]
    public void UpdateRoomConfiguration_InvalidValues_PreservesVersion(
        int captureGoal, int gameSeconds, int turnSeconds)
    {
        // Arrange
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId,
            new LobbyConfiguration(captureGoal, gameSeconds, turnSeconds),
            room.Version);

        // Act
        RoomOperationResult result = service.UpdateRoomConfiguration(command, room.Host.UserId);
        RoomOperationResult current = service.JoinRoom(
            room.Host, new RoomLocator(room.RoomId, string.Empty));

        // Assert
        Assert.AreEqual(RoomOperationStatus.InvalidConfiguration, result.Status);
        Assert.AreEqual(room, current.Room);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(20)]
    public void UpdateRoomConfiguration_IndependentTurnClock_AcceptsWithoutSharedTime(
        int legacySeconds)
    {
        // Arrange
        var service = new RoomsService(TimeProvider.System, new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(room.RoomId,
            new LobbyConfiguration(3, legacySeconds, 30), room.Version);
        // Act
        RoomOperationResult result = service.UpdateRoomConfiguration(command, room.Host.UserId);
        // Assert
        Assert.AreEqual(RoomOperationStatus.Success, result.Status);
        Assert.AreEqual(30, result.Room!.Configuration.TurnTimeSeconds);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_UpdateBeforeStart_RejectsStaleStartAndUpdateAsync()
    {
        // Arrange
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, 600, 30), room.Version);

        // Act
        RoomOperationResult first = service.UpdateRoomConfiguration(command, room.Host.UserId);
        RoomOperationResult stale = service.UpdateRoomConfiguration(command, room.Host.UserId);
        RoomStartReservationResult start = service.ReserveStart(
            new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId));

        // Assert
        Assert.AreEqual(RoomOperationStatus.Success, first.Status);
        Assert.AreEqual(RoomOperationStatus.VersionMismatch, stale.Status);
        Assert.AreEqual(RoomOperationStatus.VersionMismatch, start.Status);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_StartReservedOrCompleted_RejectsChange()
    {
        // Arrange
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, 600, 30), room.Version);

        // Act
        RoomStartReservation reservation = service.ReserveStart(
            new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId))
            .Reservation!;
        RoomOperationResult reserved = service.UpdateRoomConfiguration(command, room.Host.UserId);
        RoomOperationResult started = service.CompleteStart(reservation, SavedGameId);
        RoomOperationResult completed = service.UpdateRoomConfiguration(
            command with
            {
                ExpectedVersion = started.Room!.Version
            }, room.Host.UserId);

        // Assert
        Assert.AreEqual(RoomOperationStatus.StartInProgress, reserved.Status);
        Assert.AreEqual(RoomOperationStatus.StartInProgress, completed.Status);
        Assert.AreEqual(room.Configuration, started.Room?.Configuration);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_IdenticalOrClosedRoom_DoesNotCreateNewVersion()
    {
        // Arrange
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId, room.Configuration, room.Version);

        // Act
        RoomOperationResult unchanged = service.UpdateRoomConfiguration(command, room.Host.UserId);
        service.LeaveRoom(room.Host.UserId, room.RoomId);
        RoomOperationResult closed = service.UpdateRoomConfiguration(command, room.Host.UserId);
        RoomOperationResult unknown = service.UpdateRoomConfiguration(
            command with
            {
                RoomId = int.MaxValue
            }, room.Host.UserId);

        // Assert
        Assert.AreEqual(RoomOperationStatus.Success, unchanged.Status);
        Assert.AreEqual(room, unchanged.Room);
        Assert.AreEqual(RoomOperationStatus.NotFound, closed.Status);
        Assert.AreEqual(RoomOperationStatus.NotFound, unknown.Status);
    }

    private static PrivateRoom CreateRoomWithOpponent(RoomsService service)
    {
        RoomOperationResult created = service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"),
            new LobbyConfiguration(5, 600, 30));
        var locator = new RoomLocator(0, created.Room!.InvitationCode);
        RoomOperationResult joined = service.JoinRoom(new LobbyParticipant(2, "Opponent"), locator);
        return joined.Room!;
    }

}
