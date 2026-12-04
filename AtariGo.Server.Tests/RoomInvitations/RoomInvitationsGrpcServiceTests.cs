using Microsoft.EntityFrameworkCore;
using Grpc.Core;
using Grpc.Net.Client;
using AtariGo.Contracts;
using AtariGo.Server.Data;
using AtariGo.Server.Tests.Friends;

namespace AtariGo.Server.Tests.RoomInvitations;
[TestClass]
[TestCategory("Integration")]
public sealed class RoomInvitationsGrpcServiceTests
{
    [TestMethod]
    [DataRow("AcceptsResponseStreamMoveNextTimeoutToken")]
    [DataRow("AcceptsReceivedHostReceived")]
    public async Task InvitationFlow_TwoClients_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CallOptions host = Options("host", timeout.Token);
        CallOptions guest = Options("guest", timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session = new Session.SessionClient(
            channel).Connect(guest);
        await session.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        observations["AcceptsResponseStreamMoveNextTimeoutToken"] = await session.ResponseStream.MoveNext(
            timeout.Token);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        SendRoomInvitationResponse sent = await invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest { RoomId = created.Room.RoomId, RecipientUserId = 2 },
            host);
        bool received = await session.ResponseStream.MoveNext(timeout.Token);
        UpdateRoomConfigurationResponse updated = await rooms.UpdateRoomConfigurationAsync(
            new UpdateRoomConfigurationRequest {
                RoomId = created.Room.RoomId,
                ExpectedVersion = created.Room.Version,
                Configuration = new RoomConfiguration {
                    CaptureGoal = 3,
                    GameTimeSeconds = 600,
                    TurnTimeSeconds = 30 } },
            host);
        RespondRoomInvitationResponse accepted = await invitations.RespondRoomInvitationAsync(
            new RespondRoomInvitationRequest {
                InvitationId = sent.Invitation.InvitationId,
                Accept = true },
            guest);
        using AsyncServerStreamingCall<RoomSnapshot> watch = rooms.WatchRoom(
            new WatchRoomRequest { RoomId = created.Room.RoomId },
            host);
        bool hostReceived = await watch.ResponseStream.MoveNext(timeout.Token);
        observations["AcceptsReceivedHostReceived"] = received && hostReceived;
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task
        InvitationFlow_TwoClients_HasSessionResponseStreamCurrentRoomInvitationsChangedAsync()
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
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session = new Session.SessionClient(
            channel).Connect(guest);
        await session.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        _ = await session.ResponseStream.MoveNext(timeout.Token);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        SendRoomInvitationResponse sent = await invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest { RoomId = created.Room.RoomId, RecipientUserId = 2 },
            host);
        bool received = await session.ResponseStream.MoveNext(timeout.Token);
        UpdateRoomConfigurationResponse updated = await rooms.UpdateRoomConfigurationAsync(
            new UpdateRoomConfigurationRequest {
                RoomId = created.Room.RoomId,
                ExpectedVersion = created.Room.Version,
                Configuration = new RoomConfiguration {
                    CaptureGoal = 3,
                    GameTimeSeconds = 600,
                    TurnTimeSeconds = 30 } },
            host);
        RespondRoomInvitationResponse accepted = await invitations.RespondRoomInvitationAsync(
            new RespondRoomInvitationRequest {
                InvitationId = sent.Invitation.InvitationId,
                Accept = true },
            guest);
        using AsyncServerStreamingCall<RoomSnapshot> watch = rooms.WatchRoom(
            new WatchRoomRequest { RoomId = created.Room.RoomId },
            host);
        bool hostReceived = await watch.ResponseStream.MoveNext(timeout.Token);
        Assert.IsNotNull(session.ResponseStream.Current.RoomInvitationsChanged);
    }


    [TestMethod]
    [DataRow("MatchesAcceptedInvitationState")]
    [DataRow("MatchesWatchResponseStreamCurrent")]
    [DataRow("MatchesAcceptedRoomConfigurationCaptureGoal")]
    [DataRow("MatchesAcceptedRoomVersion")]
    public async Task InvitationFlow_TwoClients_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CallOptions host = Options("host", timeout.Token);
        CallOptions guest = Options("guest", timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session = new Session.SessionClient(
            channel).Connect(guest);
        await session.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        _ = await session.ResponseStream.MoveNext(timeout.Token);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        SendRoomInvitationResponse sent = await invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest { RoomId = created.Room.RoomId, RecipientUserId = 2 },
            host);
        bool received = await session.ResponseStream.MoveNext(timeout.Token);
        UpdateRoomConfigurationResponse updated = await rooms.UpdateRoomConfigurationAsync(
            new UpdateRoomConfigurationRequest {
                RoomId = created.Room.RoomId,
                ExpectedVersion = created.Room.Version,
                Configuration = new RoomConfiguration {
                    CaptureGoal = 3,
                    GameTimeSeconds = 600,
                    TurnTimeSeconds = 30 } },
            host);
        RespondRoomInvitationResponse accepted = await invitations.RespondRoomInvitationAsync(
            new RespondRoomInvitationRequest {
                InvitationId = sent.Invitation.InvitationId,
                Accept = true },
            guest);
        using AsyncServerStreamingCall<RoomSnapshot> watch = rooms.WatchRoom(
            new WatchRoomRequest { RoomId = created.Room.RoomId },
            host);
        bool hostReceived = await watch.ResponseStream.MoveNext(timeout.Token);
        observations["MatchesAcceptedInvitationState"] = (
            (object? )(RoomInvitationState.Accepted),
            (object? )(accepted.Invitation.State));
        observations["MatchesWatchResponseStreamCurrent"] = (
            (object? )(accepted.Room),
            (object? )(watch.ResponseStream.Current));
        observations["MatchesAcceptedRoomConfigurationCaptureGoal"] = (
            (object? )(3),
            (object? )(accepted.Room.Configuration.CaptureGoal));
        observations["MatchesAcceptedRoomVersion"] = (
            (object? )(updated.Room.Version + 1),
            (object? )(accepted.Room.Version));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task InvitationFlow_TwoClients_HasCountAsync()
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
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session = new Session.SessionClient(
            channel).Connect(guest);
        await session.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        _ = await session.ResponseStream.MoveNext(timeout.Token);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        SendRoomInvitationResponse sent = await invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest { RoomId = created.Room.RoomId, RecipientUserId = 2 },
            host);
        bool received = await session.ResponseStream.MoveNext(timeout.Token);
        UpdateRoomConfigurationResponse updated = await rooms.UpdateRoomConfigurationAsync(
            new UpdateRoomConfigurationRequest {
                RoomId = created.Room.RoomId,
                ExpectedVersion = created.Room.Version,
                Configuration = new RoomConfiguration {
                    CaptureGoal = 3,
                    GameTimeSeconds = 600,
                    TurnTimeSeconds = 30 } },
            host);
        RespondRoomInvitationResponse accepted = await invitations.RespondRoomInvitationAsync(
            new RespondRoomInvitationRequest {
                InvitationId = sent.Invitation.InvitationId,
                Accept = true },
            guest);
        using AsyncServerStreamingCall<RoomSnapshot> watch = rooms.WatchRoom(
            new WatchRoomRequest { RoomId = created.Room.RoomId },
            host);
        bool hostReceived = await watch.ResponseStream.MoveNext(timeout.Token);
        Assert.HasCount(2, accepted.Room.Participants);
    }


    [TestMethod]
    public async Task
        RespondRoomInvitation_FriendshipRemoved_ThrowsExactlyAsyncInvitationInvitationIdAcceptGuestAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CallOptions host = Options("host", timeout.Token);
        CallOptions guest = Options("guest", timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session = new Session.SessionClient(
            channel).Connect(guest);
        await session.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await session.ResponseStream.MoveNext(timeout.Token);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        SendRoomInvitationResponse sent = await invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest { RoomId = created.Room.RoomId, RecipientUserId = 2 },
            host);
        await database.Database.ExecuteSqlRawAsync("DELETE FROM Friendships;");
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(
            async () => await invitations.RespondRoomInvitationAsync(
                new RespondRoomInvitationRequest {
                    InvitationId = sent.Invitation.InvitationId,
                    Accept = true },
                guest));
        using AsyncServerStreamingCall<RoomSnapshot> watch = rooms.WatchRoom(
            new WatchRoomRequest { RoomId = created.Room.RoomId },
            host);
        await watch.ResponseStream.MoveNext(timeout.Token);
    }


    [TestMethod]
    [DataRow("MatchesFailureStatusCode")]
    [DataRow("MatchesFailureStatusDetail")]
    public async Task RespondRoomInvitation_FriendshipRemoved_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CallOptions host = Options("host", timeout.Token);
        CallOptions guest = Options("guest", timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session = new Session.SessionClient(
            channel).Connect(guest);
        await session.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await session.ResponseStream.MoveNext(timeout.Token);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        SendRoomInvitationResponse sent = await invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest { RoomId = created.Room.RoomId, RecipientUserId = 2 },
            host);
        await database.Database.ExecuteSqlRawAsync("DELETE FROM Friendships;");
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            async () => await invitations.RespondRoomInvitationAsync(
                new RespondRoomInvitationRequest {
                    InvitationId = sent.Invitation.InvitationId,
                    Accept = true },
                guest));
        using AsyncServerStreamingCall<RoomSnapshot> watch = rooms.WatchRoom(
            new WatchRoomRequest { RoomId = created.Room.RoomId },
            host);
        await watch.ResponseStream.MoveNext(timeout.Token);
        observations["MatchesFailureStatusCode"] = (
            (object? )(StatusCode.PermissionDenied),
            (object? )(failure.StatusCode));
        observations["MatchesFailureStatusDetail"] = (
            (object? )("NotFriends"),
            (object? )(failure.Status.Detail));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task RespondRoomInvitation_FriendshipRemoved_HasCountAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CallOptions host = Options("host", timeout.Token);
        CallOptions guest = Options("guest", timeout.Token);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session = new Session.SessionClient(
            channel).Connect(guest);
        await session.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await session.ResponseStream.MoveNext(timeout.Token);
        CreatePrivateRoomResponse created = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        SendRoomInvitationResponse sent = await invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest { RoomId = created.Room.RoomId, RecipientUserId = 2 },
            host);
        await database.Database.ExecuteSqlRawAsync("DELETE FROM Friendships;");
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            async () => await invitations.RespondRoomInvitationAsync(
                new RespondRoomInvitationRequest {
                    InvitationId = sent.Invitation.InvitationId,
                    Accept = true },
                guest));
        using AsyncServerStreamingCall<RoomSnapshot> watch = rooms.WatchRoom(
            new WatchRoomRequest { RoomId = created.Room.RoomId },
            host);
        await watch.ResponseStream.MoveNext(timeout.Token);
        Assert.HasCount(1, watch.ResponseStream.Current.Participants);
    }


    [TestMethod]
    [DataRow("unknown", StatusCode.Unauthenticated)]
    [DataRow("other", StatusCode.PermissionDenied)]
    public async Task
        SendRoomInvitation_InvalidIdentityOrFriendship_ThrowsExactlyAsyncOptionsTokenTimeoutTokenAsync(
        string token,
        StatusCode expected)
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(
            async () => await invitations.SendRoomInvitationAsync(
                new SendRoomInvitationRequest { RoomId = 1, RecipientUserId = 2 },
                Options(token, timeout.Token)));
    }


    [TestMethod]
    [DataRow("unknown", StatusCode.Unauthenticated)]
    [DataRow("other", StatusCode.PermissionDenied)]
    public async Task SendRoomInvitation_InvalidIdentityOrFriendship_MatchesFailureStatusCodeAsync(
        string token,
        StatusCode expected)
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            async () => await invitations.SendRoomInvitationAsync(
                new SendRoomInvitationRequest { RoomId = 1, RecipientUserId = 2 },
                Options(token, timeout.Token)));
        Assert.AreEqual(expected, failure.StatusCode);
    }


    [TestMethod]
    [DataRow("MatchesCancelledInvitationState")]
    [DataRow("MatchesReceivedInvitationsSingle")]
    public async Task CancelRoomInvitation_Host_MatchesExpectedValuesAsync(string observationName)
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CallOptions host = Options("host", timeout.Token);
        CallOptions guest = Options("guest", timeout.Token);
        var sessions = new Session.SessionClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session = sessions.Connect(
            guest);
        await session.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await session.ResponseStream.MoveNext(timeout.Token);
        CreatePrivateRoomResponse room = await new Contracts.Rooms.RoomsClient(
            channel).CreatePrivateRoomAsync(
            CreateRoom(),
            host);
        SendRoomInvitationResponse sent = await invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest { RoomId = room.Room.RoomId, RecipientUserId = 2 },
            host);
        CancelRoomInvitationResponse cancelled = await invitations.CancelRoomInvitationAsync(
            new CancelRoomInvitationRequest { InvitationId = sent.Invitation.InvitationId },
            host);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnect = sessions.Connect(
            guest);
        await reconnect.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await reconnect.ResponseStream.MoveNext(timeout.Token);
        ListRoomInvitationsResponse received = await invitations.ListRoomInvitationsAsync(
            new ListRoomInvitationsRequest(),
            guest);
        ListRoomInvitationsResponse hidden = await invitations.ListRoomInvitationsAsync(
            new ListRoomInvitationsRequest(),
            Options("other", timeout.Token));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesCancelledInvitationState" => (
                (object? )(RoomInvitationState.Cancelled),
                (object? )(cancelled.Invitation.State)),
            "MatchesReceivedInvitationsSingle" => (
                (object? )(cancelled.Invitation),
                (object? )(received.Invitations.Single())),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task CancelRoomInvitation_Host_HasCountAsync()
    {
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync();
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        CallOptions host = Options("host", timeout.Token);
        CallOptions guest = Options("guest", timeout.Token);
        var sessions = new Session.SessionClient(channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> session = sessions.Connect(
            guest);
        await session.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await session.ResponseStream.MoveNext(timeout.Token);
        CreatePrivateRoomResponse room = await new Contracts.Rooms.RoomsClient(
            channel).CreatePrivateRoomAsync(
            CreateRoom(),
            host);
        SendRoomInvitationResponse sent = await invitations.SendRoomInvitationAsync(
            new SendRoomInvitationRequest { RoomId = room.Room.RoomId, RecipientUserId = 2 },
            host);
        CancelRoomInvitationResponse cancelled = await invitations.CancelRoomInvitationAsync(
            new CancelRoomInvitationRequest { InvitationId = sent.Invitation.InvitationId },
            host);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> reconnect = sessions.Connect(
            guest);
        await reconnect.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await reconnect.ResponseStream.MoveNext(timeout.Token);
        ListRoomInvitationsResponse received = await invitations.ListRoomInvitationsAsync(
            new ListRoomInvitationsRequest(),
            guest);
        ListRoomInvitationsResponse hidden = await invitations.ListRoomInvitationsAsync(
            new ListRoomInvitationsRequest(),
            Options("other", timeout.Token));
        Assert.HasCount(0, hidden.Invitations);
    }


    [TestMethod]
    [DataRow("MatchesSentDeliveryStatus")]
    [DataRow("MatchesRepeatedDeliveryStatus")]
    [DataRow("MatchesSenderMessagesRecipient")]
    public async Task SendRoomInvitation_OfflineFriend_MatchesExpectedValuesAsync(
        string observationName)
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
        SendRoomInvitationResponse repeated = await invitations.SendRoomInvitationAsync(
            EmailRequest(created.Room.RoomId),
            host);
        JoinRoomResponse joined = await rooms.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            Options("guest", CancellationToken.None));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesSentDeliveryStatus" => (
                (object? )(RoomInvitationDeliveryStatus.EmailAccepted),
                (object? )(sent.DeliveryStatus)),
            "MatchesRepeatedDeliveryStatus" => (
                (object? )(RoomInvitationDeliveryStatus.RateLimited),
                (object? )(repeated.DeliveryStatus)),
            "MatchesSenderMessagesRecipient" => (
                (object? )("player@example.test"),
                (object? )(sender.Messages[0].Recipient)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SendRoomInvitation_OfflineFriend_AcceptsRepeatedRetryAfterSecondsAsync()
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
        SendRoomInvitationResponse repeated = await invitations.SendRoomInvitationAsync(
            EmailRequest(created.Room.RoomId),
            host);
        JoinRoomResponse joined = await rooms.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            Options("guest", CancellationToken.None));
        Assert.IsTrue(repeated.RetryAfterSeconds > 0);
    }


    [TestMethod]
    public async Task SendRoomInvitation_OfflineFriend_HasCountAsync()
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
        SendRoomInvitationResponse repeated = await invitations.SendRoomInvitationAsync(
            EmailRequest(created.Room.RoomId),
            host);
        JoinRoomResponse joined = await rooms.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            Options("guest", CancellationToken.None));
        Assert.HasCount(1, sender.Messages);
    }


    [TestMethod]
    [DataRow("ContainsSenderMessagesBody")]
    [DataRow("ContainsSenderMessagesBody2")]
    [DataRow("ContainsSenderMessagesBody3")]
    public async Task SendRoomInvitation_OfflineFriend_ContainsExpectedValuesAsync(
        string observationName)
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
        SendRoomInvitationResponse repeated = await invitations.SendRoomInvitationAsync(
            EmailRequest(created.Room.RoomId),
            host);
        JoinRoomResponse joined = await rooms.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            Options("guest", CancellationToken.None));
        (string? actualObservation, string? expectedObservation) = observationName switch
        {
            "ContainsSenderMessagesBody" => (sender.Messages[0].Body, created.Room.InvitationCode),
            "ContainsSenderMessagesBody2" => (sender.Messages[0].Body, "Host"),
            "ContainsSenderMessagesBody3" => (sender.Messages[0].Body, "Código de sala"),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        StringAssert.Contains(actualObservation, expectedObservation);
    }


    [TestMethod]
    public async Task SendRoomInvitation_OfflineFriend_HasCount5Async()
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
        SendRoomInvitationResponse repeated = await invitations.SendRoomInvitationAsync(
            EmailRequest(created.Room.RoomId),
            host);
        JoinRoomResponse joined = await rooms.JoinRoomAsync(
            new JoinRoomRequest { InvitationCode = created.Room.InvitationCode },
            Options("guest", CancellationToken.None));
        Assert.HasCount(2, joined.Room.Participants);
    }


    [TestMethod]
    [DataRow(false, true, RoomInvitationDeliveryStatus.EmailUnavailable)]
    [DataRow(true, true, RoomInvitationDeliveryStatus.EmailUnconfirmed)]
    public async Task SendRoomInvitation_EmailFailure_MatchesResponseDeliveryStatusAsync(
        bool configured,
        bool failDelivery,
        RoomInvitationDeliveryStatus expected)
    {
        var sender = new RecordingRoomInvitationEmailSender
        {
            IsConfigured = configured,
            FailDelivery = failDelivery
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
        SendRoomInvitationResponse repeated = await invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            host);
        (object? expectedObservation, object? actualObservation) = (
            (object? )(expected),
            (object? )(response.DeliveryStatus));
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(false, true, RoomInvitationDeliveryStatus.EmailUnavailable)]
    [DataRow(true, true, RoomInvitationDeliveryStatus.EmailUnconfirmed)]
    public async Task SendRoomInvitation_EmailFailure_MatchesRepeatedDeliveryStatusAsync(
        bool configured,
        bool failDelivery,
        RoomInvitationDeliveryStatus expected)
    {
        var sender = new RecordingRoomInvitationEmailSender
        {
            IsConfigured = configured,
            FailDelivery = failDelivery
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
        SendRoomInvitationResponse repeated = await invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            host);
        (object? expectedObservation, object? actualObservation) = (
            (object? )(configured ? RoomInvitationDeliveryStatus.RateLimited : expected),
            (object? )(repeated.DeliveryStatus));
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(false, true, RoomInvitationDeliveryStatus.EmailUnavailable)]
    [DataRow(true, true, RoomInvitationDeliveryStatus.EmailUnconfirmed)]
    public async Task SendRoomInvitation_EmailFailure_HasCountConfiguredAsync(
        bool configured,
        bool failDelivery,
        RoomInvitationDeliveryStatus expected)
    {
        var sender = new RecordingRoomInvitationEmailSender
        {
            IsConfigured = configured,
            FailDelivery = failDelivery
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
        SendRoomInvitationResponse repeated = await invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            host);
        Assert.HasCount(configured ? 1 : 0, sender.Messages);
    }


    [TestMethod]
    [DataRow("MatchesLeftUpdatedRoomState")]
    [DataRow("MatchesListedInvitationsSingleState")]
    public async Task SendRoomInvitation_EmailPending_MatchesExpectedValuesAsync(
        string observationName)
    {
        var completion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var sender = new RecordingRoomInvitationEmailSender
        {
            Started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously),
            Completion = completion.Task
        };
        await using SocialGrpcTestHost server = await SocialGrpcTestHost.StartAsync(
            emailSender: sender);
        await using AtariGoDbContext database = server.Database.CreateContext();
        await AddFriendshipAsync(database);
        using GrpcChannel channel = GrpcChannel.ForAddress(server.Address);
        var rooms = new Contracts.Rooms.RoomsClient(channel);
        CallOptions host = Options("host", CancellationToken.None);
        CreatePrivateRoomResponse room = await rooms.CreatePrivateRoomAsync(CreateRoom(), host);
        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        Task<SendRoomInvitationResponse> pending = invitations.SendRoomInvitationAsync(
            EmailRequest(room.Room.RoomId),
            host).ResponseAsync;
        await sender.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        LeaveRoomResponse left;
        try
        {
            left = await rooms.LeaveRoomAsync(
                new LeaveRoomRequest { RoomId = room.Room.RoomId },
                host).ResponseAsync.WaitAsync(TimeSpan.FromSeconds(2));
        }
        finally
        {
            completion.TrySetResult();
        }

        await pending;
        ListRoomInvitationsResponse listed = await invitations.ListRoomInvitationsAsync(
            new ListRoomInvitationsRequest(),
            Options("guest", CancellationToken.None));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesLeftUpdatedRoomState" => (
                (object? )(RoomState.Closed),
                (object? )(left.UpdatedRoom.State)),
            "MatchesListedInvitationsSingleState" => (
                (object? )(RoomInvitationState.Unavailable),
                (object? )(listed.Invitations.Single().State)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("other", false)]
    [DataRow("host", true)]
    public async Task
        SendRoomInvitation_InvalidEmailPermission_ThrowsExactlyAsyncOptionsTokenCancellationTokenNoneAsync(
        string token,
        bool closeRoom)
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
        if (closeRoom)
        {
            await rooms.LeaveRoomAsync(new LeaveRoomRequest { RoomId = room.Room.RoomId }, host);
        }

        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(
            async () => await invitations.SendRoomInvitationAsync(
                EmailRequest(room.Room.RoomId),
                Options(token, CancellationToken.None)));
    }


    [TestMethod]
    [DataRow("other", false)]
    [DataRow("host", true)]
    public async Task SendRoomInvitation_InvalidEmailPermission_MatchesFailureStatusCodeAsync(
        string token,
        bool closeRoom)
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
        if (closeRoom)
        {
            await rooms.LeaveRoomAsync(new LeaveRoomRequest { RoomId = room.Room.RoomId }, host);
        }

        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            async () => await invitations.SendRoomInvitationAsync(
                EmailRequest(room.Room.RoomId),
                Options(token, CancellationToken.None)));
        Assert.AreEqual(
            closeRoom ? StatusCode.FailedPrecondition : StatusCode.PermissionDenied,
            failure.StatusCode);
    }


    [TestMethod]
    [DataRow("other", false)]
    [DataRow("host", true)]
    public async Task SendRoomInvitation_InvalidEmailPermission_HasCountAsync(
        string token,
        bool closeRoom)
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
        if (closeRoom)
        {
            await rooms.LeaveRoomAsync(new LeaveRoomRequest { RoomId = room.Room.RoomId }, host);
        }

        var invitations = new Contracts.RoomInvitations.RoomInvitationsClient(channel);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            async () => await invitations.SendRoomInvitationAsync(
                EmailRequest(room.Room.RoomId),
                Options(token, CancellationToken.None)));
        Assert.HasCount(0, sender.Messages);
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
        return new CallOptions(
            new Metadata { { "authorization", $"Bearer {token}" } },
            deadline: DateTime.UtcNow.AddSeconds(10),
            cancellationToken: cancellationToken);
    }
}