using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Server.Tests.Features.Rooms.Support;
using AtariGo.Server.Tests.Features.Moderation.Support;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Tests.Features.Social.Transport;
using AtariGo.Contracts;
using AtariGo.Server.Data;

using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Rooms.Transport;

[TestClass]
[TestCategory("Integration")]
public sealed class RoomInvitationsGrpcServiceTests
{
    [TestMethod]
    public async Task RespondRoomInvitation_SuspendedRecipient_PreservesInvitationAndRoomAsync()
    {
        // Arrange
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CallOptions guest = Options("guest", timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session =
            new Session.SessionClient(channel).Connect(guest);
        await session.RequestStream.WriteAsync(new SessionClientEvent
        {
            ClientConnected = new ClientConnected()
        });
        await ReadSessionEventAsync(session.ResponseStream, timeout.Token);
        (long invitationId, RoomSnapshot room) = await CreateInvitationAsync(
            server, channel, timeout.Token);
        var sanctions = (AllowAllAccountSanctionService)server.Services
            .GetRequiredService<IAccountSanctionService>();
        sanctions.IsSuspended = true;
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);

        // Act
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(() => invitations
            .RespondRoomInvitationAsync(new RespondRoomInvitationRequest
            {
                InvitationId = invitationId, Accept = true
            }, guest).ResponseAsync);
        ListRoomInvitationsResponse pending = await invitations.ListRoomInvitationsAsync(
            new ListRoomInvitationsRequest(), guest);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        using AsyncServerStreamingCall<RoomSnapshot> watch = rooms.WatchRoom(
            new WatchRoomRequest { RoomId = room.RoomId }, Options("host", timeout.Token));
        RoomSnapshot observed = await ReadRoomSnapshotAsync(watch.ResponseStream, timeout.Token);

        // Assert
        Assert.AreEqual(GrpcFailureCodes.AccountSuspended,
            failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        Assert.AreEqual(RoomInvitationState.Pending, pending.Invitations.Single().State);
        Assert.AreEqual(room, observed);
    }

    [TestMethod]
    public async Task RespondRoomInvitation_SuspendedRecipient_CanRejectInvitationAsync()
    {
        // Arrange
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CallOptions guest = Options("guest", timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session =
            new Session.SessionClient(channel).Connect(guest);
        await session.RequestStream.WriteAsync(new SessionClientEvent
        {
            ClientConnected = new ClientConnected()
        });
        await ReadSessionEventAsync(session.ResponseStream, timeout.Token);
        (long invitationId, _) = await CreateInvitationAsync(server, channel, timeout.Token);
        var sanctions = (AllowAllAccountSanctionService)server.Services
            .GetRequiredService<IAccountSanctionService>();
        sanctions.IsSuspended = true;
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);

        // Act
        RespondRoomInvitationResponse response = await invitations.RespondRoomInvitationAsync(
            new RespondRoomInvitationRequest { InvitationId = invitationId, Accept = false },
            guest);

        // Assert
        Assert.AreEqual(RoomInvitationState.Rejected, response.Invitation.State);
    }

    private static async Task<(long InvitationId, RoomSnapshot Room)> CreateInvitationAsync(
        SocialGrpcTestHost server, GrpcChannel channel, CancellationToken cancellationToken)
    {
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        CallOptions host = Options("host", cancellationToken);
        CreatePrivateRoomResponse created = await new Contracts.Rooms.RoomsClient(channel)
            .CreatePrivateRoomAsync(CreateRoom(), host);
        SendRoomInvitationResponse sent = await new Contracts.RoomInvitations
            .RoomInvitationsClient(channel).SendRoomInvitationAsync(new SendRoomInvitationRequest
            {
                RoomId = created.Room.RoomId, RecipientUserId = 2
            }, host);
        return (sent.Invitation.InvitationId, created.Room);
    }

    [TestMethod]
    public async Task
        RespondRoomInvitation_UpdatedRoom_AcceptsLatestConfigurationAndNotifiesHostAsync()
    {
        // Arrange
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CallOptions host = Options("host", timeout.Token);
        CallOptions guest = Options("guest", timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session =
            new Session.SessionClient(channel).Connect(guest);
        await session.RequestStream.WriteAsync(new SessionClientEvent
        {
            ClientConnected = new ClientConnected()
        });
        await ReadSessionEventAsync(session.ResponseStream, timeout.Token);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);

        SendRoomInvitationResponse sent = await invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest
            {
                RoomId = created.Room.RoomId,
                RecipientUserId = 2
            }, host);
        await ReadSessionEventAsync(session.ResponseStream, timeout.Token);
        UpdateRoomConfigurationResponse updated = await rooms.UpdateRoomConfigurationAsync(
            new UpdateRoomConfigurationRequest
            {
                RoomId = created.Room.RoomId,
                ExpectedVersion = created.Room.Version,
                Configuration = new RoomConfiguration
                {
                    CaptureGoal = 3,
                    GameTimeSeconds = 600,
                    TurnTimeSeconds = 30
                }
            }, host);
        using AsyncServerStreamingCall<RoomSnapshot> watch = rooms.WatchRoom(
            new WatchRoomRequest { RoomId = created.Room.RoomId }, host);
        await ReadRoomSnapshotAsync(watch.ResponseStream, timeout.Token);

        // Act
        RespondRoomInvitationResponse accepted = await invitations.RespondRoomInvitationAsync(
            new RespondRoomInvitationRequest
            {
                InvitationId = sent.Invitation.InvitationId, Accept = true
            }, guest);
        RoomSnapshot observed = await ReadRoomSnapshotAsync(watch.ResponseStream, timeout.Token);

        // Assert
        Assert.AreEqual(RoomInvitationState.Accepted, accepted.Invitation.State);
        Assert.AreEqual(updated.Room.Configuration, accepted.Room.Configuration);
        Assert.AreEqual(accepted.Room, observed);
    }

