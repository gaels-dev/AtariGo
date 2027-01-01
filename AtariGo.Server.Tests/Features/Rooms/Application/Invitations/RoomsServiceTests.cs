using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Tests.Support;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Application.Invitations;

namespace AtariGo.Server.Tests.Features.Rooms.Application.Invitations;

[TestClass]
[TestCategory("Unit")]
public sealed class RoomsServiceTests
{
    private const int DefaultCaptureGoal = 1;
    private const int GameTimeSeconds = 600;
    private const int TurnTimeSeconds = 30;
    private static readonly TimeSpan invitationLifetime = TimeSpan.FromMinutes(2);

    [TestMethod]
    public void SendRoomInvitation_Duplicate_ReturnsSamePendingInvitation()
    {
        using var context = new InvitationTestContext();
        RoomInvitationEntry first = context.Send();
        RoomInvitationEntry duplicate = context.Send();

        Assert.AreEqual(first, duplicate);
    }

    [TestMethod]
    public void SendRoomInvitation_OnlineRecipient_NotifiesRecipient()
    {
        using var context = new InvitationTestContext();
        context.Send();
        context.Guest.OutboundEvents.Reader.TryRead(out var notification);

        Assert.IsNotNull(notification?.RoomInvitationsChanged);
    }

    [TestMethod]
    public async Task RespondRoomInvitation_ConcurrentAcceptances_ProvidesOpponentAsync()
    {
        using var context = new InvitationTestContext();
        using SessionConnectionLease third = Connect(context.Connections, 3);
        RoomInvitationEntry first = context.Send();
        RoomInvitationEntry other = Send(context.Rooms, context.Room.RoomId, 3);
        Task<RoomInvitationResult> left = Task.Run(
            () => context.Rooms.RespondRoomInvitation(new RespondRoomInvitationCommand(
                first.InvitationId, true), new LobbyParticipant(2, "B")));
        Task<RoomInvitationResult> right = Task.Run(
            () => context.Rooms.RespondRoomInvitation(new RespondRoomInvitationCommand(
                other.InvitationId, true), new LobbyParticipant(3, "C")));
        RoomInvitationResult[] responses = await Task.WhenAll(left, right);
        RoomInvitationResult winner = responses.Single(
            response => response.Status == RoomInvitationOperationStatus.Success);
        RoomInvitationEntry[] unavailable = context.Rooms.ListRoomInvitations(1,
            context.Room.RoomId).Where(
                invitation => invitation.State == RoomInvitationStatus.Unavailable).ToArray();

        Assert.IsNotNull(winner.Room?.Opponent);
    }

    [TestMethod]
    public async Task RespondRoomInvitation_ConcurrentAcceptances_ReturnsAcceptedStateAsync()
    {
        using var context = new InvitationTestContext();
        using SessionConnectionLease third = Connect(context.Connections, 3);
        RoomInvitationEntry first = context.Send();
        RoomInvitationEntry other = Send(context.Rooms, context.Room.RoomId, 3);
        Task<RoomInvitationResult> left = Task.Run(
            () => context.Rooms.RespondRoomInvitation(new RespondRoomInvitationCommand(
                first.InvitationId, true), new LobbyParticipant(2, "B")));
        Task<RoomInvitationResult> right = Task.Run(
            () => context.Rooms.RespondRoomInvitation(new RespondRoomInvitationCommand(
                other.InvitationId, true), new LobbyParticipant(3, "C")));
        RoomInvitationResult[] responses = await Task.WhenAll(left, right);
        RoomInvitationResult winner = responses.Single(
            response => response.Status == RoomInvitationOperationStatus.Success);
        RoomInvitationEntry[] unavailable = context.Rooms.ListRoomInvitations(1,
            context.Room.RoomId).Where(
                invitation => invitation.State == RoomInvitationStatus.Unavailable).ToArray();

        Assert.AreEqual(RoomInvitationStatus.Accepted, winner.Invitation?.State);
    }

