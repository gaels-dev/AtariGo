using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Tests.Support;
using AtariGo.Contracts.Validation;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Tests.Features.Rooms.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class RoomsServiceTests
{
    private const long SavedGameId = 42;
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    public async Task CompleteStart_BothPlayersConfirm_PublishesStartedRoomAsync()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);

        // Act
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Opponent!.UserId);
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        RoomOperationResult finished = service.CompleteStart(start, SavedGameId);

        // Assert
        Assert.AreEqual(start.ReservationId, start.Room.StartAttemptId);
        Assert.IsTrue(ready);
        Assert.AreEqual(SavedGameId, finished.Room?.GameId);
        Assert.IsNull(finished.Room?.StartAttemptId);
    }

    [TestMethod]
    public void ConfirmStart_ForeignPlayer_RejectsConfirmation()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation start = ReserveStart(context.Service, room, true);

        // Act
        RoomOperationStatus confirmation = context.Service.ConfirmStart(
            room.RoomId, start.ReservationId, 99);

        // Assert
        Assert.AreEqual(RoomOperationStatus.NotMember, confirmation);
    }

    [TestMethod]
    public void ConfirmStart_UnknownAttempt_RejectsConfirmation()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        ReserveStart(context.Service, room, true);

        // Act
        RoomOperationStatus confirmation = context.Service.ConfirmStart(
            room.RoomId, Guid.NewGuid(), room.Opponent!.UserId);

        // Assert
        Assert.AreEqual(RoomOperationStatus.StartInterrupted, confirmation);
    }

    [TestMethod]
    public void CompleteStart_OnlyHostConfirms_DoesNotPublishGame()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation start = ReserveStart(context.Service, room, true);
        context.Service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);

        // Act
        RoomOperationResult completion = context.Service.CompleteStart(start, SavedGameId);

        // Assert
        Assert.AreEqual(RoomOperationStatus.StartInterrupted, completion.Status);
        Assert.IsNull(completion.Room?.GameId);
    }

    [TestMethod]
    public async Task ReserveStart_OpponentDoesNotConfirm_ReturnsHostToWaitingRoomAsync()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(
            service, new RoomObservation(room.Host.UserId, room.RoomId, start.Room.Version),
            timeout.Token);

        // Act
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        context.Time.Advance(TimeSpan.FromSeconds(3));
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        // Assert
        Assert.IsFalse(ready);
        Assert.AreEqual(PrivateRoomNotice.OpponentDisconnected, observed.Notice);
        Assert.IsFalse(observed.IsClosed);
        Assert.IsNull(observed.GameId);
        Assert.IsNull(observed.Opponent);
    }

    [TestMethod]
    public async Task ReserveStart_HostDoesNotConfirm_ClosesRoomForOpponentAsync()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(
            service, new RoomObservation(room.Opponent!.UserId, room.RoomId, start.Room.Version),
            timeout.Token);

        // Act
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Opponent.UserId);
        context.Time.Advance(TimeSpan.FromSeconds(3));
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        // Assert
        Assert.IsFalse(ready);
        Assert.AreEqual(PrivateRoomNotice.HostDisconnected, observed.Notice);
        Assert.IsTrue(observed.IsClosed);
        Assert.IsNull(observed.GameId);
    }

    [TestMethod]
    public async Task PlayerDisconnected_HostLeaves_ClosesRoomForOpponentAsync()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        using SessionConnectionLease connection = context.Connections.Register(
            new SessionConnectionInfo(room.Host.UserId, room.Host.UserId, "Host"))!;
        context.Connections.PlayerDisconnected += service.PlayerDisconnected;
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(service,
            new RoomObservation(room.Opponent!.UserId, room.RoomId, room.Version), timeout.Token);

        // Act
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        context.Connections.Remove(connection);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        // Assert
        Assert.AreEqual(PrivateRoomNotice.HostDisconnected, observed.Notice);
        Assert.IsTrue(observed.IsClosed);
    }

    [TestMethod]
    public async Task PlayerDisconnected_OpponentLeaves_ReturnsHostToWaitingRoomAsync()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        int opponentId = room.Opponent!.UserId;
        using SessionConnectionLease connection = context.Connections.Register(
            new SessionConnectionInfo(opponentId, opponentId, "Opponent"))!;
        context.Connections.PlayerDisconnected += service.PlayerDisconnected;
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(service,
            new RoomObservation(room.Host.UserId, room.RoomId, room.Version), timeout.Token);

        // Act
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        context.Connections.Remove(connection);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        // Assert
        Assert.AreEqual(PrivateRoomNotice.OpponentDisconnected, observed.Notice);
        Assert.IsFalse(observed.IsClosed);
        Assert.IsNull(observed.Opponent);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    [DataRow(5)]
    public void CreatePrivateRoom_AllowedCaptureGoal_CreatesConfiguredRoom(int goal)
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();

        // Act
        RoomOperationResult created = context.Service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"), new LobbyConfiguration(goal, 0, 30));

        // Assert
        Assert.AreEqual(RoomOperationStatus.Success, created.Status);
        Assert.AreEqual(goal, created.Room?.Configuration.CaptureGoal);
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(6)]
    [DataRow(int.MaxValue)]
    public void CreatePrivateRoom_InvalidCaptureGoal_DoesNotCreateRoom(int goal)
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();

        // Act
        RoomOperationResult created = context.Service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"), new LobbyConfiguration(goal, 0, 30));

        // Assert
        Assert.AreEqual(RoomOperationStatus.InvalidConfiguration, created.Status);
        Assert.IsNull(created.Room);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    [DataRow(5)]
    public void UpdateRoomConfiguration_HostCaptureGoal_ConfirmsAllowedSelection(int goal)
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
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
    public void CreatePrivateRoom_NewRoom_GeneratesValidInvitationCode()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();

        // Act
        PrivateRoom room = RequireRoom(context.Service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"), new LobbyConfiguration(1, 0, 30)));

        // Assert
        Assert.IsTrue(RoomInvitationCodeRules.IsValid(room.InvitationCode));
    }

    [TestMethod]
    public void CreatePrivateRoom_DifferentHosts_GeneratesUniqueInvitationCodes()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        const int roomCount = 32;
        List<string> codes = new List<string>();

        // Act
        for (int userId = 1; userId <= roomCount; userId++)
        {
            RoomOperationResult created = context.Service.CreatePrivateRoom(
                new LobbyParticipant(userId, "Host"), new LobbyConfiguration(1, 0, 30));
            codes.Add(RequireRoom(created).InvitationCode);
        }

        // Assert
        Assert.AreEqual(roomCount, codes.Distinct(StringComparer.Ordinal).Count());
    }

    [TestMethod]
    public void JoinRoom_GeneratedInvitationCode_EntersMatchingRoom()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = RequireRoom(context.Service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"), new LobbyConfiguration(1, 0, 30)));

        // Act
        RoomOperationResult joined = context.Service.JoinRoom(new LobbyParticipant(2, "Opponent"),
            new RoomLocator(0, room.InvitationCode));

        // Assert
        Assert.AreEqual(RoomOperationStatus.Success, joined.Status);
        Assert.AreEqual(room.RoomId, joined.Room?.RoomId);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ReserveStart_ActiveReservation_RejectsAnotherStart(bool gameSaved)
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation reservation = ReserveStart(context.Service, room);
        if (gameSaved)
        {
            context.Service.RecordSavedStart(reservation, SavedGameId);
        }

        // Act
        RoomStartReservationResult competing = context.Service.ReserveStart(
            CreateStartRequest(room));

        // Assert
        Assert.AreEqual(RoomOperationStatus.StartInProgress, competing.Status);
    }

    [TestMethod]
    public async Task CompleteStart_RepeatedConfirmation_PublishesConfirmedGameOnceAsync()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> observer = WatchRoom(service,
            new RoomObservation(room.Opponent!.UserId, room.RoomId, room.Version), timeout.Token);
        int initializationCount = 0;
        Action initializeGame = () => initializationCount++;

        // Act
        Task<bool> update = observer.MoveNextAsync().AsTask();
        RoomStartReservation reservation = ReserveStart(service, room);
        bool publishedBeforeCompletion = update.IsCompleted;
        RoomOperationResult confirmed = service.CompleteStart(
            reservation, SavedGameId, initializeGame);
        RoomOperationResult repeated = service.CompleteStart(
            reservation, SavedGameId, initializeGame);
        PrivateRoom observed = await ReadObservedRoomAsync(observer, update);
        PrivateRoom expected = room with { GameId = SavedGameId, Version = room.Version + 1 };

        // Assert
        Assert.IsFalse(publishedBeforeCompletion);
        Assert.AreEqual(expected, observed);
        Assert.AreEqual(new RoomOperationResult(RoomOperationStatus.Success, expected), confirmed);
        Assert.AreEqual(confirmed, repeated);
        Assert.AreEqual(1, initializationCount);
    }

    [TestMethod]
    public void ReserveStart_CompletedGame_ReturnsExistingRoomWithoutNewReservation()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation reservation = ReserveStart(context.Service, room);
        RoomOperationResult completed = context.Service.CompleteStart(reservation, SavedGameId);

        // Act
        RoomStartReservationResult retried = context.Service.ReserveStart(CreateStartRequest(room));

        // Assert
        Assert.AreEqual(completed.Room, retried.Room);
        Assert.IsNull(retried.Reservation);
    }

    [TestMethod]
    public void ReserveStart_StaleVersion_RejectsStart()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartRequest startRequest = new RoomStartRequest(
            room.RoomId, room.Version - 1, room.Host.UserId);

        // Act
        RoomStartReservationResult start = context.Service.ReserveStart(startRequest);

        // Assert
        Assert.AreEqual(RoomOperationStatus.VersionMismatch, start.Status);
    }

    [TestMethod]
    public void ReserveStart_Opponent_RejectsStart()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartRequest startRequest = new RoomStartRequest(
            room.RoomId, room.Version, room.Opponent!.UserId);

        // Act
        RoomStartReservationResult start = context.Service.ReserveStart(startRequest);

        // Assert
        Assert.AreEqual(RoomOperationStatus.NotMember, start.Status);
    }

    [TestMethod]
    public void CancelStart_ActiveReservation_ReleasesForRetry()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        var startRequest = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);

        // Act
        RoomStartReservation reservation = service.ReserveStart(startRequest).Reservation!;
        service.CancelStart(reservation);
        RoomStartReservationResult retried = service.ReserveStart(startRequest);
        RoomOperationResult confirmed = service.CompleteStart(
            retried.Reservation!, SavedGameId);

        // Assert
        Assert.AreEqual(RoomOperationStatus.Success, retried.Status);
        Assert.AreEqual(SavedGameId, confirmed.Room?.GameId);
    }

    [TestMethod]
    public void ReserveStart_SavedGameRetry_RecoversSameGameWithNewReservation()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation original = ReserveStart(context.Service, room);
        context.Service.RecordSavedStart(original, SavedGameId);
        context.Service.CancelStart(original);

        // Act
        RoomStartReservation retry = ReserveStart(context.Service, room);
        RoomOperationResult confirmed = context.Service.CompleteStart(retry, SavedGameId);

        // Assert
        Assert.AreEqual(SavedGameId, retry.SavedGameId);
        Assert.AreNotEqual(original.ReservationId, retry.ReservationId);
        Assert.AreEqual(RoomOperationStatus.Success, confirmed.Status);
        Assert.AreEqual(SavedGameId, confirmed.Room?.GameId);
    }

    [TestMethod]
    public void CancelStart_PreviousReservation_DoesNotReleaseCurrentRetry()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation original = ReserveStart(context.Service, room);
        context.Service.RecordSavedStart(original, SavedGameId);
        context.Service.CancelStart(original);
        ReserveStart(context.Service, room);

        // Act
        context.Service.CancelStart(original);
        RoomStartReservationResult competing = context.Service.ReserveStart(
            CreateStartRequest(room));

        // Assert
        Assert.AreEqual(RoomOperationStatus.StartInProgress, competing.Status);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void CompleteStart_InvalidSavedStartMatch_RejectsWithoutChangingRoom(
        bool useCurrentReservation)
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation original = ReserveStart(context.Service, room);
        context.Service.RecordSavedStart(original, SavedGameId);
        context.Service.CancelStart(original);
        RoomStartReservation retry = ReserveStart(context.Service, room);
        RoomStartReservation reservation = original;
        long gameId = SavedGameId;
        if (useCurrentReservation)
        {
            reservation = retry;
            gameId++;
        }

        // Act
        RoomOperationResult rejected = context.Service.CompleteStart(reservation, gameId);

        // Assert
        Assert.AreEqual(RoomOperationStatus.StartInProgress, rejected.Status);
        Assert.AreEqual(retry.Room, rejected.Room);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_Host_PublishesSameVersionToBothObserversAsync()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> host = WatchRoom(service,
            new RoomObservation(room.Host.UserId, room.RoomId, room.Version), timeout.Token);
        await using IAsyncEnumerator<RoomOperationResult> opponent = WatchRoom(service,
            new RoomObservation(room.Opponent!.UserId, room.RoomId, room.Version), timeout.Token);
        Task<bool> hostUpdate = host.MoveNextAsync().AsTask();
        Task<bool> opponentUpdate = opponent.MoveNextAsync().AsTask();
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, 600, 30), room.Version);
        PrivateRoom expected = room with
        {
            Configuration = command.Configuration,
            Version = room.Version + 1
        };

        // Act
        RoomOperationResult updated = service.UpdateRoomConfiguration(command, room.Host.UserId);
        PrivateRoom observedByHost = await ReadObservedRoomAsync(host, hostUpdate);
        PrivateRoom observedByOpponent = await ReadObservedRoomAsync(opponent, opponentUpdate);

        // Assert
        Assert.AreEqual(new RoomOperationResult(RoomOperationStatus.Success, expected), updated);
        Assert.AreEqual(expected, observedByHost);
        Assert.AreEqual(expected, observedByOpponent);
    }

    [TestMethod]
    public void ReserveStart_AfterConfigurationUpdate_UsesConfirmedConfiguration()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        LobbyConfiguration configuration = new LobbyConfiguration(3, 600, 30);
        PrivateRoom updated = RequireRoom(context.Service.UpdateRoomConfiguration(
            new UpdateRoomConfigurationCommand(room.RoomId, configuration, room.Version),
            room.Host.UserId));

        // Act
        RoomStartReservation reservation = ReserveStart(context.Service, updated);

        // Assert
        Assert.AreEqual(configuration, reservation.Room.Configuration);
    }

    [TestMethod]
    [DataRow(2)]
    [DataRow(3)]
    public void UpdateRoomConfiguration_NonHost_RejectsAndPreservesRoom(int userId)
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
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
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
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
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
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
    public void UpdateRoomConfiguration_PreviousVersion_RejectsSecondUpdate()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, 600, 30), room.Version);
        context.Service.UpdateRoomConfiguration(command, room.Host.UserId);

        // Act
        RoomOperationResult stale = context.Service.UpdateRoomConfiguration(
            command, room.Host.UserId);

        // Assert
        Assert.AreEqual(RoomOperationStatus.VersionMismatch, stale.Status);
    }

    [TestMethod]
    public void ReserveStart_AfterConfigurationUpdate_RejectsPreviousVersion()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        context.Service.UpdateRoomConfiguration(new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, 600, 30), room.Version), room.Host.UserId);

        // Act
        RoomStartReservationResult start = context.Service.ReserveStart(CreateStartRequest(room));

        // Assert
        Assert.AreEqual(RoomOperationStatus.VersionMismatch, start.Status);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_StartReserved_RejectsChange()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        ReserveStart(context.Service, room);
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, 600, 30), room.Version);

        // Act
        RoomOperationResult rejected = context.Service.UpdateRoomConfiguration(
            command, room.Host.UserId);
        RoomOperationResult current = context.Service.JoinRoom(room.Host,
            new RoomLocator(room.RoomId, string.Empty));

        // Assert
        Assert.AreEqual(RoomOperationStatus.StartInProgress, rejected.Status);
        Assert.AreEqual(room, current.Room);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_GameAlreadyStarted_RejectsChange()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation reservation = ReserveStart(context.Service, room);
        PrivateRoom started = RequireRoom(context.Service.CompleteStart(reservation, SavedGameId));
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, 600, 30), started.Version);

        // Act
        RoomOperationResult rejected = context.Service.UpdateRoomConfiguration(
            command, room.Host.UserId);
        RoomOperationResult current = context.Service.JoinRoom(room.Host,
            new RoomLocator(room.RoomId, string.Empty));

        // Assert
        Assert.AreEqual(RoomOperationStatus.StartInProgress, rejected.Status);
        Assert.AreEqual(started, current.Room);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_IdenticalValues_PreservesRoomAndVersion()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, room.Configuration, room.Version);

        // Act
        RoomOperationResult unchanged = context.Service.UpdateRoomConfiguration(
            command, room.Host.UserId);

        // Assert
        Assert.AreEqual(RoomOperationStatus.Success, unchanged.Status);
        Assert.AreEqual(room, unchanged.Room);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_ClosedRoom_ReturnsNotFound()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        context.Service.LeaveRoom(room.Host.UserId, room.RoomId);
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, room.Configuration, room.Version);

        // Act
        RoomOperationResult rejected = context.Service.UpdateRoomConfiguration(
            command, room.Host.UserId);

        // Assert
        Assert.AreEqual(RoomOperationStatus.NotFound, rejected.Status);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_UnknownRoom_ReturnsNotFound()
    {
        // Arrange
        using RoomTestContext context = new RoomTestContext();
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            int.MaxValue, new LobbyConfiguration(3, 600, 30), 1);

        // Act
        RoomOperationResult rejected = context.Service.UpdateRoomConfiguration(command, 1);

        // Assert
        Assert.AreEqual(RoomOperationStatus.NotFound, rejected.Status);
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

    private static RoomStartRequest CreateStartRequest(PrivateRoom room)
    {
        return new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
    }

    private static RoomStartReservation ReserveStart(RoomsService service, PrivateRoom room,
        bool requireConfirmation = false)
    {
        RoomStartRequest startRequest = CreateStartRequest(room) with
        {
            RequirePlayerConfirmation = requireConfirmation
        };
        RoomStartReservationResult start = service.ReserveStart(startRequest);
        if (start.Reservation is null)
        {
            throw new InvalidOperationException($"The test reservation failed: {start.Status}.");
        }
        return start.Reservation;
    }

    private static IAsyncEnumerator<RoomOperationResult> WatchRoom(RoomsService service,
        RoomObservation observation, CancellationToken cancellationToken)
    {
        return service.WatchRoomAsync(observation, cancellationToken).GetAsyncEnumerator();
    }

    private static async Task<PrivateRoom> ReadObservedRoomAsync(
        IAsyncEnumerator<RoomOperationResult> observer, Task<bool> pendingUpdate)
    {
        bool received = await pendingUpdate.WaitAsync(completionTimeout);
        if (!received)
        {
            throw new InvalidOperationException(
                "The room stream ended before the expected update.");
        }
        return RequireRoom(observer.Current);
    }

    private static PrivateRoom RequireRoom(RoomOperationResult result)
    {
        if (result.Room is null)
        {
            throw new InvalidOperationException(
                $"The test operation returned no room: {result.Status}.");
        }
        return result.Room;
    }

    private sealed class RoomTestContext : IDisposable
    {
        public RoomTestContext()
        {
            Time = new ManualTimeProvider();
            Connections = new SessionConnectionRegistry();
            Service = new RoomsService(Time, Connections, NullLogger<RoomsService>.Instance);
        }

        public ManualTimeProvider Time { get; }

        public SessionConnectionRegistry Connections { get; }

        public RoomsService Service { get; }

        public void Dispose()
        {
            Connections.Dispose();
        }
    }

}