    [TestMethod]
    public async Task RespondRoomInvitation_FriendshipRemoved_RejectsAndPreservesRoomAsync()
    {
        // Arrange
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CallOptions host = Options("host", timeout.Token);
        CallOptions guest = Options("guest", timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session =
            new Session.SessionClient(channel).Connect(guest);
        await session.RequestStream.WriteAsync(new SessionClientEvent
        {
            ClientConnected = new ClientConnected()
        });
        await session.ResponseStream.MoveNext(timeout.Token);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        SendRoomInvitationResponse sent = await invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest
            {
                RoomId = created.Room.RoomId,
                RecipientUserId = 2
            }, host);
        await database.Database.ExecuteSqlRawAsync("DELETE FROM Friendships;");

        // Act
        RpcException? failure = null;
        try
        {
            await invitations.RespondRoomInvitationAsync(new RespondRoomInvitationRequest
            {
                InvitationId = sent.Invitation.InvitationId, Accept = true
            }, guest);
        }
        catch (RpcException exception)
        {
            failure = exception;
        }
        using AsyncServerStreamingCall<RoomSnapshot> watch = rooms.WatchRoom(
            new WatchRoomRequest { RoomId = created.Room.RoomId }, host);
        RoomSnapshot observed = await ReadRoomSnapshotAsync(watch.ResponseStream, timeout.Token);

        // Assert
        Assert.AreEqual(StatusCode.PermissionDenied, failure?.StatusCode);
        Assert.AreEqual("NotFriends", failure?.Status.Detail);
        Assert.AreEqual(created.Room, observed);
    }

    [TestMethod]
    [DataRow("unknown", StatusCode.Unauthenticated)]
    [DataRow("other", StatusCode.PermissionDenied)]
    public async Task SendRoomInvitation_InvalidIdentityOrFriendship_RejectsAsync(
        string token, StatusCode expected)
    {
        // Arrange
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        // Act
        Task<SendRoomInvitationResponse> sending = invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest { RoomId = 1, RecipientUserId = 2 },
            Options(token, timeout.Token)).ResponseAsync;