    [TestMethod]
    public async Task
    RespondRoomInvitation_ConcurrentAcceptances_KeepsExpectedUnavailableCountAsync()
    {
        using var context = new InvitationTestContext();
        using SessionConnectionLease third = Connect(context.Connections, 3);
        RoomInvitationEntry first = context.Send();
        RoomInvitationEntry other = Send(context.Rooms, context.Room.RoomId, 3);
        Task<RoomInvitationResult> left = Task.Run(
            () => context.Rooms.RespondRoomInvitation(new RespondRoomInvitationCommand(
                first.InvitationId, true), new LobbyParticipant(2, "B")));
        Task<RoomInvitationResult> right = Task.Run(
            () => context.Rooms.RespondRoomInvitation(new RespondRoomInvitationCommand(
                other.InvitationId, true), new LobbyParticipant(3, "C")));
        RoomInvitationResult[] responses = await Task.WhenAll(left, right);
        RoomInvitationResult winner = responses.Single(
            response => response.Status == RoomInvitationOperationStatus.Success);
        RoomInvitationEntry[] unavailable = context.Rooms.ListRoomInvitations(1,
            context.Room.RoomId).Where(
                invitation => invitation.State == RoomInvitationStatus.Unavailable).ToArray();

        Assert.HasCount(1, unavailable);
    }

    [TestMethod]
    public void RespondRoomInvitation_AfterConfigurationChange_UsesLatestConfiguration()
    {
        using var context = new InvitationTestContext();
        RoomInvitationEntry invitation = context.Send();
        var expected = new LobbyConfiguration(5, GameTimeSeconds, TurnTimeSeconds);
        context.Rooms.UpdateRoomConfiguration(new UpdateRoomConfigurationCommand(
            context.Room.RoomId, expected, context.Room.Version), 1);
        RoomInvitationResult accepted = context.Accept(invitation);

        Assert.AreEqual(expected, accepted.Room?.Configuration);
    }

    [TestMethod]
    public void RespondRoomInvitation_RepeatedAcceptance_ReturnsSameRoom()
    {
        using var context = new InvitationTestContext();
        RoomInvitationEntry invitation = context.Send();
        RoomInvitationResult accepted = context.Accept(invitation);
        RoomInvitationResult repeated = context.Accept(invitation);

        Assert.AreEqual(accepted.Room, repeated.Room);
    }

    [TestMethod]
    public void RespondRoomInvitation_CancelledInvitation_CannotJoin()
    {
        using var context = new InvitationTestContext();
        RoomInvitationEntry invitation = context.Send();
        context.Rooms.CancelRoomInvitation(invitation.InvitationId, 1);
        RoomInvitationResult acceptance = context.Accept(invitation);

        Assert.AreNotEqual(RoomInvitationOperationStatus.Success, acceptance.Status);
    }

    [TestMethod]
    public void RespondRoomInvitation_RejectedInvitation_CannotJoin()
    {
        using var context = new InvitationTestContext();
        RoomInvitationEntry invitation = context.Send();
        context.Rooms.RespondRoomInvitation(new RespondRoomInvitationCommand(
            invitation.InvitationId, false), new LobbyParticipant(2, "Guest"));
        RoomInvitationResult acceptance = context.Accept(invitation);

        Assert.AreNotEqual(RoomInvitationOperationStatus.Success, acceptance.Status);
    }

    [TestMethod]
    public void RespondRoomInvitation_ClosedRoom_CannotJoin()
    {
        using var context = new InvitationTestContext();
        RoomInvitationEntry invitation = context.Send();
        context.Rooms.LeaveRoom(1, context.Room.RoomId);
        RoomInvitationResult acceptance = context.Accept(invitation);

        Assert.AreNotEqual(RoomInvitationOperationStatus.Success, acceptance.Status);
    }

    [TestMethod]
    public void RespondRoomInvitation_RoomOccupiedByCode_CannotJoin()
    {
        using var context = new InvitationTestContext();
        RoomInvitationEntry invitation = context.Send();
        context.Rooms.JoinRoom(new LobbyParticipant(3, "Other"), new RoomLocator(0,
            context.Room.InvitationCode));
        RoomInvitationResult acceptance = context.Accept(invitation);

        Assert.AreNotEqual(RoomInvitationOperationStatus.Success, acceptance.Status);
    }

    [TestMethod]
    public void RespondRoomInvitation_ExpiredInvitation_CannotJoin()
    {
        using var context = new InvitationTestContext();
        RoomInvitationEntry invitation = context.Send();
        context.Time.Advance(invitationLifetime);
        RoomInvitationResult acceptance = context.Accept(invitation);

        Assert.AreNotEqual(RoomInvitationOperationStatus.Success, acceptance.Status);
    }

    [TestMethod]
    public void SendRoomInvitation_NonHost_ReturnsPermissionDeniedSendingStatus()
    {
        using var context = new InvitationTestContext();
        RoomInvitationEntry invitation = context.Send();
        RoomInvitationResult sending = context.Rooms.SendRoomInvitation(
            new SendRoomInvitationCommand(context.Room.RoomId, 2), new LobbyParticipant(
                2, "Guest"), 3);
        RoomInvitationEntry current = context.Rooms.ListRoomInvitations(2, null).Single();

        Assert.AreEqual(RoomInvitationOperationStatus.PermissionDenied, sending.Status);
    }

