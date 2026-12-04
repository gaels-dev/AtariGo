using Microsoft.Extensions.Logging.Abstractions;
using AtariGo.Contracts.Validation;
using AtariGo.Server.Application.Rooms;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Tests.RoomInvitations;

namespace AtariGo.Server.Tests.Rooms;
[TestClass]
[TestCategory("Unit")]
public sealed class RoomsServiceTests
{
    private const long SavedGameId = 42;

    [TestMethod]
    [DataRow("MatchesStartRoomStartAttemptId")]
    [DataRow("MatchesForeign")]
    [DataRow("MatchesStale")]
    [DataRow("MatchesEarlyStatus")]
    [DataRow("MatchesFinishedRoomGameId")]
    public async Task
        ReserveStart_RequiresFreshConfirmationsFromBothPlayers_MatchesExpectedValuesAsync(
        string observationName)
    {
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
        RoomOperationStatus foreign = service.ConfirmStart(room.RoomId, start.ReservationId, 99);
        RoomOperationStatus stale = service.ConfirmStart(room.RoomId, Guid.NewGuid(), opponentId);
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        RoomOperationResult early = service.CompleteStart(start, SavedGameId);
        service.ConfirmStart(room.RoomId, start.ReservationId, opponentId);
        bool ready = await service.WaitForStartConfirmationAsync(start, CancellationToken.None);
        RoomOperationResult finished = service.CompleteStart(start, SavedGameId);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesStartRoomStartAttemptId" => (
                (object? )(global::System.Guid? )(start.ReservationId),
                (object? )(start.Room.StartAttemptId)),
            "MatchesForeign" => ((object? )(RoomOperationStatus.NotMember), (object? )(foreign)),
            "MatchesStale" => ((object? )(RoomOperationStatus.StartInterrupted), (object? )(stale)),
            "MatchesEarlyStatus" => (
                (object? )(RoomOperationStatus.StartInterrupted),
                (object? )(early.Status)),
            "MatchesFinishedRoomGameId" => (
                (object? )(long? )(SavedGameId),
                (object? )(finished.Room?.GameId)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ReserveStart_RequiresFreshConfirmationsFromBothPlayers_AcceptsReadyAsync()
    {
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
        RoomOperationStatus foreign = service.ConfirmStart(room.RoomId, start.ReservationId, 99);
        RoomOperationStatus stale = service.ConfirmStart(room.RoomId, Guid.NewGuid(), opponentId);
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        RoomOperationResult early = service.CompleteStart(start, SavedGameId);
        service.ConfirmStart(room.RoomId, start.ReservationId, opponentId);
        bool ready = await service.WaitForStartConfirmationAsync(start, CancellationToken.None);
        RoomOperationResult finished = service.CompleteStart(start, SavedGameId);
        Assert.IsTrue(ready);
    }


    [TestMethod]
    public async Task
        ReserveStart_RequiresFreshConfirmationsFromBothPlayers_OmitsFinishedRoomStartAttemptIdAsync()
    {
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
        RoomOperationStatus foreign = service.ConfirmStart(room.RoomId, start.ReservationId, 99);
        RoomOperationStatus stale = service.ConfirmStart(room.RoomId, Guid.NewGuid(), opponentId);
        service.ConfirmStart(room.RoomId, start.ReservationId, room.Host.UserId);
        RoomOperationResult early = service.CompleteStart(start, SavedGameId);
        service.ConfirmStart(room.RoomId, start.ReservationId, opponentId);
        bool ready = await service.WaitForStartConfirmationAsync(start, CancellationToken.None);
        RoomOperationResult finished = service.CompleteStart(start, SavedGameId);
        Assert.IsNull(finished.Room?.StartAttemptId);
    }


    [TestMethod]
    [DataRow(true, PrivateRoomNotice.OpponentDisconnected)]
    [DataRow(false, PrivateRoomNotice.HostDisconnected)]
    public async Task ReserveStart_MissingConfirmation_RejectsReadyAsync(
        bool hostConfirms,
        PrivateRoomNotice expected)
    {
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
            new RoomObservation(confirmingPlayer, room.RoomId, start.Room.Version),
            timeout.Token).GetAsyncEnumerator();
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, confirmingPlayer);
        time.Advance(TimeSpan.FromSeconds(3));
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        Assert.IsFalse(ready);
        _ = await update;
        if (hostConfirms)
        {
        }
    }


    [TestMethod]
    [DataRow(true, PrivateRoomNotice.OpponentDisconnected)]
    [DataRow(false, PrivateRoomNotice.HostDisconnected)]
    public async Task ReserveStart_MissingConfirmation_AcceptsUpdateAsync(
        bool hostConfirms,
        PrivateRoomNotice expected)
    {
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
            new RoomObservation(confirmingPlayer, room.RoomId, start.Room.Version),
            timeout.Token).GetAsyncEnumerator();
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, confirmingPlayer);
        time.Advance(TimeSpan.FromSeconds(3));
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        Assert.IsTrue(await update);
        if (hostConfirms)
        {
        }
    }


    [TestMethod]
    [DataRow(true, PrivateRoomNotice.OpponentDisconnected, "MatchesWatcherCurrentRoomNotice")]
    [DataRow(false, PrivateRoomNotice.HostDisconnected, "MatchesWatcherCurrentRoomNotice")]
    [DataRow(true, PrivateRoomNotice.OpponentDisconnected, "MatchesWatcherCurrentRoomIsClosed")]
    [DataRow(false, PrivateRoomNotice.HostDisconnected, "MatchesWatcherCurrentRoomIsClosed")]
    public async Task ReserveStart_MissingConfirmation_MatchesExpectedValuesAsync(
        bool hostConfirms,
        PrivateRoomNotice expected,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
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
            new RoomObservation(confirmingPlayer, room.RoomId, start.Room.Version),
            timeout.Token).GetAsyncEnumerator();
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, confirmingPlayer);
        time.Advance(TimeSpan.FromSeconds(3));
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        _ = await update;
        observations["MatchesWatcherCurrentRoomNotice"] = (
            (object? )(global::AtariGo.Server.Application.Rooms.PrivateRoomNotice? )(expected),
            (object? )(watcher.Current.Room?.Notice));
        observations["MatchesWatcherCurrentRoomIsClosed"] = (
            (object? )(bool? )(!hostConfirms),
            (object? )(watcher.Current.Room?.IsClosed));
        if (hostConfirms)
        {
        }

        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(true, PrivateRoomNotice.OpponentDisconnected)]
    [DataRow(false, PrivateRoomNotice.HostDisconnected)]
    public async Task ReserveStart_MissingConfirmation_OmitsWatcherCurrentRoomGameIdAsync(
        bool hostConfirms,
        PrivateRoomNotice expected)
    {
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
            new RoomObservation(confirmingPlayer, room.RoomId, start.Room.Version),
            timeout.Token).GetAsyncEnumerator();
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, confirmingPlayer);
        time.Advance(TimeSpan.FromSeconds(3));
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        _ = await update;
        Assert.IsNull(watcher.Current.Room?.GameId);
        if (hostConfirms)
        {
        }
    }


    [TestMethod]
    [DataRow(true, PrivateRoomNotice.OpponentDisconnected)]
    public async Task ReserveStart_MissingConfirmation_OmitsWatcherCurrentRoomOpponent5Async(
        bool hostConfirms,
        PrivateRoomNotice expected)
    {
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
            new RoomObservation(confirmingPlayer, room.RoomId, start.Room.Version),
            timeout.Token).GetAsyncEnumerator();
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        service.ConfirmStart(room.RoomId, start.ReservationId, confirmingPlayer);
        time.Advance(TimeSpan.FromSeconds(3));
        bool ready = await service.WaitForStartConfirmationAsync(start, timeout.Token);
        service.CancelStart(start);
        _ = await update;
        if (hostConfirms)
        {
            Assert.IsNull(watcher.Current.Room?.Opponent);
        }
    }


    [TestMethod]
    [DataRow(true, PrivateRoomNotice.HostDisconnected)]
    [DataRow(false, PrivateRoomNotice.OpponentDisconnected)]
    public async Task PlayerDisconnected_WaitingRoom_AcceptsUpdateAsync(
        bool isHost,
        PrivateRoomNotice expected)
    {
        using var connections = new SessionConnectionRegistry();
        var service = new RoomsService(
            TimeProvider.System,
            connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        int departed = isHost ? room.Host.UserId : room.Opponent!.UserId;
        int remaining = isHost ? room.Opponent!.UserId : room.Host.UserId;
        using SessionConnectionLease connection = connections.Register(
            new SessionConnectionInfo(departed, departed, "Player"))!;
        connections.PlayerDisconnected += service.PlayerDisconnected;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using IAsyncEnumerator<RoomOperationResult> watcher = service.WatchRoomAsync(
            new RoomObservation(remaining, room.RoomId, room.Version),
            timeout.Token).GetAsyncEnumerator();
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        connections.Remove(connection);
        Assert.IsTrue(await update);
        if (!isHost)
        {
        }
    }


    [TestMethod]
    [DataRow(true, PrivateRoomNotice.HostDisconnected, "MatchesWatcherCurrentRoomNotice")]
    [DataRow(false, PrivateRoomNotice.OpponentDisconnected, "MatchesWatcherCurrentRoomNotice")]
    [DataRow(true, PrivateRoomNotice.HostDisconnected, "MatchesWatcherCurrentRoomIsClosed")]
    [DataRow(false, PrivateRoomNotice.OpponentDisconnected, "MatchesWatcherCurrentRoomIsClosed")]
    public async Task PlayerDisconnected_WaitingRoom_MatchesExpectedValuesAsync(
        bool isHost,
        PrivateRoomNotice expected,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var connections = new SessionConnectionRegistry();
        var service = new RoomsService(
            TimeProvider.System,
            connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        int departed = isHost ? room.Host.UserId : room.Opponent!.UserId;
        int remaining = isHost ? room.Opponent!.UserId : room.Host.UserId;
        using SessionConnectionLease connection = connections.Register(
            new SessionConnectionInfo(departed, departed, "Player"))!;
        connections.PlayerDisconnected += service.PlayerDisconnected;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using IAsyncEnumerator<RoomOperationResult> watcher = service.WatchRoomAsync(
            new RoomObservation(remaining, room.RoomId, room.Version),
            timeout.Token).GetAsyncEnumerator();
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        connections.Remove(connection);
        _ = await update;
        observations["MatchesWatcherCurrentRoomNotice"] = (
            (object? )(global::AtariGo.Server.Application.Rooms.PrivateRoomNotice? )(expected),
            (object? )(watcher.Current.Room?.Notice));
        observations["MatchesWatcherCurrentRoomIsClosed"] = (
            (object? )(bool? )(isHost),
            (object? )(watcher.Current.Room?.IsClosed));
        if (!isHost)
        {
        }

        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(false, PrivateRoomNotice.OpponentDisconnected)]
    public async Task PlayerDisconnected_WaitingRoom_OmitsWatcherCurrentRoomOpponentAsync(
        bool isHost,
        PrivateRoomNotice expected)
    {
        using var connections = new SessionConnectionRegistry();
        var service = new RoomsService(
            TimeProvider.System,
            connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        int departed = isHost ? room.Host.UserId : room.Opponent!.UserId;
        int remaining = isHost ? room.Opponent!.UserId : room.Host.UserId;
        using SessionConnectionLease connection = connections.Register(
            new SessionConnectionInfo(departed, departed, "Player"))!;
        connections.PlayerDisconnected += service.PlayerDisconnected;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using IAsyncEnumerator<RoomOperationResult> watcher = service.WatchRoomAsync(
            new RoomObservation(remaining, room.RoomId, room.Version),
            timeout.Token).GetAsyncEnumerator();
        Task<bool> update = watcher.MoveNextAsync().AsTask();
        connections.Remove(connection);
        _ = await update;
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
    public void CreatePrivateRoom_CaptureGoal_MatchesResultStatus(
        int goal,
        RoomOperationStatus expectedStatus)
    {
        RoomsService service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        RoomOperationResult result = service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"),
            new LobbyConfiguration(goal, 0, 30));
        Assert.AreEqual(expectedStatus, result.Status);
        if (expectedStatus == RoomOperationStatus.Success)
        {
        }
        else
        {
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
    public void CreatePrivateRoom_CaptureGoal_MatchesResultRoomConfigurationCaptureGoal2(
        int goal,
        RoomOperationStatus expectedStatus)
    {
        RoomsService service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        RoomOperationResult result = service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"),
            new LobbyConfiguration(goal, 0, 30));
        if (expectedStatus == RoomOperationStatus.Success)
        {
            Assert.AreEqual(goal, result.Room?.Configuration.CaptureGoal);
        }
        else
        {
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
    public void CreatePrivateRoom_CaptureGoal_OmitsResultRoom(
        int goal,
        RoomOperationStatus expectedStatus)
    {
        RoomsService service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        RoomOperationResult result = service.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"),
            new LobbyConfiguration(goal, 0, 30));
        if (expectedStatus == RoomOperationStatus.Success)
        {
        }
        else
        {
            Assert.IsNull(result.Room);
        }
    }


    [TestMethod]
    [DataRow(1, "MatchesResultStatus")]
    [DataRow(3, "MatchesResultStatus")]
    [DataRow(5, "MatchesResultStatus")]
    [DataRow(1, "MatchesResultRoomConfigurationCaptureGoal")]
    [DataRow(3, "MatchesResultRoomConfigurationCaptureGoal")]
    [DataRow(5, "MatchesResultRoomConfigurationCaptureGoal")]
    public void UpdateRoomConfiguration_HostCaptureGoal_MatchesExpectedValues(
        int goal,
        string observationName)
    {
        RoomsService service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        UpdateRoomConfigurationCommand command = new UpdateRoomConfigurationCommand(
            room.RoomId,
            new LobbyConfiguration(goal, 0, 30),
            room.Version);
        RoomOperationResult result = service.UpdateRoomConfiguration(command, room.Host.UserId);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultStatus" => (
                (object? )(RoomOperationStatus.Success),
                (object? )(result.Status)),
            "MatchesResultRoomConfigurationCaptureGoal" => (
                (object? )(int? )(goal),
                (object? )(result.Room?.Configuration.CaptureGoal)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void CreatePrivateRoom_NewRooms_MatchesRoomInvitationCodeLength()
    {
        RoomsService service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        HashSet<string> codes = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 1; index <= 32; index++)
        {
            PrivateRoom room = service.CreatePrivateRoom(
                new LobbyParticipant(index, "Host"),
                new LobbyConfiguration(1, 0, 30)).Room!;
            Assert.AreEqual(6, room.InvitationCode.Length);
            _ = RoomInvitationCodeRules.IsValid(room.InvitationCode);
            _ = codes.Add(room.InvitationCode);
        }

        PrivateRoom first = service.CreatePrivateRoom(
            new LobbyParticipant(100, "Host"),
            new LobbyConfiguration(1, 0, 30)).Room!;
        RoomOperationResult joined = service.JoinRoom(
            new LobbyParticipant(101, "Opponent"),
            new RoomLocator(0, first.InvitationCode));
    }


    [TestMethod]
    [DataRow("AcceptsRoomInvitationCodeRulesIsValidRoomInvitationCode")]
    [DataRow("AcceptsCodesAddRoomInvitationCode")]
    public void CreatePrivateRoom_NewRooms_AcceptsExpectedConditions(string observationName)
    {
        var observations = new Dictionary<string, List<bool?>>
        {
            ["AcceptsRoomInvitationCodeRulesIsValidRoomInvitationCode"] = new List<bool?>(),
            ["AcceptsCodesAddRoomInvitationCode"] = new List<bool?>()
        };
        RoomsService service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        HashSet<string> codes = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 1; index <= 32; index++)
        {
            PrivateRoom room = service.CreatePrivateRoom(
                new LobbyParticipant(index, "Host"),
                new LobbyConfiguration(1, 0, 30)).Room!;
            observations["AcceptsRoomInvitationCodeRulesIsValidRoomInvitationCode"].Add(
                RoomInvitationCodeRules.IsValid(room.InvitationCode));
            observations["AcceptsCodesAddRoomInvitationCode"].Add(codes.Add(room.InvitationCode));
        }

        PrivateRoom first = service.CreatePrivateRoom(
            new LobbyParticipant(100, "Host"),
            new LobbyConfiguration(1, 0, 30)).Room!;
        RoomOperationResult joined = service.JoinRoom(
            new LobbyParticipant(101, "Opponent"),
            new RoomLocator(0, first.InvitationCode));
        List<bool?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value == true));
    }


    [TestMethod]
    [DataRow("MatchesJoinedStatus")]
    [DataRow("MatchesJoinedRoomRoomId")]
    public void CreatePrivateRoom_NewRooms_MatchesExpectedValues3(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        RoomsService service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        HashSet<string> codes = new HashSet<string>(StringComparer.Ordinal);
        for (int index = 1; index <= 32; index++)
        {
            PrivateRoom room = service.CreatePrivateRoom(
                new LobbyParticipant(index, "Host"),
                new LobbyConfiguration(1, 0, 30)).Room!;
            _ = RoomInvitationCodeRules.IsValid(room.InvitationCode);
            _ = codes.Add(room.InvitationCode);
        }

        PrivateRoom first = service.CreatePrivateRoom(
            new LobbyParticipant(100, "Host"),
            new LobbyConfiguration(1, 0, 30)).Room!;
        RoomOperationResult joined = service.JoinRoom(
            new LobbyParticipant(101, "Opponent"),
            new RoomLocator(0, first.InvitationCode));
        observations["MatchesJoinedStatus"] = (
            (object? )(RoomOperationStatus.Success),
            (object? )(joined.Status));
        observations["MatchesJoinedRoomRoomId"] = (
            (object? )(first.RoomId),
            (object? )(joined.Room!.RoomId));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ReserveStart_ConcurrentRequests_RejectsPublishedBeforeSavingAsync()
    {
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
        Task<bool> nextUpdate = observer.MoveNextAsync().AsTask();
        RoomStartReservation reservation = service.ReserveStart(request).Reservation!;
        RoomStartReservationResult competingStart = service.ReserveStart(request);
        bool publishedBeforeSaving = nextUpdate.IsCompleted;
        RoomOperationResult confirmed = service.CompleteStart(
            reservation,
            SavedGameId,
            initializeGame);
        RoomOperationResult repeatedConfirmation = service.CompleteStart(
            reservation,
            SavedGameId,
            initializeGame);
        bool received = await nextUpdate;
        RoomStartReservationResult retried = service.ReserveStart(request);
        Assert.IsFalse(publishedBeforeSaving);
    }


    [TestMethod]
    [DataRow("MatchesCompetingStartStatus")]
    [DataRow("MatchesConfirmedRoomGameId")]
    [DataRow("MatchesRepeatedConfirmationRoom")]
    [DataRow("MatchesRepeatedConfirmationStatus")]
    [DataRow("MatchesInitializationCount")]
    [DataRow("MatchesObserverCurrentRoom")]
    [DataRow("MatchesRetriedRoom")]
    public async Task ReserveStart_ConcurrentRequests_MatchesExpectedValuesAsync(
        string observationName)
    {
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
        Task<bool> nextUpdate = observer.MoveNextAsync().AsTask();
        RoomStartReservation reservation = service.ReserveStart(request).Reservation!;
        RoomStartReservationResult competingStart = service.ReserveStart(request);
        bool publishedBeforeSaving = nextUpdate.IsCompleted;
        RoomOperationResult confirmed = service.CompleteStart(
            reservation,
            SavedGameId,
            initializeGame);
        RoomOperationResult repeatedConfirmation = service.CompleteStart(
            reservation,
            SavedGameId,
            initializeGame);
        bool received = await nextUpdate;
        RoomStartReservationResult retried = service.ReserveStart(request);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesCompetingStartStatus" => (
                (object? )(RoomOperationStatus.StartInProgress),
                (object? )(competingStart.Status)),
            "MatchesConfirmedRoomGameId" => (
                (object? )(long? )(SavedGameId),
                (object? )(confirmed.Room?.GameId)),
            "MatchesRepeatedConfirmationRoom" => (
                (object? )(confirmed.Room),
                (object? )(repeatedConfirmation.Room)),
            "MatchesRepeatedConfirmationStatus" => (
                (object? )(RoomOperationStatus.Success),
                (object? )(repeatedConfirmation.Status)),
            "MatchesInitializationCount" => ((object? )(1), (object? )(initializationCount)),
            "MatchesObserverCurrentRoom" => (
                (object? )(confirmed.Room),
                (object? )(observer.Current.Room)),
            "MatchesRetriedRoom" => ((object? )(confirmed.Room), (object? )(retried.Room)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ReserveStart_ConcurrentRequests_AcceptsReceivedAsync()
    {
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
        Task<bool> nextUpdate = observer.MoveNextAsync().AsTask();
        RoomStartReservation reservation = service.ReserveStart(request).Reservation!;
        RoomStartReservationResult competingStart = service.ReserveStart(request);
        bool publishedBeforeSaving = nextUpdate.IsCompleted;
        RoomOperationResult confirmed = service.CompleteStart(
            reservation,
            SavedGameId,
            initializeGame);
        RoomOperationResult repeatedConfirmation = service.CompleteStart(
            reservation,
            SavedGameId,
            initializeGame);
        bool received = await nextUpdate;
        RoomStartReservationResult retried = service.ReserveStart(request);
        Assert.IsTrue(received);
    }


    [TestMethod]
    public async Task ReserveStart_ConcurrentRequests_OmitsRetriedReservationAsync()
    {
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
        Task<bool> nextUpdate = observer.MoveNextAsync().AsTask();
        RoomStartReservation reservation = service.ReserveStart(request).Reservation!;
        RoomStartReservationResult competingStart = service.ReserveStart(request);
        bool publishedBeforeSaving = nextUpdate.IsCompleted;
        RoomOperationResult confirmed = service.CompleteStart(
            reservation,
            SavedGameId,
            initializeGame);
        RoomOperationResult repeatedConfirmation = service.CompleteStart(
            reservation,
            SavedGameId,
            initializeGame);
        bool received = await nextUpdate;
        RoomStartReservationResult retried = service.ReserveStart(request);
        Assert.IsNull(retried.Reservation);
    }


    [TestMethod]
    [DataRow("MatchesStaleStartStatus")]
    [DataRow("MatchesOpponentStartStatus")]
    public void ReserveStart_StaleVersionOrOpponent_MatchesExpectedValues(string observationName)
    {
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var stale = new RoomStartRequest(room.RoomId, room.Version - 1, room.Host.UserId);
        var opponent = new RoomStartRequest(room.RoomId, room.Version, room.Opponent!.UserId);
        RoomStartReservationResult staleStart = service.ReserveStart(stale);
        RoomStartReservationResult opponentStart = service.ReserveStart(opponent);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesStaleStartStatus" => (
                (object? )(RoomOperationStatus.VersionMismatch),
                (object? )(staleStart.Status)),
            "MatchesOpponentStartStatus" => (
                (object? )(RoomOperationStatus.NotMember),
                (object? )(opponentStart.Status)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesRetriedStatus")]
    [DataRow("MatchesConfirmedRoomGameId")]
    public void CancelStart_ActiveReservation_MatchesExpectedValues(string observationName)
    {
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        RoomStartReservation reservation = service.ReserveStart(request).Reservation!;
        service.CancelStart(reservation);
        RoomStartReservationResult retried = service.ReserveStart(request);
        RoomOperationResult confirmed = service.CompleteStart(retried.Reservation!, SavedGameId);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesRetriedStatus" => (
                (object? )(RoomOperationStatus.Success),
                (object? )(retried.Status)),
            "MatchesConfirmedRoomGameId" => (
                (object? )(long? )(SavedGameId),
                (object? )(confirmed.Room?.GameId)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesActiveStatus")]
    [DataRow("MatchesRetrySavedGameId")]
    [DataRow("MatchesCompetingStatus")]
    [DataRow("MatchesStaleStatus")]
    [DataRow("MatchesWrongGameStatus")]
    [DataRow("MatchesConfirmedStatus")]
    [DataRow("MatchesConfirmedRoomGameId")]
    public void ReserveStart_SavedGameRetry_MatchesExpectedValues(string observationName)
    {
        using var connections = new SessionConnectionRegistry();
        var service = new RoomsService(
            TimeProvider.System,
            connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        RoomStartReservation original = service.ReserveStart(request).Reservation!;
        service.RecordSavedStart(original, SavedGameId);
        RoomStartReservationResult active = service.ReserveStart(request);
        service.CancelStart(original);
        RoomStartReservation retry = service.ReserveStart(request).Reservation!;
        service.CancelStart(original);
        RoomStartReservationResult competing = service.ReserveStart(request);
        RoomOperationResult stale = service.CompleteStart(original, SavedGameId);
        RoomOperationResult wrongGame = service.CompleteStart(retry, SavedGameId + 1);
        RoomOperationResult confirmed = service.CompleteStart(retry, SavedGameId);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesActiveStatus" => (
                (object? )(RoomOperationStatus.StartInProgress),
                (object? )(active.Status)),
            "MatchesRetrySavedGameId" => (
                (object? )(long? )(SavedGameId),
                (object? )(retry.SavedGameId)),
            "MatchesCompetingStatus" => (
                (object? )(RoomOperationStatus.StartInProgress),
                (object? )(competing.Status)),
            "MatchesStaleStatus" => (
                (object? )(RoomOperationStatus.StartInProgress),
                (object? )(stale.Status)),
            "MatchesWrongGameStatus" => (
                (object? )(RoomOperationStatus.StartInProgress),
                (object? )(wrongGame.Status)),
            "MatchesConfirmedStatus" => (
                (object? )(RoomOperationStatus.Success),
                (object? )(confirmed.Status)),
            "MatchesConfirmedRoomGameId" => (
                (object? )(long? )(SavedGameId),
                (object? )(confirmed.Room?.GameId)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void ReserveStart_SavedGameRetry_AreNotEqualRetryReservationId()
    {
        using var connections = new SessionConnectionRegistry();
        var service = new RoomsService(
            TimeProvider.System,
            connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var request = new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId);
        RoomStartReservation original = service.ReserveStart(request).Reservation!;
        service.RecordSavedStart(original, SavedGameId);
        RoomStartReservationResult active = service.ReserveStart(request);
        service.CancelStart(original);
        RoomStartReservation retry = service.ReserveStart(request).Reservation!;
        service.CancelStart(original);
        RoomStartReservationResult competing = service.ReserveStart(request);
        RoomOperationResult stale = service.CompleteStart(original, SavedGameId);
        RoomOperationResult wrongGame = service.CompleteStart(retry, SavedGameId + 1);
        RoomOperationResult confirmed = service.CompleteStart(retry, SavedGameId);
        Assert.AreNotEqual(original.ReservationId, retry.ReservationId);
    }


    [TestMethod]
    public async Task UpdateRoomConfiguration_Host_AcceptsReceivedAllValueValueAsync()
    {
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using IAsyncEnumerator<RoomOperationResult> host = service.WatchRoomAsync(
            new RoomObservation(room.Host.UserId, room.RoomId, room.Version),
            timeout.Token).GetAsyncEnumerator();
        await using IAsyncEnumerator<RoomOperationResult> guest = service.WatchRoomAsync(
            new RoomObservation(room.Opponent!.UserId, room.RoomId, room.Version),
            timeout.Token).GetAsyncEnumerator();
        Task<bool> hostUpdate = host.MoveNextAsync().AsTask();
        Task<bool> guestUpdate = guest.MoveNextAsync().AsTask();
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId,
            new LobbyConfiguration(3, 600, 30),
            room.Version);
        PrivateRoom? persisted = null;
        RoomOperationResult updated = service.UpdateRoomConfiguration(command, room.Host.UserId);
        bool[] received = await Task.WhenAll(hostUpdate, guestUpdate);
        RoomStartReservation reservation = service.ReserveStart(
            new RoomStartRequest(room.RoomId, room.Version + 1, room.Host.UserId)).Reservation!;
        persisted = reservation.Room;
        RoomOperationResult started = service.CompleteStart(reservation, SavedGameId);
        Assert.IsTrue(received.All(value => value));
    }


    [TestMethod]
    [DataRow("MatchesUpdatedStatus")]
    [DataRow("MatchesUpdatedRoomVersion")]
    [DataRow("MatchesHostCurrentRoom")]
    [DataRow("MatchesGuestCurrentRoom")]
    [DataRow("MatchesPersistedConfiguration")]
    [DataRow("MatchesStartedRoomGameId")]
    public async Task UpdateRoomConfiguration_Host_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await using IAsyncEnumerator<RoomOperationResult> host = service.WatchRoomAsync(
            new RoomObservation(room.Host.UserId, room.RoomId, room.Version),
            timeout.Token).GetAsyncEnumerator();
        await using IAsyncEnumerator<RoomOperationResult> guest = service.WatchRoomAsync(
            new RoomObservation(room.Opponent!.UserId, room.RoomId, room.Version),
            timeout.Token).GetAsyncEnumerator();
        Task<bool> hostUpdate = host.MoveNextAsync().AsTask();
        Task<bool> guestUpdate = guest.MoveNextAsync().AsTask();
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId,
            new LobbyConfiguration(3, 600, 30),
            room.Version);
        PrivateRoom? persisted = null;
        RoomOperationResult updated = service.UpdateRoomConfiguration(command, room.Host.UserId);
        bool[] received = await Task.WhenAll(hostUpdate, guestUpdate);
        RoomStartReservation reservation = service.ReserveStart(
            new RoomStartRequest(room.RoomId, room.Version + 1, room.Host.UserId)).Reservation!;
        persisted = reservation.Room;
        RoomOperationResult started = service.CompleteStart(reservation, SavedGameId);
        _ = received.All(value => value);
        observations["MatchesUpdatedStatus"] = (
            (object? )(RoomOperationStatus.Success),
            (object? )(updated.Status));
        observations["MatchesUpdatedRoomVersion"] = (
            (object? )(int? )(room.Version + 1),
            (object? )(updated.Room?.Version));
        observations["MatchesHostCurrentRoom"] = (
            (object? )(updated.Room),
            (object? )(host.Current.Room));
        observations["MatchesGuestCurrentRoom"] = (
            (object? )(updated.Room),
            (object? )(guest.Current.Room));
        observations["MatchesPersistedConfiguration"] = (
            (object? )(command.Configuration),
            (object? )(persisted?.Configuration));
        observations["MatchesStartedRoomGameId"] = (
            (object? )(long? )(SavedGameId),
            (object? )(started.Room?.GameId));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(2, "MatchesResultStatus")]
    [DataRow(3, "MatchesResultStatus")]
    [DataRow(2, "MatchesCurrentRoom")]
    [DataRow(3, "MatchesCurrentRoom")]
    public void UpdateRoomConfiguration_NonHost_MatchesExpectedValues(
        int userId,
        string observationName)
    {
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId,
            new LobbyConfiguration(3, 600, 30),
            room.Version);
        RoomOperationResult result = service.UpdateRoomConfiguration(command, userId);
        RoomOperationResult current = service.JoinRoom(
            room.Host,
            new RoomLocator(room.RoomId, string.Empty));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultStatus" => (
                (object? )(RoomOperationStatus.HostRequired),
                (object? )(result.Status)),
            "MatchesCurrentRoom" => ((object? )(room), (object? )(current.Room)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(2, 600, 30)]
    [DataRow(3, 600, 0)]
    [DataRow(3, -1, 30)]
    public void UpdateRoomConfiguration_InvalidValues_MatchesResultStatus(
        int captureGoal,
        int gameSeconds,
        int turnSeconds)
    {
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId,
            new LobbyConfiguration(captureGoal, gameSeconds, turnSeconds),
            room.Version);
        RoomOperationResult result = service.UpdateRoomConfiguration(command, room.Host.UserId);
        RoomOperationResult current = service.JoinRoom(
            room.Host,
            new RoomLocator(room.RoomId, string.Empty));
        (object? expectedObservation, object? actualObservation) = (
            (object? )(RoomOperationStatus.InvalidConfiguration),
            (object? )(result.Status));
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(2, 600, 30)]
    [DataRow(3, 600, 0)]
    [DataRow(3, -1, 30)]
    public void UpdateRoomConfiguration_InvalidValues_MatchesCurrentRoom(
        int captureGoal,
        int gameSeconds,
        int turnSeconds)
    {
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId,
            new LobbyConfiguration(captureGoal, gameSeconds, turnSeconds),
            room.Version);
        RoomOperationResult result = service.UpdateRoomConfiguration(command, room.Host.UserId);
        RoomOperationResult current = service.JoinRoom(
            room.Host,
            new RoomLocator(room.RoomId, string.Empty));
        (
            object? expectedObservation,
            object? actualObservation) = ((object? )(room), (object? )(current.Room));
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(0, "MatchesResultStatus")]
    [DataRow(20, "MatchesResultStatus")]
    [DataRow(0, "MatchesResultRoomConfigurationTurnTimeSeconds")]
    [DataRow(20, "MatchesResultRoomConfigurationTurnTimeSeconds")]
    public void UpdateRoomConfiguration_IndependentTurnClock_MatchesExpectedValues(
        int legacySeconds,
        string observationName)
    {
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId,
            new LobbyConfiguration(3, legacySeconds, 30),
            room.Version);
        RoomOperationResult result = service.UpdateRoomConfiguration(command, room.Host.UserId);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultStatus" => (
                (object? )(RoomOperationStatus.Success),
                (object? )(result.Status)),
            "MatchesResultRoomConfigurationTurnTimeSeconds" => (
                (object? )(30),
                (object? )(result.Room!.Configuration.TurnTimeSeconds)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesFirstStatus")]
    [DataRow("MatchesStaleStatus")]
    [DataRow("MatchesStartStatus")]
    public async Task UpdateRoomConfiguration_UpdateBeforeStart_MatchesExpectedValuesAsync(
        string observationName)
    {
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId,
            new LobbyConfiguration(3, 600, 30),
            room.Version);
        RoomOperationResult first = service.UpdateRoomConfiguration(command, room.Host.UserId);
        RoomOperationResult stale = service.UpdateRoomConfiguration(command, room.Host.UserId);
        RoomStartReservationResult start = service.ReserveStart(
            new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesFirstStatus" => (
                (object? )(RoomOperationStatus.Success),
                (object? )(first.Status)),
            "MatchesStaleStatus" => (
                (object? )(RoomOperationStatus.VersionMismatch),
                (object? )(stale.Status)),
            "MatchesStartStatus" => (
                (object? )(RoomOperationStatus.VersionMismatch),
                (object? )(start.Status)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesReservedStatus")]
    [DataRow("MatchesCompletedStatus")]
    [DataRow("MatchesStartedRoomConfiguration")]
    public void UpdateRoomConfiguration_StartReservedOrCompleted_MatchesExpectedValues(
        string observationName)
    {
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId,
            new LobbyConfiguration(3, 600, 30),
            room.Version);
        RoomStartReservation reservation = service.ReserveStart(
            new RoomStartRequest(room.RoomId, room.Version, room.Host.UserId)).Reservation!;
        RoomOperationResult reserved = service.UpdateRoomConfiguration(command, room.Host.UserId);
        RoomOperationResult started = service.CompleteStart(reservation, SavedGameId);
        RoomOperationResult completed = service.UpdateRoomConfiguration(
            command with { ExpectedVersion = started.Room!.Version },
            room.Host.UserId);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesReservedStatus" => (
                (object? )(RoomOperationStatus.StartInProgress),
                (object? )(reserved.Status)),
            "MatchesCompletedStatus" => (
                (object? )(RoomOperationStatus.StartInProgress),
                (object? )(completed.Status)),
            "MatchesStartedRoomConfiguration" => (
                (object? )(room.Configuration),
                (object? )(started.Room?.Configuration)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesUnchangedStatus")]
    [DataRow("MatchesUnchangedRoom")]
    [DataRow("MatchesClosedStatus")]
    [DataRow("MatchesUnknownStatus")]
    public void UpdateRoomConfiguration_IdenticalOrClosedRoom_MatchesExpectedValues(
        string observationName)
    {
        var service = new RoomsService(
            TimeProvider.System,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoomWithOpponent(service);
        var command = new UpdateRoomConfigurationCommand(
            room.RoomId,
            room.Configuration,
            room.Version);
        RoomOperationResult unchanged = service.UpdateRoomConfiguration(command, room.Host.UserId);
        service.LeaveRoom(room.Host.UserId, room.RoomId);
        RoomOperationResult closed = service.UpdateRoomConfiguration(command, room.Host.UserId);
        RoomOperationResult unknown = service.UpdateRoomConfiguration(
            command with { RoomId = int.MaxValue },
            room.Host.UserId);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesUnchangedStatus" => (
                (object? )(RoomOperationStatus.Success),
                (object? )(unchanged.Status)),
            "MatchesUnchangedRoom" => ((object? )(room), (object? )(unchanged.Room)),
            "MatchesClosedStatus" => (
                (object? )(RoomOperationStatus.NotFound),
                (object? )(closed.Status)),
            "MatchesUnknownStatus" => (
                (object? )(RoomOperationStatus.NotFound),
                (object? )(unknown.Status)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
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