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
    private const int DefaultCaptureGoal = 1;
    private const int GameTimeSeconds = 600;
    private const int TurnTimeSeconds = 30;
    private const long SavedGameId = 42;
    private static readonly TimeSpan startConfirmationTimeout = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    public void ReserveStart_ConfirmationRequired_ExposesReservationAttempt()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);

        RoomStartReservation reservation = ReserveStart(context.Service, room, true);

        Assert.AreEqual(reservation.ReservationId, reservation.Room.StartAttemptId);
    }

    [TestMethod]
    public async Task CompleteStart_BothPlayersConfirm_ConfirmsReadyAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Opponent!.UserId);
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);

        Assert.IsTrue(ready);
    }

    [TestMethod]
    public async Task CompleteStart_BothPlayersConfirm_PreservesExpectedGameIdAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Opponent!.UserId);
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        RoomOperationResult finished = service.CompleteStart(start, SavedGameId);

        Assert.AreEqual(SavedGameId, finished.Room?.GameId);
    }

    [TestMethod]
    public async Task CompleteStart_BothPlayersConfirm_LeavesStartAttemptIdUnsetAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Opponent!.UserId);
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        RoomOperationResult finished = service.CompleteStart(start, SavedGameId);

        Assert.IsNull(RequireRoom(finished).StartAttemptId);
    }

    [TestMethod]
    public void ConfirmStart_ForeignPlayer_RejectsConfirmation()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation start = ReserveStart(context.Service, room, true);
        RoomOperationStatus confirmation = context.Service.ConfirmStart(room.RoomId,
            start.ReservationId, 99);

        Assert.AreEqual(RoomOperationStatus.NotMember, confirmation);
    }

    [TestMethod]
    public void ConfirmStart_UnknownAttempt_RejectsConfirmation()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        ReserveStart(context.Service, room, true);
        RoomOperationStatus confirmation = context.Service.ConfirmStart(room.RoomId,
            Guid.NewGuid(), room.Opponent!.UserId);

        Assert.AreEqual(RoomOperationStatus.StartInterrupted, confirmation);
    }

    [TestMethod]
    public void CompleteStart_OnlyHostConfirms_ReturnsStartInterruptedCompletionStatus()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation start = ReserveStart(context.Service, room, true);
        context.Service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        RoomOperationResult completion = context.Service.CompleteStart(start, SavedGameId);

        Assert.AreEqual(RoomOperationStatus.StartInterrupted, completion.Status);
    }

    [TestMethod]
    public async Task ReserveStart_OpponentDoesNotConfirm_RejectsReadyAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(service,
            new RoomObservation(room.Host.UserId, room.RoomId, start.Room.Version), timeout.Token);
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        context.Time.Advance(startConfirmationTimeout);
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        Assert.IsFalse(ready);
    }

    [TestMethod]
    public async Task
    ReserveStart_OpponentDoesNotConfirm_ReturnsOpponentDisconnectedObservedNoticeAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(service,
            new RoomObservation(room.Host.UserId, room.RoomId, start.Room.Version), timeout.Token);
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        context.Time.Advance(startConfirmationTimeout);
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        Assert.AreEqual(PrivateRoomNotice.OpponentDisconnected, observed.Notice);
    }

    [TestMethod]
    public async Task ReserveStart_OpponentDoesNotConfirm_RejectsObservedIsClosedAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(service,
            new RoomObservation(room.Host.UserId, room.RoomId, start.Room.Version), timeout.Token);
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        context.Time.Advance(startConfirmationTimeout);
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        Assert.IsFalse(observed.IsClosed);
    }

    [TestMethod]
    public async Task ReserveStart_OpponentDoesNotConfirm_LeavesObservedGameIdUnsetAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(service,
            new RoomObservation(room.Host.UserId, room.RoomId, start.Room.Version), timeout.Token);
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        context.Time.Advance(startConfirmationTimeout);
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        Assert.IsNull(observed.GameId);
    }

    [TestMethod]
    public async Task ReserveStart_OpponentDoesNotConfirm_LeavesObservedOpponentUnsetAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(service,
            new RoomObservation(room.Host.UserId, room.RoomId, start.Room.Version), timeout.Token);
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        context.Time.Advance(startConfirmationTimeout);
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        Assert.IsNull(observed.Opponent);
    }

    [TestMethod]
    public async Task ReserveStart_HostDoesNotConfirm_RejectsReadyAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(service,
            new RoomObservation(room.Opponent!.UserId, room.RoomId, start.Room.Version),
                timeout.Token);
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Opponent.UserId);
        context.Time.Advance(startConfirmationTimeout);
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        Assert.IsFalse(ready);
    }

    [TestMethod]
    public async Task ReserveStart_HostDoesNotConfirm_ReturnsHostDisconnectedObservedNoticeAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(service,
            new RoomObservation(room.Opponent!.UserId, room.RoomId, start.Room.Version),
                timeout.Token);
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Opponent.UserId);
        context.Time.Advance(startConfirmationTimeout);
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        Assert.AreEqual(PrivateRoomNotice.HostDisconnected, observed.Notice);
    }

    [TestMethod]
    public async Task ReserveStart_HostDoesNotConfirm_ConfirmsObservedIsClosedAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(service,
            new RoomObservation(room.Opponent!.UserId, room.RoomId, start.Room.Version),
                timeout.Token);
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Opponent.UserId);
        context.Time.Advance(startConfirmationTimeout);
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        Assert.IsTrue(observed.IsClosed);
    }

    [TestMethod]
    public async Task ReserveStart_HostDoesNotConfirm_LeavesObservedGameIdUnsetAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        RoomStartReservation start = ReserveStart(service, room, true);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(service,
            new RoomObservation(room.Opponent!.UserId, room.RoomId, start.Room.Version),
                timeout.Token);
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Opponent.UserId);
        context.Time.Advance(startConfirmationTimeout);
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        Assert.IsNull(observed.GameId);
    }

    [TestMethod]
    public async Task PlayerDisconnected_HostLeaves_ReturnsHostDisconnectedObservedNoticeAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        using SessionConnectionLease connection = context.Connections.Register(
            new SessionConnectionInfo(room.Host.UserId, room.Host.UserId, "Host"))!;
        context.Connections.PlayerDisconnected += service.PlayerDisconnected;
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(service,
            new RoomObservation(room.Opponent!.UserId, room.RoomId, room.Version), timeout.Token);
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        context.Connections.Remove(connection);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        Assert.AreEqual(PrivateRoomNotice.HostDisconnected, observed.Notice);
    }

    [TestMethod]
    public async Task PlayerDisconnected_HostLeaves_ConfirmsObservedIsClosedAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        using SessionConnectionLease connection = context.Connections.Register(
            new SessionConnectionInfo(room.Host.UserId, room.Host.UserId, "Host"))!;
        context.Connections.PlayerDisconnected += service.PlayerDisconnected;
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> watcher = WatchRoom(service,
            new RoomObservation(room.Opponent!.UserId, room.RoomId, room.Version), timeout.Token);
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        context.Connections.Remove(connection);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        Assert.IsTrue(observed.IsClosed);
    }

    [TestMethod]
    public async Task
    PlayerDisconnected_OpponentLeaves_ReturnsOpponentDisconnectedObservedNoticeAsync()
    {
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
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        context.Connections.Remove(connection);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        Assert.AreEqual(PrivateRoomNotice.OpponentDisconnected, observed.Notice);
    }

    [TestMethod]
    public async Task PlayerDisconnected_OpponentLeaves_RejectsObservedIsClosedAsync()
    {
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
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        context.Connections.Remove(connection);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        Assert.IsFalse(observed.IsClosed);
    }

    [TestMethod]
    public async Task PlayerDisconnected_OpponentLeaves_LeavesObservedOpponentUnsetAsync()
    {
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
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        context.Connections.Remove(connection);
        PrivateRoom observed = await ReadObservedRoomAsync(watcher, update);

        Assert.IsNull(observed.Opponent);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    [DataRow(5)]
    public void CreatePrivateRoom_AllowedCaptureGoal_ReturnsSuccessCreatedStatus(int goal)
    {
        using RoomTestContext context = new RoomTestContext();
        RoomOperationResult created = context.Service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"), new LobbyConfiguration(goal, 0, 30));

        Assert.AreEqual(RoomOperationStatus.Success, created.Status);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    [DataRow(5)]
    public void CreatePrivateRoom_AllowedCaptureGoal_PreservesExpectedCaptureGoal(int goal)
    {
        using RoomTestContext context = new RoomTestContext();
        RoomOperationResult created = context.Service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"), new LobbyConfiguration(goal, 0, 30));

        Assert.AreEqual(goal, created.Room?.Configuration.CaptureGoal);
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(6)]
    [DataRow(int.MaxValue)]
    public void
    CreatePrivateRoom_InvalidCaptureGoal_ReturnsInvalidConfigurationCreatedStatus(int goal)
    {
        using RoomTestContext context = new RoomTestContext();
        RoomOperationResult created = context.Service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"), new LobbyConfiguration(goal, 0, 30));

        Assert.AreEqual(RoomOperationStatus.InvalidConfiguration, created.Status);
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(6)]
    [DataRow(int.MaxValue)]
    public void CreatePrivateRoom_InvalidCaptureGoal_LeavesCreatedRoomUnset(int goal)
    {
        using RoomTestContext context = new RoomTestContext();
        RoomOperationResult created = context.Service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"), new LobbyConfiguration(goal, 0, 30));

        Assert.IsNull(created.Room);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    [DataRow(5)]
    public void UpdateRoomConfiguration_HostCaptureGoal_ReturnsSuccessResultStatus(int goal)
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(goal, 0, 30), room.Version);
        RoomOperationResult result = service.UpdateRoomConfiguration(command, room.Host.UserId);

        Assert.AreEqual(RoomOperationStatus.Success, result.Status);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    [DataRow(5)]
    public void UpdateRoomConfiguration_HostCaptureGoal_PreservesExpectedCaptureGoal(int goal)
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(goal, 0, 30), room.Version);
        RoomOperationResult result = service.UpdateRoomConfiguration(command, room.Host.UserId);

        Assert.AreEqual(goal, result.Room?.Configuration.CaptureGoal);
    }

    [TestMethod]
    public void CreatePrivateRoom_NewRoom_GeneratesValidInvitationCode()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = RequireRoom(context.Service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"), new LobbyConfiguration(1, 0, 30)));

        Assert.IsTrue(RoomInvitationCodeRules.IsValid(room.InvitationCode));
    }

    [TestMethod]
    public void CreatePrivateRoom_DifferentHosts_GeneratesUniqueInvitationCodes()
    {
        using RoomTestContext context = new RoomTestContext();
        const int roomCount = 32;
        List<string> codes = new List<string>();
        for (int userId = 1; userId <= roomCount; userId++)
        {
            RoomOperationResult created = context.Service.CreatePrivateRoom(
                new LobbyParticipant(userId, "Host"), new LobbyConfiguration(1, 0, 30));
            codes.Add(RequireRoom(created).InvitationCode);
        }

        Assert.HasCount(roomCount, codes.Distinct(StringComparer.Ordinal));
    }

    [TestMethod]
    public void JoinRoom_GeneratedInvitationCode_ReturnsSuccessJoinedStatus()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = RequireRoom(context.Service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"), new LobbyConfiguration(1, 0, 30)));
        RoomOperationResult joined = context.Service.JoinRoom(new LobbyParticipant(2,
            "Opponent"), new RoomLocator(0, room.InvitationCode));

        Assert.AreEqual(RoomOperationStatus.Success, joined.Status);
    }

    [TestMethod]
    public void JoinRoom_GeneratedInvitationCode_PreservesExpectedRoomId()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = RequireRoom(context.Service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"), new LobbyConfiguration(1, 0, 30)));
        RoomOperationResult joined = context.Service.JoinRoom(new LobbyParticipant(2,
            "Opponent"), new RoomLocator(0, room.InvitationCode));

        Assert.AreEqual(room.RoomId, joined.Room?.RoomId);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void ReserveStart_ActiveReservation_RejectsAnotherStart(bool gameSaved)
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation reservation = ReserveStart(context.Service, room);
        if (gameSaved)
        {
            context.Service.RecordSavedStart(reservation, SavedGameId);
        }

        RoomStartReservationResult competing = context.Service.ReserveStart(
            CreateStartRequest(room));

        Assert.AreEqual(RoomOperationStatus.StartInProgress, competing.Status);
    }

    [TestMethod]
    public async Task CompleteStart_RepeatedConfirmation_RejectsPublishedBeforeCompletionAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> observer = WatchRoom(service,
            new RoomObservation(room.Opponent!.UserId, room.RoomId, room.Version), timeout.Token);
        int initializationCount = 0;
        Action initializeGame = () => initializationCount++;
        Task<bool> update = observer.MoveNextAsync().AsTask();
        RoomStartReservation reservation = ReserveStart(service, room);
        bool publishedBeforeCompletion = update.IsCompleted;
        RoomOperationResult confirmed = service.CompleteStart(reservation, SavedGameId,
            initializeGame);
        RoomOperationResult repeated = service.CompleteStart(reservation, SavedGameId,
            initializeGame);
        PrivateRoom observed = await ReadObservedRoomAsync(observer, update);
        PrivateRoom expected = room with
        {
            GameId = SavedGameId,
            Version = room.Version + 1
        };

        Assert.IsFalse(publishedBeforeCompletion);
    }

    [TestMethod]
    public async Task CompleteStart_RepeatedConfirmation_PreservesExpectedObservedAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> observer = WatchRoom(service,
            new RoomObservation(room.Opponent!.UserId, room.RoomId, room.Version), timeout.Token);
        int initializationCount = 0;
        Action initializeGame = () => initializationCount++;
        Task<bool> update = observer.MoveNextAsync().AsTask();
        RoomStartReservation reservation = ReserveStart(service, room);
        bool publishedBeforeCompletion = update.IsCompleted;
        RoomOperationResult confirmed = service.CompleteStart(reservation, SavedGameId,
            initializeGame);
        RoomOperationResult repeated = service.CompleteStart(reservation, SavedGameId,
            initializeGame);
        PrivateRoom observed = await ReadObservedRoomAsync(observer, update);
        PrivateRoom expected = room with
        {
            GameId = SavedGameId,
            Version = room.Version + 1
        };

        Assert.AreEqual(expected, observed);
    }

    [TestMethod]
    public async Task CompleteStart_RepeatedConfirmation_PreservesExpectedConfirmedAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> observer = WatchRoom(service,
            new RoomObservation(room.Opponent!.UserId, room.RoomId, room.Version), timeout.Token);
        int initializationCount = 0;
        Action initializeGame = () => initializationCount++;
        Task<bool> update = observer.MoveNextAsync().AsTask();
        RoomStartReservation reservation = ReserveStart(service, room);
        bool publishedBeforeCompletion = update.IsCompleted;
        RoomOperationResult confirmed = service.CompleteStart(reservation, SavedGameId,
            initializeGame);
        RoomOperationResult repeated = service.CompleteStart(reservation, SavedGameId,
            initializeGame);
        PrivateRoom observed = await ReadObservedRoomAsync(observer, update);
        PrivateRoom expected = room with
        {
            GameId = SavedGameId,
            Version = room.Version + 1
        };

        Assert.AreEqual(new RoomOperationResult(RoomOperationStatus.Success, expected), confirmed);
    }

    [TestMethod]
    public async Task CompleteStart_RepeatedConfirmation_PreservesExpectedRepeatedAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> observer = WatchRoom(service,
            new RoomObservation(room.Opponent!.UserId, room.RoomId, room.Version), timeout.Token);
        int initializationCount = 0;
        Action initializeGame = () => initializationCount++;
        Task<bool> update = observer.MoveNextAsync().AsTask();
        RoomStartReservation reservation = ReserveStart(service, room);
        bool publishedBeforeCompletion = update.IsCompleted;
        RoomOperationResult confirmed = service.CompleteStart(reservation, SavedGameId,
            initializeGame);
        RoomOperationResult repeated = service.CompleteStart(reservation, SavedGameId,
            initializeGame);
        PrivateRoom observed = await ReadObservedRoomAsync(observer, update);
        PrivateRoom expected = room with
        {
            GameId = SavedGameId,
            Version = room.Version + 1
        };

        Assert.AreEqual(confirmed, repeated);
    }

    [TestMethod]
    public async Task CompleteStart_RepeatedConfirmation_HasOneInitializationCountAsync()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        using CancellationTokenSource timeout = new CancellationTokenSource(completionTimeout);
        await using IAsyncEnumerator<RoomOperationResult> observer = WatchRoom(service,
            new RoomObservation(room.Opponent!.UserId, room.RoomId, room.Version), timeout.Token);
        int initializationCount = 0;
        Action initializeGame = () => initializationCount++;
        Task<bool> update = observer.MoveNextAsync().AsTask();
        RoomStartReservation reservation = ReserveStart(service, room);
        bool publishedBeforeCompletion = update.IsCompleted;
        RoomOperationResult confirmed = service.CompleteStart(reservation, SavedGameId,
            initializeGame);
        RoomOperationResult repeated = service.CompleteStart(reservation, SavedGameId,
            initializeGame);
        PrivateRoom observed = await ReadObservedRoomAsync(observer, update);
        PrivateRoom expected = room with
        {
            GameId = SavedGameId,
            Version = room.Version + 1
        };

        Assert.AreEqual(1, initializationCount);
    }

    [TestMethod]
    public void ReserveStart_CompletedGame_PreservesExpectedRetriedRoom()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation reservation = ReserveStart(context.Service, room);
        RoomOperationResult completed = context.Service.CompleteStart(reservation, SavedGameId);
        RoomStartReservationResult retried = context.Service.ReserveStart(CreateStartRequest(room));

        Assert.AreEqual(completed.Room, retried.Room);
    }

    [TestMethod]
    public void ReserveStart_CompletedGame_LeavesRetriedReservationUnset()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation reservation = ReserveStart(context.Service, room);
        RoomOperationResult completed = context.Service.CompleteStart(reservation, SavedGameId);
        RoomStartReservationResult retried = context.Service.ReserveStart(CreateStartRequest(room));

        Assert.IsNull(retried.Reservation);
    }

    [TestMethod]
    public void ReserveStart_StaleVersion_RejectsStart()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartRequest startRequest = new RoomStartRequest(room.RoomId,
            room.Version - 1, room.Host.UserId);
        RoomStartReservationResult start = context.Service.ReserveStart(startRequest);

        Assert.AreEqual(RoomOperationStatus.VersionMismatch, start.Status);
    }

    [TestMethod]
    public void ReserveStart_Opponent_RejectsStart()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartRequest startRequest = new RoomStartRequest(room.RoomId, room.Version,
            room.Opponent!.UserId);
        RoomStartReservationResult start = context.Service.ReserveStart(startRequest);

        Assert.AreEqual(RoomOperationStatus.NotMember, start.Status);
    }

    [TestMethod]
    public void CancelStart_ActiveReservation_ReturnsSuccessRetriedStatus()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        var startRequest = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        RoomStartReservation reservation = service.ReserveStart(startRequest).Reservation!;
        service.CancelStart(reservation);
        RoomStartReservationResult retried = service.ReserveStart(startRequest);
        RoomOperationResult confirmed = service.CompleteStart(retried.Reservation!, SavedGameId);

        Assert.AreEqual(RoomOperationStatus.Success, retried.Status);
    }

    [TestMethod]
    public void CancelStart_ActiveReservation_PreservesExpectedGameId()
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        var startRequest = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        RoomStartReservation reservation = service.ReserveStart(startRequest).Reservation!;
        service.CancelStart(reservation);
        RoomStartReservationResult retried = service.ReserveStart(startRequest);
        RoomOperationResult confirmed = service.CompleteStart(retried.Reservation!, SavedGameId);

        Assert.AreEqual(SavedGameId, confirmed.Room?.GameId);
    }

    [TestMethod]
    public void ReserveStart_SavedGameRetry_PreservesExpectedRetrySavedGameId()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation original = ReserveStart(context.Service, room);
        context.Service.RecordSavedStart(original, SavedGameId);
        context.Service.CancelStart(original);
        RoomStartReservation retry = ReserveStart(context.Service, room);
        RoomOperationResult confirmed = context.Service.CompleteStart(retry, SavedGameId);

        Assert.AreEqual(SavedGameId, retry.SavedGameId);
    }

    [TestMethod]
    public void ReserveStart_SavedGameRetry_ChangesRetryReservationId()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation original = ReserveStart(context.Service, room);
        context.Service.RecordSavedStart(original, SavedGameId);
        context.Service.CancelStart(original);
        RoomStartReservation retry = ReserveStart(context.Service, room);
        RoomOperationResult confirmed = context.Service.CompleteStart(retry, SavedGameId);

        Assert.AreNotEqual(original.ReservationId, retry.ReservationId);
    }

    [TestMethod]
    public void ReserveStart_SavedGameRetry_ReturnsSuccessConfirmedStatus()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation original = ReserveStart(context.Service, room);
        context.Service.RecordSavedStart(original, SavedGameId);
        context.Service.CancelStart(original);
        RoomStartReservation retry = ReserveStart(context.Service, room);
        RoomOperationResult confirmed = context.Service.CompleteStart(retry, SavedGameId);

        Assert.AreEqual(RoomOperationStatus.Success, confirmed.Status);
    }

    [TestMethod]
    public void ReserveStart_SavedGameRetry_PreservesExpectedGameId()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation original = ReserveStart(context.Service, room);
        context.Service.RecordSavedStart(original, SavedGameId);
        context.Service.CancelStart(original);
        RoomStartReservation retry = ReserveStart(context.Service, room);
        RoomOperationResult confirmed = context.Service.CompleteStart(retry, SavedGameId);

        Assert.AreEqual(SavedGameId, confirmed.Room?.GameId);
    }

    [TestMethod]
    public void CancelStart_PreviousReservation_DoesNotReleaseCurrentRetry()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation original = ReserveStart(context.Service, room);
        context.Service.RecordSavedStart(original, SavedGameId);
        context.Service.CancelStart(original);
        ReserveStart(context.Service, room);
        context.Service.CancelStart(original);
        RoomStartReservationResult competing = context.Service.ReserveStart(
            CreateStartRequest(room));

        Assert.AreEqual(RoomOperationStatus.StartInProgress, competing.Status);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void CompleteStart_InvalidSavedStartMatch_ReturnsStartInProgressRejectedStatus(
        bool useCurrentReservation)
    {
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

        RoomOperationResult rejected = context.Service.CompleteStart(reservation, gameId);

        Assert.AreEqual(RoomOperationStatus.StartInProgress, rejected.Status);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void CompleteStart_InvalidSavedStartMatch_PreservesExpectedRejectedRoom(
        bool useCurrentReservation)
    {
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

        RoomOperationResult rejected = context.Service.CompleteStart(reservation, gameId);

        Assert.AreEqual(retry.Room, rejected.Room);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_Host_PreservesExpectedUpdatedAsync()
    {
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
            room.RoomId, new LobbyConfiguration(3, GameTimeSeconds, TurnTimeSeconds), room.Version);
        PrivateRoom expected = room with
        {
            Configuration = command.Configuration,
            Version = room.Version + 1
        };
        RoomOperationResult updated = service.UpdateRoomConfiguration(command, room.Host.UserId);
        PrivateRoom observedByHost = await ReadObservedRoomAsync(host, hostUpdate);
        PrivateRoom observedByOpponent = await ReadObservedRoomAsync(opponent, opponentUpdate);

        Assert.AreEqual(new RoomOperationResult(RoomOperationStatus.Success, expected), updated);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_Host_PreservesExpectedObservedByHostAsync()
    {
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
            room.RoomId, new LobbyConfiguration(3, GameTimeSeconds, TurnTimeSeconds), room.Version);
        PrivateRoom expected = room with
        {
            Configuration = command.Configuration,
            Version = room.Version + 1
        };
        RoomOperationResult updated = service.UpdateRoomConfiguration(command, room.Host.UserId);
        PrivateRoom observedByHost = await ReadObservedRoomAsync(host, hostUpdate);
        PrivateRoom observedByOpponent = await ReadObservedRoomAsync(opponent, opponentUpdate);

        Assert.AreEqual(expected, observedByHost);
    }

    [TestMethod]
    public async Task UpdateRoomConfiguration_Host_PreservesExpectedObservedByOpponentAsync()
    {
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
            room.RoomId, new LobbyConfiguration(3, GameTimeSeconds, TurnTimeSeconds), room.Version);
        PrivateRoom expected = room with
        {
            Configuration = command.Configuration,
            Version = room.Version + 1
        };
        RoomOperationResult updated = service.UpdateRoomConfiguration(command, room.Host.UserId);
        PrivateRoom observedByHost = await ReadObservedRoomAsync(host, hostUpdate);
        PrivateRoom observedByOpponent = await ReadObservedRoomAsync(opponent, opponentUpdate);

        Assert.AreEqual(expected, observedByOpponent);
    }

    [TestMethod]
    public void ReserveStart_AfterConfigurationUpdate_UsesConfirmedConfiguration()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        LobbyConfiguration configuration =
            new LobbyConfiguration(3, GameTimeSeconds, TurnTimeSeconds);
        PrivateRoom updated = RequireRoom(context.Service.UpdateRoomConfiguration(
            new UpdateRoomConfigurationCommand(room.RoomId, configuration, room.Version),
            room.Host.UserId));
        RoomStartReservation reservation = ReserveStart(context.Service, updated);

        Assert.AreEqual(configuration, reservation.Room.Configuration);
    }

    [TestMethod]
    [DataRow(2)]
    [DataRow(3)]
    public void UpdateRoomConfiguration_NonHost_ReturnsHostRequiredResultStatus(int userId)
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(room.RoomId,
            new LobbyConfiguration(3, GameTimeSeconds, TurnTimeSeconds), room.Version);
        RoomOperationResult result = service.UpdateRoomConfiguration(command, userId);
        RoomOperationResult current = service.JoinRoom(room.Host, new RoomLocator(
            room.RoomId, string.Empty));

        Assert.AreEqual(RoomOperationStatus.HostRequired, result.Status);
    }

    [TestMethod]
    [DataRow(2)]
    [DataRow(3)]
    public void UpdateRoomConfiguration_NonHost_PreservesExpectedCurrentRoom(int userId)
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(room.RoomId,
            new LobbyConfiguration(3, GameTimeSeconds, TurnTimeSeconds), room.Version);
        RoomOperationResult result = service.UpdateRoomConfiguration(command, userId);
        RoomOperationResult current = service.JoinRoom(room.Host, new RoomLocator(
            room.RoomId, string.Empty));

        Assert.AreEqual(room, current.Room);
    }

    [TestMethod]
    [DataRow(2, 600, 30)]
    [DataRow(3, 600, 0)]
    [DataRow(3, -1, 30)]
    public void
    UpdateRoomConfiguration_InvalidValues_ReturnsInvalidConfigurationResultStatus(
        int captureGoal, int gameSeconds, int turnSeconds)
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(room.RoomId,
            new LobbyConfiguration(captureGoal, gameSeconds, turnSeconds), room.Version);
        RoomOperationResult result = service.UpdateRoomConfiguration(command, room.Host.UserId);
        RoomOperationResult current = service.JoinRoom(room.Host, new RoomLocator(
            room.RoomId, string.Empty));

        Assert.AreEqual(RoomOperationStatus.InvalidConfiguration, result.Status);
    }

    [TestMethod]
    [DataRow(2, 600, 30)]
    [DataRow(3, 600, 0)]
    [DataRow(3, -1, 30)]
    public void UpdateRoomConfiguration_InvalidValues_PreservesExpectedCurrentRoom(
        int captureGoal, int gameSeconds, int turnSeconds)
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(room.RoomId,
            new LobbyConfiguration(captureGoal, gameSeconds, turnSeconds), room.Version);
        RoomOperationResult result = service.UpdateRoomConfiguration(command, room.Host.UserId);
        RoomOperationResult current = service.JoinRoom(room.Host, new RoomLocator(
            room.RoomId, string.Empty));

        Assert.AreEqual(room, current.Room);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(20)]
    public void UpdateRoomConfiguration_IndependentTurnClock_ReturnsSuccessResultStatus(
        int legacySeconds)
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(room.RoomId,
            new LobbyConfiguration(3, legacySeconds, 30), room.Version);
        RoomOperationResult result = service.UpdateRoomConfiguration(command, room.Host.UserId);

        Assert.AreEqual(RoomOperationStatus.Success, result.Status);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(20)]
    public void UpdateRoomConfiguration_IndependentTurnClock_HasExpectedTurnTimeSeconds(
        int legacySeconds)
    {
        using RoomTestContext context = new RoomTestContext();
        RoomsService service = context.Service;
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(room.RoomId,
            new LobbyConfiguration(3, legacySeconds, 30), room.Version);
        RoomOperationResult result = service.UpdateRoomConfiguration(command, room.Host.UserId);

        Assert.AreEqual(30, result.Room!.Configuration.TurnTimeSeconds);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_PreviousVersion_RejectsSecondUpdate()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, GameTimeSeconds, TurnTimeSeconds), room.Version);
        context.Service.UpdateRoomConfiguration(command, room.Host.UserId);
        RoomOperationResult stale = context.Service.UpdateRoomConfiguration(command,
            room.Host.UserId);

        Assert.AreEqual(RoomOperationStatus.VersionMismatch, stale.Status);
    }

    [TestMethod]
    public void ReserveStart_AfterConfigurationUpdate_RejectsPreviousVersion()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        context.Service.UpdateRoomConfiguration(new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, GameTimeSeconds, TurnTimeSeconds),
                room.Version), room.Host.UserId);
        RoomStartReservationResult start = context.Service.ReserveStart(CreateStartRequest(room));

        Assert.AreEqual(RoomOperationStatus.VersionMismatch, start.Status);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_StartReserved_ReturnsStartInProgressRejectedStatus()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        ReserveStart(context.Service, room);
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, GameTimeSeconds, TurnTimeSeconds), room.Version);
        RoomOperationResult rejected = context.Service.UpdateRoomConfiguration(command,
            room.Host.UserId);
        RoomOperationResult current = context.Service.JoinRoom(room.Host, new RoomLocator(
            room.RoomId, string.Empty));

        Assert.AreEqual(RoomOperationStatus.StartInProgress, rejected.Status);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_StartReserved_PreservesExpectedCurrentRoom()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        ReserveStart(context.Service, room);
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, GameTimeSeconds, TurnTimeSeconds), room.Version);
        RoomOperationResult rejected = context.Service.UpdateRoomConfiguration(command,
            room.Host.UserId);
        RoomOperationResult current = context.Service.JoinRoom(room.Host, new RoomLocator(
            room.RoomId, string.Empty));

        Assert.AreEqual(room, current.Room);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_GameAlreadyStarted_ReturnsStartInProgressRejectedStatus()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation reservation = ReserveStart(context.Service, room);
        PrivateRoom started = RequireRoom(context.Service.CompleteStart(reservation, SavedGameId));
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, GameTimeSeconds, TurnTimeSeconds),
                started.Version);
        RoomOperationResult rejected = context.Service.UpdateRoomConfiguration(command,
            room.Host.UserId);
        RoomOperationResult current = context.Service.JoinRoom(room.Host, new RoomLocator(
            room.RoomId, string.Empty));

        Assert.AreEqual(RoomOperationStatus.StartInProgress, rejected.Status);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_GameAlreadyStarted_PreservesExpectedCurrentRoom()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        RoomStartReservation reservation = ReserveStart(context.Service, room);
        PrivateRoom started = RequireRoom(context.Service.CompleteStart(reservation, SavedGameId));
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, new LobbyConfiguration(3, GameTimeSeconds, TurnTimeSeconds),
                started.Version);
        RoomOperationResult rejected = context.Service.UpdateRoomConfiguration(command,
            room.Host.UserId);
        RoomOperationResult current = context.Service.JoinRoom(room.Host, new RoomLocator(
            room.RoomId, string.Empty));

        Assert.AreEqual(started, current.Room);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_IdenticalValues_ReturnsSuccessUnchangedStatus()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, room.Configuration, room.Version);
        RoomOperationResult unchanged = context.Service.UpdateRoomConfiguration(command,
            room.Host.UserId);

        Assert.AreEqual(RoomOperationStatus.Success, unchanged.Status);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_IdenticalValues_PreservesExpectedUnchangedRoom()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, room.Configuration, room.Version);
        RoomOperationResult unchanged = context.Service.UpdateRoomConfiguration(command,
            room.Host.UserId);

        Assert.AreEqual(room, unchanged.Room);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_ClosedRoom_ReturnsNotFound()
    {
        using RoomTestContext context = new RoomTestContext();
        PrivateRoom room = CreateRoomWithOpponent(context.Service);
        context.Service.LeaveRoom(room.Host.UserId, room.RoomId);
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId, room.Configuration, room.Version);
        RoomOperationResult rejected = context.Service.UpdateRoomConfiguration(command,
            room.Host.UserId);

        Assert.AreEqual(RoomOperationStatus.NotFound, rejected.Status);
    }

    [TestMethod]
    public void UpdateRoomConfiguration_UnknownRoom_ReturnsNotFound()
    {
        using RoomTestContext context = new RoomTestContext();
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            int.MaxValue, new LobbyConfiguration(3, GameTimeSeconds, TurnTimeSeconds), 1);
        RoomOperationResult rejected = context.Service.UpdateRoomConfiguration(command, 1);

        Assert.AreEqual(RoomOperationStatus.NotFound, rejected.Status);
    }

    private static PrivateRoom CreateRoomWithOpponent(RoomsService service)
    {
        RoomOperationResult created = service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"),
            new LobbyConfiguration(5, GameTimeSeconds, TurnTimeSeconds));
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