    [TestMethod]
    public void SendRoomInvitation_NonHost_PreservesExpectedCurrent()
    {
        using var context = new InvitationTestContext();
        RoomInvitationEntry invitation = context.Send();
        RoomInvitationResult sending = context.Rooms.SendRoomInvitation(
            new SendRoomInvitationCommand(context.Room.RoomId, 2), new LobbyParticipant(
                2, "Guest"), 3);
        RoomInvitationEntry current = context.Rooms.ListRoomInvitations(2, null).Single();

        Assert.AreEqual(invitation, current);
    }

    [TestMethod]
    public void SendRoomInvitation_OfflineRecipient_ReturnsRecipientOfflineSendingStatus()
    {
        using var context = new InvitationTestContext();
        RoomInvitationResult sending = context.Rooms.SendRoomInvitation(
            new SendRoomInvitationCommand(context.Room.RoomId, 3), new LobbyParticipant(
            3, "Other"), 1);
        IReadOnlyList<RoomInvitationEntry> invitations = context.Rooms.ListRoomInvitations(3, null);

        Assert.AreEqual(RoomInvitationOperationStatus.RecipientOffline, sending.Status);
    }

    [TestMethod]
    public void SendRoomInvitation_OfflineRecipient_LeavesInvitationsEmpty()
    {
        using var context = new InvitationTestContext();
        RoomInvitationResult sending = context.Rooms.SendRoomInvitation(
            new SendRoomInvitationCommand(context.Room.RoomId, 3), new LobbyParticipant(
            3, "Other"), 1);
        IReadOnlyList<RoomInvitationEntry> invitations = context.Rooms.ListRoomInvitations(3, null);

        Assert.IsEmpty(invitations);
    }

    [TestMethod]
    public void RespondRoomInvitation_ForeignRecipient_ReturnsPermissionDeniedAcceptanceStatus()
    {
        using var context = new InvitationTestContext();
        RoomInvitationEntry invitation = context.Send();
        RoomInvitationResult acceptance = context.Rooms.RespondRoomInvitation(
            new RespondRoomInvitationCommand(invitation.InvitationId, true),
                new LobbyParticipant(3, "Other"));
        RoomInvitationEntry current = context.Rooms.ListRoomInvitations(2, null).Single();

        Assert.AreEqual(RoomInvitationOperationStatus.PermissionDenied, acceptance.Status);
    }

    [TestMethod]
    public void RespondRoomInvitation_ForeignRecipient_PreservesExpectedCurrent()
    {
        using var context = new InvitationTestContext();
        RoomInvitationEntry invitation = context.Send();
        RoomInvitationResult acceptance = context.Rooms.RespondRoomInvitation(
            new RespondRoomInvitationCommand(invitation.InvitationId, true),
                new LobbyParticipant(3, "Other"));
        RoomInvitationEntry current = context.Rooms.ListRoomInvitations(2, null).Single();

        Assert.AreEqual(invitation, current);
    }

    [TestMethod]
    public void CancelRoomInvitation_Recipient_ReturnsPermissionDeniedCancellationStatus()
    {
        using var context = new InvitationTestContext();
        RoomInvitationEntry invitation = context.Send();
        RoomInvitationResult cancellation = context.Rooms.CancelRoomInvitation(
            invitation.InvitationId, 2);
        RoomInvitationEntry current = context.Rooms.ListRoomInvitations(2, null).Single();

        Assert.AreEqual(RoomInvitationOperationStatus.PermissionDenied, cancellation.Status);
    }

    [TestMethod]
    public void CancelRoomInvitation_Recipient_PreservesExpectedCurrent()
    {
        using var context = new InvitationTestContext();
        RoomInvitationEntry invitation = context.Send();
        RoomInvitationResult cancellation = context.Rooms.CancelRoomInvitation(
            invitation.InvitationId, 2);
        RoomInvitationEntry current = context.Rooms.ListRoomInvitations(2, null).Single();

        Assert.AreEqual(invitation, current);
    }

