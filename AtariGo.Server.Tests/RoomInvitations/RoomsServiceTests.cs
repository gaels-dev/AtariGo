using Microsoft.Extensions.Logging.Abstractions;
using AtariGo.Server.Application.RoomInvitations;
using AtariGo.Server.Application.Rooms;
using AtariGo.Server.Application.Sessions;

namespace AtariGo.Server.Tests.RoomInvitations;
[TestClass]
[TestCategory("Unit")]
public sealed class RoomsServiceTests
{
    [TestMethod]
    [DataRow("MatchesFirstStatus")]
    [DataRow("MatchesDuplicateInvitation")]
    public void SendRoomInvitation_Duplicate_MatchesExpectedValues(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var connections = new SessionConnectionRegistry();
        using SessionConnectionLease guest = Connect(connections, 2);
        var rooms = new RoomsService(
            TimeProvider.System,
            connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        var command = new SendRoomInvitationCommand(room.RoomId, 2);
        RoomInvitationResult first = rooms.SendRoomInvitation(
            command,
            new LobbyParticipant(2, "Guest"),
            1);
        RoomInvitationResult duplicate = rooms.SendRoomInvitation(
            command,
            new LobbyParticipant(2, "Guest"),
            1);
        bool notified = guest.OutboundEvents.Reader.TryRead(out var notification);
        observations["MatchesFirstStatus"] = (
            (object? )(RoomInvitationOperationStatus.Success),
            (object? )(first.Status));
        observations["MatchesDuplicateInvitation"] = (
            (object? )(first.Invitation),
            (object? )(duplicate.Invitation));
        _ = rooms.ListRoomInvitations(2, null);
        _ = rooms.ListRoomInvitations(3, room.RoomId);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void SendRoomInvitation_Duplicate_AcceptsNotified()
    {
        var connections = new SessionConnectionRegistry();
        using SessionConnectionLease guest = Connect(connections, 2);
        var rooms = new RoomsService(
            TimeProvider.System,
            connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        var command = new SendRoomInvitationCommand(room.RoomId, 2);
        RoomInvitationResult first = rooms.SendRoomInvitation(
            command,
            new LobbyParticipant(2, "Guest"),
            1);
        RoomInvitationResult duplicate = rooms.SendRoomInvitation(
            command,
            new LobbyParticipant(2, "Guest"),
            1);
        bool notified = guest.OutboundEvents.Reader.TryRead(out var notification);
        Assert.IsTrue(notified);
        _ = rooms.ListRoomInvitations(2, null);
        _ = rooms.ListRoomInvitations(3, room.RoomId);
    }


    [TestMethod]
    public void SendRoomInvitation_Duplicate_HasNotificationRoomInvitationsChanged()
    {
        var connections = new SessionConnectionRegistry();
        using SessionConnectionLease guest = Connect(connections, 2);
        var rooms = new RoomsService(
            TimeProvider.System,
            connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        var command = new SendRoomInvitationCommand(room.RoomId, 2);
        RoomInvitationResult first = rooms.SendRoomInvitation(
            command,
            new LobbyParticipant(2, "Guest"),
            1);
        RoomInvitationResult duplicate = rooms.SendRoomInvitation(
            command,
            new LobbyParticipant(2, "Guest"),
            1);
        bool notified = guest.OutboundEvents.Reader.TryRead(out var notification);
        Assert.IsNotNull(notification?.RoomInvitationsChanged);
        _ = rooms.ListRoomInvitations(2, null);
        _ = rooms.ListRoomInvitations(3, room.RoomId);
    }


    [TestMethod]
    [DataRow("HasCount")]
    [DataRow("HasCount2")]
    public void SendRoomInvitation_Duplicate_HasCountExpectedValues(string observationName)
    {
        var observations = new Dictionary<string, (int Value0, int Value1)>();
        var connections = new SessionConnectionRegistry();
        using SessionConnectionLease guest = Connect(connections, 2);
        var rooms = new RoomsService(
            TimeProvider.System,
            connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        var command = new SendRoomInvitationCommand(room.RoomId, 2);
        RoomInvitationResult first = rooms.SendRoomInvitation(
            command,
            new LobbyParticipant(2, "Guest"),
            1);
        RoomInvitationResult duplicate = rooms.SendRoomInvitation(
            command,
            new LobbyParticipant(2, "Guest"),
            1);
        bool notified = guest.OutboundEvents.Reader.TryRead(out var notification);
        observations["HasCount"] = (
            1,
            System.Linq.Enumerable.Count(rooms.ListRoomInvitations(2, null)));
        observations["HasCount2"] = (
            0,
            System.Linq.Enumerable.Count(rooms.ListRoomInvitations(3, room.RoomId)));
        (int expectedObservation, int actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesResultStatusRoomInvitationOperationStatusSuccess")]
    [DataRow("MatchesWinnerInvitationState")]
    public async Task RespondRoomInvitation_ConcurrentAcceptances_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var connections = new SessionConnectionRegistry();
        using SessionConnectionLease second = Connect(connections, 2);
        using SessionConnectionLease third = Connect(connections, 3);
        var rooms = new RoomsService(
            TimeProvider.System,
            connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        RoomInvitationEntry first = Send(rooms, room.RoomId, 2);
        RoomInvitationEntry other = Send(rooms, room.RoomId, 3);
        Task<RoomInvitationResult> left = Task.Run(
            () => rooms.RespondRoomInvitation(
                new RespondRoomInvitationCommand(first.InvitationId, true),
                new LobbyParticipant(2, "B")));
        Task<RoomInvitationResult> right = Task.Run(
            () => rooms.RespondRoomInvitation(
                new RespondRoomInvitationCommand(other.InvitationId, true),
                new LobbyParticipant(3, "C")));
        RoomInvitationResult[] results = await Task.WhenAll(left, right);
        RoomInvitationResult winner = results.Single(
            result => result.Status == RoomInvitationOperationStatus.Success);
        observations["MatchesResultStatusRoomInvitationOperationStatusSuccess"] = (
            (object? )(1),
            (object? )(results.Count(
                result => result.Status == RoomInvitationOperationStatus.Success)));
        observations["MatchesWinnerInvitationState"] = (
            (object? )(global::AtariGo.Server.Application.RoomInvitations.RoomInvitationStatus? )(RoomInvitationStatus.Accepted),
            (object? )(winner.Invitation?.State));
        _ = rooms.ListRoomInvitations(1, room.RoomId).Where(
            invitation => invitation.State == RoomInvitationStatus.Unavailable).ToArray();
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task RespondRoomInvitation_ConcurrentAcceptances_HasWinnerRoomOpponentAsync()
    {
        var connections = new SessionConnectionRegistry();
        using SessionConnectionLease second = Connect(connections, 2);
        using SessionConnectionLease third = Connect(connections, 3);
        var rooms = new RoomsService(
            TimeProvider.System,
            connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        RoomInvitationEntry first = Send(rooms, room.RoomId, 2);
        RoomInvitationEntry other = Send(rooms, room.RoomId, 3);
        Task<RoomInvitationResult> left = Task.Run(
            () => rooms.RespondRoomInvitation(
                new RespondRoomInvitationCommand(first.InvitationId, true),
                new LobbyParticipant(2, "B")));
        Task<RoomInvitationResult> right = Task.Run(
            () => rooms.RespondRoomInvitation(
                new RespondRoomInvitationCommand(other.InvitationId, true),
                new LobbyParticipant(3, "C")));
        RoomInvitationResult[] results = await Task.WhenAll(left, right);
        RoomInvitationResult winner = results.Single(
            result => result.Status == RoomInvitationOperationStatus.Success);
        Assert.IsNotNull(winner.Room?.Opponent);
        _ = rooms.ListRoomInvitations(1, room.RoomId).Where(
            invitation => invitation.State == RoomInvitationStatus.Unavailable).ToArray();
    }


    [TestMethod]
    public async Task RespondRoomInvitation_ConcurrentAcceptances_HasCountAsync()
    {
        var connections = new SessionConnectionRegistry();
        using SessionConnectionLease second = Connect(connections, 2);
        using SessionConnectionLease third = Connect(connections, 3);
        var rooms = new RoomsService(
            TimeProvider.System,
            connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        RoomInvitationEntry first = Send(rooms, room.RoomId, 2);
        RoomInvitationEntry other = Send(rooms, room.RoomId, 3);
        Task<RoomInvitationResult> left = Task.Run(
            () => rooms.RespondRoomInvitation(
                new RespondRoomInvitationCommand(first.InvitationId, true),
                new LobbyParticipant(2, "B")));
        Task<RoomInvitationResult> right = Task.Run(
            () => rooms.RespondRoomInvitation(
                new RespondRoomInvitationCommand(other.InvitationId, true),
                new LobbyParticipant(3, "C")));
        RoomInvitationResult[] results = await Task.WhenAll(left, right);
        RoomInvitationResult winner = results.Single(
            result => result.Status == RoomInvitationOperationStatus.Success);
        Assert.HasCount(
            1,
            rooms.ListRoomInvitations(1, room.RoomId).Where(
                invitation => invitation.State == RoomInvitationStatus.Unavailable).ToArray());
    }


    [TestMethod]
    [DataRow("MatchesAcceptedStatus")]
    [DataRow("MatchesAcceptedRoomConfigurationCaptureGoal")]
    [DataRow("MatchesRepeatedRoom")]
    public void RespondRoomInvitation_AfterConfigurationChange_MatchesExpectedValues(
        string observationName)
    {
        var connections = new SessionConnectionRegistry();
        using SessionConnectionLease guest = Connect(connections, 2);
        var rooms = new RoomsService(
            TimeProvider.System,
            connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        RoomInvitationEntry invitation = Send(rooms, room.RoomId, 2);
        rooms.UpdateRoomConfiguration(
            new UpdateRoomConfigurationCommand(
                room.RoomId,
                new LobbyConfiguration(5, 600, 30),
                room.Version),
            1);
        var decision = new RespondRoomInvitationCommand(invitation.InvitationId, true);
        RoomInvitationResult accepted = rooms.RespondRoomInvitation(
            decision,
            new LobbyParticipant(2, "Guest"));
        RoomInvitationResult repeated = rooms.RespondRoomInvitation(
            decision,
            new LobbyParticipant(2, "Guest"));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesAcceptedStatus" => (
                (object? )(RoomInvitationOperationStatus.Success),
                (object? )(accepted.Status)),
            "MatchesAcceptedRoomConfigurationCaptureGoal" => (
                (object? )(int? )(5),
                (object? )(accepted.Room?.Configuration.CaptureGoal)),
            "MatchesRepeatedRoom" => ((object? )(accepted.Room), (object? )(repeated.Room)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("cancel")]
    [DataRow("reject")]
    [DataRow("close")]
    [DataRow("code")]
    [DataRow("expire")]
    public void RespondRoomInvitation_InvalidatedInvitation_CannotJoin(string scenario)
    {
        var connections = new SessionConnectionRegistry();
        using SessionConnectionLease guest = Connect(connections, 2);
        var time = new ManualTimeProvider();
        var rooms = new RoomsService(time, connections, NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        RoomInvitationEntry invitation = Send(rooms, room.RoomId, 2);
        Invalidate(rooms, invitation, scenario);
        if (scenario == "expire")
        {
            time.Advance(TimeSpan.FromMinutes(2));
        }

        RoomInvitationResult result = rooms.RespondRoomInvitation(
            new RespondRoomInvitationCommand(invitation.InvitationId, true),
            new LobbyParticipant(2, "Guest"));
        Assert.AreNotEqual(RoomInvitationOperationStatus.Success, result.Status);
    }


    [TestMethod]
    [DataRow("MatchesNonHostStatus")]
    [DataRow("MatchesOfflineStatus")]
    [DataRow("MatchesStrangerStatus")]
    [DataRow("MatchesCancellationStatus")]
    [DataRow("MatchesListRoomInvitationsNullSingleState")]
    public void InvitationOperations_InvalidActorOrOfflineRecipient_MatchesExpectedValues(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var connections = new SessionConnectionRegistry();
        using SessionConnectionLease guest = Connect(connections, 2);
        var rooms = new RoomsService(
            TimeProvider.System,
            connections,
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        RoomInvitationEntry invitation = Send(rooms, room.RoomId, 2);
        RoomInvitationResult nonHost = rooms.SendRoomInvitation(
            new SendRoomInvitationCommand(room.RoomId, 2),
            new LobbyParticipant(2, "B"),
            3);
        RoomInvitationResult offline = rooms.SendRoomInvitation(
            new SendRoomInvitationCommand(room.RoomId, 3),
            new LobbyParticipant(3, "C"),
            1);
        RoomInvitationResult stranger = rooms.RespondRoomInvitation(
            new RespondRoomInvitationCommand(invitation.InvitationId, true),
            new LobbyParticipant(3, "C"));
        RoomInvitationResult cancellation = rooms.CancelRoomInvitation(invitation.InvitationId, 2);
        observations["MatchesNonHostStatus"] = (
            (object? )(RoomInvitationOperationStatus.PermissionDenied),
            (object? )(nonHost.Status));
        observations["MatchesOfflineStatus"] = (
            (object? )(RoomInvitationOperationStatus.RecipientOffline),
            (object? )(offline.Status));
        observations["MatchesStrangerStatus"] = (
            (object? )(RoomInvitationOperationStatus.PermissionDenied),
            (object? )(stranger.Status));
        observations["MatchesCancellationStatus"] = (
            (object? )(RoomInvitationOperationStatus.PermissionDenied),
            (object? )(cancellation.Status));
        observations["MatchesListRoomInvitationsNullSingleState"] = (
            (object? )(RoomInvitationStatus.Pending),
            (object? )(rooms.ListRoomInvitations(2, null).Single().State));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void RemoveExpiredRoomsAndInvitations_ExpiredEntries_AcceptsNotified()
    {
        var connections = new SessionConnectionRegistry();
        using SessionConnectionLease guest = Connect(connections, 2);
        var time = new ManualTimeProvider();
        var rooms = new RoomsService(time, connections, NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        Send(rooms, room.RoomId, 2);
        guest.OutboundEvents.Reader.TryRead(out _);
        time.Advance(TimeSpan.FromMinutes(2));
        rooms.RemoveExpiredRoomsAndInvitations();
        bool notified = guest.OutboundEvents.Reader.TryRead(out _);
        RoomInvitationStatus state = rooms.ListRoomInvitations(2, null).Single().State;
        time.Advance(TimeSpan.FromMinutes(2));
        rooms.RemoveExpiredRoomsAndInvitations();
        Assert.IsTrue(notified);
        _ = rooms.ListRoomInvitations(2, null);
    }


    [TestMethod]
    public void RemoveExpiredRoomsAndInvitations_ExpiredEntries_MatchesState()
    {
        var connections = new SessionConnectionRegistry();
        using SessionConnectionLease guest = Connect(connections, 2);
        var time = new ManualTimeProvider();
        var rooms = new RoomsService(time, connections, NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        Send(rooms, room.RoomId, 2);
        guest.OutboundEvents.Reader.TryRead(out _);
        time.Advance(TimeSpan.FromMinutes(2));
        rooms.RemoveExpiredRoomsAndInvitations();
        bool notified = guest.OutboundEvents.Reader.TryRead(out _);
        RoomInvitationStatus state = rooms.ListRoomInvitations(2, null).Single().State;
        time.Advance(TimeSpan.FromMinutes(2));
        rooms.RemoveExpiredRoomsAndInvitations();
        Assert.AreEqual(RoomInvitationStatus.Expired, state);
        _ = rooms.ListRoomInvitations(2, null);
    }


    [TestMethod]
    public void RemoveExpiredRoomsAndInvitations_ExpiredEntries_HasCount()
    {
        var connections = new SessionConnectionRegistry();
        using SessionConnectionLease guest = Connect(connections, 2);
        var time = new ManualTimeProvider();
        var rooms = new RoomsService(time, connections, NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        Send(rooms, room.RoomId, 2);
        guest.OutboundEvents.Reader.TryRead(out _);
        time.Advance(TimeSpan.FromMinutes(2));
        rooms.RemoveExpiredRoomsAndInvitations();
        bool notified = guest.OutboundEvents.Reader.TryRead(out _);
        RoomInvitationStatus state = rooms.ListRoomInvitations(2, null).Single().State;
        time.Advance(TimeSpan.FromMinutes(2));
        rooms.RemoveExpiredRoomsAndInvitations();
        Assert.HasCount(0, rooms.ListRoomInvitations(2, null));
    }


    [TestMethod]
    [DataRow("MatchesResultStatus")]
    [DataRow("MatchesBeforeExpiry")]
    public void SendRoomInvitation_EmailToOfflineFriend_MatchesExpectedValues(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var time = new ManualTimeProvider();
        var rooms = new RoomsService(
            time,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        var command = new SendRoomInvitationCommand(room.RoomId, 2)
        {
            SendByEmail = true
        };
        RoomInvitationResult result = rooms.SendRoomInvitation(
            command,
            new LobbyParticipant(2, "Friend"),
            1);
        time.Advance(TimeSpan.FromMinutes(3));
        RoomInvitationStatus beforeExpiry = rooms.ListRoomInvitations(2, null).Single().State;
        time.Advance(TimeSpan.FromMinutes(57));
        rooms.RemoveExpiredRoomsAndInvitations();
        observations["MatchesResultStatus"] = (
            (object? )(RoomInvitationOperationStatus.Success),
            (object? )(result.Status));
        observations["MatchesBeforeExpiry"] = (
            (object? )(RoomInvitationStatus.Pending),
            (object? )(beforeExpiry));
        _ = rooms.ListRoomInvitations(2, null).Single().State;
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public void
        SendRoomInvitation_EmailToOfflineFriend_AreNotEqualListRoomInvitationsNullSingleState()
    {
        var time = new ManualTimeProvider();
        var rooms = new RoomsService(
            time,
            new SessionConnectionRegistry(),
            NullLogger<RoomsService>.Instance);
        PrivateRoom room = CreateRoom(rooms);
        var command = new SendRoomInvitationCommand(room.RoomId, 2)
        {
            SendByEmail = true
        };
        RoomInvitationResult result = rooms.SendRoomInvitation(
            command,
            new LobbyParticipant(2, "Friend"),
            1);
        time.Advance(TimeSpan.FromMinutes(3));
        RoomInvitationStatus beforeExpiry = rooms.ListRoomInvitations(2, null).Single().State;
        time.Advance(TimeSpan.FromMinutes(57));
        rooms.RemoveExpiredRoomsAndInvitations();
        Assert.AreNotEqual(
            RoomInvitationStatus.Pending,
            rooms.ListRoomInvitations(2, null).Single().State);
    }


    private static SessionConnectionLease Connect(SessionConnectionRegistry registry, int userId)
    {
        return registry.Register(
            new SessionConnectionInfo(userId, userId, "Player") {
                Friends = Array.Empty<FriendPresenceEntry>() })!;
    }


    private static PrivateRoom CreateRoom(RoomsService rooms)
    {
        return rooms.CreatePrivateRoom(
            new LobbyParticipant(1, "Host"),
            new LobbyConfiguration(1, 600, 30)).Room!;
    }


    private static RoomInvitationEntry Send(RoomsService rooms, int roomId, int recipientId)
    {
        return rooms.SendRoomInvitation(
            new SendRoomInvitationCommand(roomId, recipientId),
            new LobbyParticipant(recipientId, "Recipient"),
            1).Invitation!;
    }


    private static void Invalidate(
        RoomsService rooms,
        RoomInvitationEntry invitation,
        string scenario)
    {
        switch (scenario)
        {
            case "cancel":
                rooms.CancelRoomInvitation(invitation.InvitationId, 1);
                break;
            case "reject":
                rooms.RespondRoomInvitation(
                    new RespondRoomInvitationCommand(invitation.InvitationId, false),
                    new LobbyParticipant(2, "B"));
                break;
            case "close":
                rooms.LeaveRoom(1, invitation.RoomId);
                break;
            case "code":
                rooms.JoinRoom(
                    new LobbyParticipant(3, "C"),
                    new RoomLocator(0, invitation.RoomCode));
                break;
        }
    }
}