        // Assert
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(() => sending);
        Assert.AreEqual(expected, failure.StatusCode);
    }

    [TestMethod]
    public async Task CancelRoomInvitation_Host_ShowsUnavailableAfterReconnectAsync()
    {
        // Arrange
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CallOptions host = Options("host", timeout.Token);
        CallOptions guest = Options("guest", timeout.Token);
        var sessions = new Session.SessionClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session =
            sessions.Connect(guest);
        await session.RequestStream.WriteAsync(new SessionClientEvent
        {
            ClientConnected = new ClientConnected()
        });
        await session.ResponseStream.MoveNext(timeout.Token);
        CreatePrivateRoomResponse room = await new Contracts.Rooms.RoomsClient(channel)
            .CreatePrivateRoomAsync(CreateRoom(), host);
        SendRoomInvitationResponse sent = await invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest { RoomId = room.Room.RoomId, RecipientUserId = 2 }, host);

        // Act
        CancelRoomInvitationResponse cancelled = await invitations.CancelRoomInvitationAsync(
            new CancelRoomInvitationRequest { InvitationId = sent.Invitation.InvitationId }, host);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnect =
            sessions.Connect(guest);
        await reconnect.RequestStream.WriteAsync(new SessionClientEvent
        {
            ClientConnected = new ClientConnected()
        });
        await reconnect.ResponseStream.MoveNext(timeout.Token);
        ListRoomInvitationsResponse received = await invitations.ListRoomInvitationsAsync(
            new ListRoomInvitationsRequest(), guest);

        // Assert
        Assert.AreEqual(RoomInvitationState.Unavailable, cancelled.Invitation.State);
        Assert.AreEqual(cancelled.Invitation, received.Invitations.Single());
    }

    [TestMethod]
    public async Task SendRoomInvitation_OfflineFriend_ReturnsEmailAcceptedSentDeliveryStatusAsync()
    {
        var sender = new RecordingRoomInvitationEmailSender();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        SendRoomInvitationResponse sent = await invitations.SendRoomInvitationAsync(
            EmailRequest(created.Room.RoomId),
            host);
        string code = sender.Messages.Single().Body;
        JoinRoomResponse joined = await rooms.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            Options("guest", CancellationToken.None));

        Assert.AreEqual(RoomInvitationDeliveryStatus.EmailAccepted, sent.DeliveryStatus);
    }

    [TestMethod]
    public async Task SendRoomInvitation_OfflineFriend_IncludesJoinedRoomInvitationCodeInCodeAsync()
    {
        var sender = new RecordingRoomInvitationEmailSender();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        SendRoomInvitationResponse sent = await invitations.SendRoomInvitationAsync(
            EmailRequest(created.Room.RoomId),
            host);
        string code = sender.Messages.Single().Body;
        JoinRoomResponse joined = await rooms.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            Options("guest", CancellationToken.None));

        Assert.Contains(joined.Room.InvitationCode, code);
    }

    [TestMethod]
    public async Task
    SendRoomInvitation_RepeatedEmail_ReturnsRateLimitedRepeatedDeliveryStatusAsync()
    {
        var sender = new RecordingRoomInvitationEmailSender();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse room = await new Contracts.Rooms.RoomsClient(
            channel).CreatePrivateRoomAsync(
            CreateRoom(),
            host);
        await invitations.SendRoomInvitationAsync(EmailRequest(room.Room.RoomId), host);
        SendRoomInvitationResponse repeated = await invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            host);

        Assert.AreEqual(RoomInvitationDeliveryStatus.RateLimited, repeated.DeliveryStatus);
    }

    [TestMethod]
    public async Task SendRoomInvitation_RepeatedEmail_IsGreaterThanRepeatedRetryAfterSecondsAsync()
    {
        var sender = new RecordingRoomInvitationEmailSender();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse room = await new Contracts.Rooms.RoomsClient(
            channel).CreatePrivateRoomAsync(
            CreateRoom(),
            host);
        await invitations.SendRoomInvitationAsync(EmailRequest(room.Room.RoomId), host);
        SendRoomInvitationResponse repeated = await invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            host);

        Assert.IsGreaterThan(0, repeated.RetryAfterSeconds);
    }

    [TestMethod]
    public async Task SendRoomInvitation_RepeatedEmail_KeepsExpectedSenderMessagesCountAsync()
    {
        var sender = new RecordingRoomInvitationEmailSender();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse room = await new Contracts.Rooms.RoomsClient(
            channel).CreatePrivateRoomAsync(
            CreateRoom(),
            host);
        await invitations.SendRoomInvitationAsync(EmailRequest(room.Room.RoomId), host);
        SendRoomInvitationResponse repeated = await invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            host);

        Assert.HasCount(1, sender.Messages);
    }

    [TestMethod]
    public async Task
    SendRoomInvitation_EmailUnconfigured_ReturnsEmailUnavailableResponseDeliveryStatusAsync()
    {
        var sender = new RecordingRoomInvitationEmailSender
        {
            IsConfigured = false
        };
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse room = await new Contracts.Rooms.RoomsClient(
            channel).CreatePrivateRoomAsync(
            CreateRoom(),
            host);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        SendRoomInvitationResponse response = await invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            host);

        Assert.AreEqual(RoomInvitationDeliveryStatus.EmailUnavailable, response.DeliveryStatus);
    }

    [TestMethod]
    public async Task SendRoomInvitation_EmailUnconfigured_LeavesSenderMessagesEmptyAsync()
    {
        var sender = new RecordingRoomInvitationEmailSender
        {
            IsConfigured = false
        };
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse room = await new Contracts.Rooms.RoomsClient(
            channel).CreatePrivateRoomAsync(
            CreateRoom(),
            host);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        SendRoomInvitationResponse response = await invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            host);

        Assert.IsEmpty(sender.Messages);
    }

    [TestMethod]
    public async Task SendRoomInvitation_EmailDeliveryFails_DoesNotReplayUnconfirmedEmailAsync()
    {
        // Arrange
        var sender = new RecordingRoomInvitationEmailSender { FailDelivery = true };
        await using SocialGrpcTestHost server =
            await SocialGrpcTestHost.StartAsync(emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse room = await new Contracts.Rooms.RoomsClient(channel)
            .CreatePrivateRoomAsync(CreateRoom(), host);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);

        // Act
        SendRoomInvitationResponse response = await invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId), host);
        SendRoomInvitationResponse repeated = await invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId), host);

        // Assert
        Assert.AreEqual(RoomInvitationDeliveryStatus.EmailUnconfirmed, response.DeliveryStatus);
        Assert.AreEqual(RoomInvitationDeliveryStatus.RateLimited, repeated.DeliveryStatus);
        Assert.HasCount(1, sender.Messages);
    }

    [TestMethod]
    public async Task SendRoomInvitation_EmailPending_DoesNotBlockRoomClosureAsync()
    {
        // Arrange
        var completion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var sender = new RecordingRoomInvitationEmailSender
        {
            Started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously),
            Completion = completion.Task
        };
        await using SocialGrpcTestHost server =
            await SocialGrpcTestHost.StartAsync(emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse room = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);

        // Act
        Task<SendRoomInvitationResponse> pending = invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId), host).ResponseAsync;
        await sender.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        LeaveRoomResponse left;
        try
        {
            left = await rooms.LeaveRoomAsync(new LeaveRoomRequest { RoomId = room.Room.RoomId },
                host).ResponseAsync.WaitAsync(TimeSpan.FromSeconds(2));
        }
        finally
        {
            completion.TrySetResult();
        }
        await pending;
        ListRoomInvitationsResponse listed = await invitations.ListRoomInvitationsAsync(
            new ListRoomInvitationsRequest(), Options("guest", CancellationToken.None));

        // Assert
        Assert.AreEqual(RoomState.Closed, left.UpdatedRoom.State);
        Assert.AreEqual(RoomInvitationState.Unavailable, listed.Invitations.Single().State);
    }

    [TestMethod]
    public async Task SendRoomInvitation_NonHost_ThrowsRpcExceptionAsync()
    {
        var sender = new RecordingRoomInvitationEmailSender();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse room = await new Contracts.Rooms.RoomsClient(
            channel).CreatePrivateRoomAsync(
            CreateRoom(),
            host);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        Task<SendRoomInvitationResponse> sending = invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            Options("other", CancellationToken.None)).ResponseAsync;

        await Assert.ThrowsExactlyAsync<RpcException>(() => sending);
    }

    [TestMethod]
    public async Task SendRoomInvitation_NonHost_ReturnsPermissionDeniedFailureStatusCodeAsync()
    {
        var sender = new RecordingRoomInvitationEmailSender();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse room = await new Contracts.Rooms.RoomsClient(
            channel).CreatePrivateRoomAsync(
            CreateRoom(),
            host);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        Task<SendRoomInvitationResponse> sending = invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            Options("other", CancellationToken.None)).ResponseAsync;
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => sending);

        Assert.AreEqual(StatusCode.PermissionDenied, failure?.StatusCode);
    }

    [TestMethod]
    public async Task SendRoomInvitation_NonHost_LeavesSenderMessagesEmptyAsync()
    {
        var sender = new RecordingRoomInvitationEmailSender();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse room = await new Contracts.Rooms.RoomsClient(
            channel).CreatePrivateRoomAsync(
            CreateRoom(),
            host);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        Task<SendRoomInvitationResponse> sending = invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            Options("other", CancellationToken.None)).ResponseAsync;
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => sending);

        Assert.IsEmpty(sender.Messages);
    }

    [TestMethod]
    public async Task SendRoomInvitation_ClosedRoom_ThrowsRpcExceptionAsync()
    {
        var sender = new RecordingRoomInvitationEmailSender();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse room = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        await rooms.LeaveRoomAsync(new LeaveRoomRequest { RoomId = room.Room.RoomId }, host);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        Task<SendRoomInvitationResponse> sending = invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            host).ResponseAsync;

        await Assert.ThrowsExactlyAsync<RpcException>(() => sending);
    }

    [TestMethod]
    public async Task
    SendRoomInvitation_ClosedRoom_ReturnsFailedPreconditionFailureStatusCodeAsync()
    {
        var sender = new RecordingRoomInvitationEmailSender();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse room = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        await rooms.LeaveRoomAsync(new LeaveRoomRequest { RoomId = room.Room.RoomId }, host);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        Task<SendRoomInvitationResponse> sending = invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            host).ResponseAsync;
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => sending);

        Assert.AreEqual(StatusCode.FailedPrecondition, failure?.StatusCode);
    }

    [TestMethod]
    public async Task SendRoomInvitation_ClosedRoom_LeavesSenderMessagesEmptyAsync()
    {
        var sender = new RecordingRoomInvitationEmailSender();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse room = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        await rooms.LeaveRoomAsync(new LeaveRoomRequest { RoomId = room.Room.RoomId }, host);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        Task<SendRoomInvitationResponse> sending = invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            host).ResponseAsync;
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => sending);

        Assert.IsEmpty(sender.Messages);
    }

    [TestMethod]
    public async Task SendRoomInvitation_ConnectedFriend_ReceivesPresenceNotificationAsync()
    {
        // Arrange
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CallOptions host = Options("host", timeout.Token);
        CallOptions guest = Options("guest", timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session =
            new Session.SessionClient(channel).Connect(guest);
        await session.RequestStream.WriteAsync(new SessionClientEvent
        {
            ClientConnected = new ClientConnected()
        });
        await ReadSessionEventAsync(session.ResponseStream, timeout.Token);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);

        // Act
        await invitations.SendRoomInvitationAsync(new SendRoomInvitationRequest
        {
            RoomId = created.Room.RoomId, RecipientUserId = 2
        }, host);
        SessionServerEvent notification = await ReadSessionEventAsync(
            session.ResponseStream, timeout.Token);

        // Assert
        Assert.IsNotNull(notification.RoomInvitationsChanged);
    }

    [TestMethod]
    public async Task ListRoomInvitations_UnrelatedPlayer_CannotSeeInvitationAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CallOptions host = Options("host", timeout.Token);
        CallOptions guest = Options("guest", timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session =
            new Session.SessionClient(
            channel).Connect(guest);
        await session.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await ReadSessionEventAsync(session.ResponseStream, timeout.Token);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        await invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest { RoomId = created.Room.RoomId, RecipientUserId = 2 },
            host);
        ListRoomInvitationsResponse listed = await invitations.ListRoomInvitationsAsync(
            new ListRoomInvitationsRequest(),
            Options("other", timeout.Token));

        Assert.IsEmpty(listed.Invitations);
    }

    private static async Task<RoomSnapshot> ReadRoomSnapshotAsync(
        IAsyncStreamReader<RoomSnapshot> stream, CancellationToken cancellationToken)
    {
        if (!await stream.MoveNext(cancellationToken))
        {
            throw new InvalidOperationException("The room stream ended before its next snapshot.");
        }
        return stream.Current;
    }

    private static async Task<SessionServerEvent> ReadSessionEventAsync(
        IAsyncStreamReader<SessionServerEvent> stream, CancellationToken cancellationToken)
    {
        if (!await stream.MoveNext(cancellationToken))
        {
            throw new InvalidOperationException("The test session ended before its next event.");
        }
        return stream.Current;
    }

    private static SendRoomInvitationRequest EmailRequest(int roomId)
    {
        return new SendRoomInvitationRequest
        {
            RoomId = roomId,
            RecipientUserId = 2,
            DeliveryChannel = RoomInvitationDeliveryChannel.Email,
            CultureName = "es-MX"
        };
    }

    private static Task AddFriendshipAsync(AtariGoDbContext database)
    {
        return database.Database.ExecuteSqlRawAsync(
            "INSERT INTO Friendships VALUES (1, 2, '2026-01-01');");
    }

    private static CreatePrivateRoomRequest CreateRoom()
    {
        return new CreatePrivateRoomRequest
        {
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 1,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        };
    }

    private static CallOptions Options(string token, CancellationToken cancellationToken)
    {
        return new CallOptions(new Metadata { { "authorization", $"Bearer {token}" } },
            deadline: DateTime.UtcNow.AddSeconds(10), cancellationToken: cancellationToken);
    }
}