    [TestMethod]
    public void RemoveExpiredRoomsAndInvitations_ExpiredInvitation_ReturnsExpiredExpiredState()
    {
        using var context = new InvitationTestContext();
        context.Send();
        context.Guest.OutboundEvents.Reader.TryRead(out _);
        context.Time.Advance(invitationLifetime);
        context.Rooms.RemoveExpiredRoomsAndInvitations();
        context.Guest.OutboundEvents.Reader.TryRead(out var notification);
        RoomInvitationEntry expired = context.Rooms.ListRoomInvitations(2, null).Single();

        Assert.AreEqual(RoomInvitationStatus.Expired, expired.State);
    }

    [TestMethod]
    public void RemoveExpiredRoomsAndInvitations_ExpiredInvitation_ProvidesRoomInvitationsChanged()
    {
        using var context = new InvitationTestContext();
        context.Send();
        context.Guest.OutboundEvents.Reader.TryRead(out _);
        context.Time.Advance(invitationLifetime);
        context.Rooms.RemoveExpiredRoomsAndInvitations();
        context.Guest.OutboundEvents.Reader.TryRead(out var notification);
        RoomInvitationEntry expired = context.Rooms.ListRoomInvitations(2, null).Single();

        Assert.IsNotNull(notification?.RoomInvitationsChanged);
    }

    [TestMethod]
    public void RemoveExpiredRoomsAndInvitations_RetentionElapsed_ReleasesInvitation()
    {
        using var context = new InvitationTestContext();
        context.Send();
        context.Time.Advance(invitationLifetime);
        context.Rooms.RemoveExpiredRoomsAndInvitations();
        context.Time.Advance(invitationLifetime);
        context.Rooms.RemoveExpiredRoomsAndInvitations();
        IReadOnlyList<RoomInvitationEntry> invitations = context.Rooms.ListRoomInvitations(2, null);

        Assert.IsEmpty(invitations);
    }

    [TestMethod]
    [DataRow(3, RoomInvitationStatus.Pending)]
    [DataRow(60, RoomInvitationStatus.Expired)]
    public void SendRoomInvitation_EmailToOfflineFriend_ExpiresWithRoom(
        int elapsedMinutes, RoomInvitationStatus expectedState)
    {
        using var context = new InvitationTestContext();
        var command = new SendRoomInvitationCommand(context.Room.RoomId, 3)
        {
            SendByEmail = true
        };
        context.Rooms.SendRoomInvitation(command, new LobbyParticipant(3, "Friend"), 1);
        context.Time.Advance(TimeSpan.FromMinutes(elapsedMinutes));
        context.Rooms.RemoveExpiredRoomsAndInvitations();
        RoomInvitationEntry current = context.Rooms.ListRoomInvitations(3, null).Single();

        Assert.AreEqual(expectedState, current.State);
    }

    private static SessionConnectionLease Connect(SessionConnectionRegistry registry, int userId)
    {
        return registry.Register(new SessionConnectionInfo(userId, userId, "Player")
        {
            Friends = Array.Empty<FriendPresenceEntry>()
        }) ?? throw new InvalidOperationException("The test connection could not be registered.");
    }

    private static RoomInvitationEntry Send(RoomsService rooms, int roomId, int recipientId)
    {
        return rooms.SendRoomInvitation(new SendRoomInvitationCommand(roomId, recipientId),
            new LobbyParticipant(recipientId, "Recipient"), 1).Invitation
            ?? throw new InvalidOperationException("The test invitation could not be created.");
    }

    private sealed class InvitationTestContext : IDisposable
    {
        public InvitationTestContext()
        {
            Time = new ManualTimeProvider();
            Connections = new SessionConnectionRegistry();
            Guest = Connect(Connections, 2);
            Rooms = new RoomsService(Time, Connections, NullLogger<RoomsService>.Instance);
            Room = Rooms.CreatePrivateRoom(new LobbyParticipant(1, "Host"),
                new LobbyConfiguration(DefaultCaptureGoal, GameTimeSeconds, TurnTimeSeconds)).Room
                ?? throw new InvalidOperationException("The test room could not be created.");
        }

        public ManualTimeProvider Time { get; }

        public SessionConnectionRegistry Connections { get; }

        public SessionConnectionLease Guest { get; }

        public RoomsService Rooms { get; }

        public PrivateRoom Room { get; }

        public RoomInvitationEntry Send()
        {
            return RoomsServiceTests.Send(Rooms, Room.RoomId, 2);
        }

        public RoomInvitationResult Accept(RoomInvitationEntry invitation)
        {
            return Rooms.RespondRoomInvitation(
                new RespondRoomInvitationCommand(invitation.InvitationId, true),
                new LobbyParticipant(2, "Guest"));
        }

        public void Dispose()
        {
            Guest.Dispose();
            Connections.Dispose();
        }
    }
}
