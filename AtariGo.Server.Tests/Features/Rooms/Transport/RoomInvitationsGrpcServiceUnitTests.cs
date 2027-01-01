using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Application.Invitations;
using AtariGo.Server.Tests.Features.Rooms.Support;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Rooms.Transport;

[TestClass]
[TestCategory("Unit")]
public sealed class RoomInvitationsGrpcServiceUnitTests
{
    private const int HostUserId = 1;
    private const int FriendUserId = 2;
    private const int RetryAfterSeconds = 60;
    private const int CaptureGoal = 1;
    private const int UpdatedCaptureGoal = 3;
    private const int GameTimeSeconds = 600;
    private const int TurnTimeSeconds = 30;

    [TestMethod]
    [DataRow(RoomInvitationOperationStatus.EmailAccepted,
        RoomInvitationDeliveryStatus.EmailAccepted)]
    [DataRow(RoomInvitationOperationStatus.EmailUnconfirmed,
        RoomInvitationDeliveryStatus.EmailUnconfirmed)]
    [DataRow(RoomInvitationOperationStatus.EmailUnavailable,
        RoomInvitationDeliveryStatus.EmailUnavailable)]
    [DataRow(RoomInvitationOperationStatus.RateLimited,
        RoomInvitationDeliveryStatus.RateLimited)]
    public async Task SendRoomInvitation_DeliveryResult_MapsStatusAsync(
        RoomInvitationOperationStatus status, RoomInvitationDeliveryStatus expected)
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        scenario.Invitations.Result = new RoomInvitationResult(status);

        SendRoomInvitationResponse response = await scenario.InvitationService.SendRoomInvitation(
            CreateRequest(1), RoomTransportTestContext.CreateCall("host"));

        Assert.AreEqual(expected, response.DeliveryStatus);
    }

    [TestMethod]
    public async Task SendRoomInvitation_RateLimited_MapsRetryDelayAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        scenario.Invitations.Result = new RoomInvitationResult(
            RoomInvitationOperationStatus.RateLimited) { RetryAfterSeconds = RetryAfterSeconds };

        SendRoomInvitationResponse response = await scenario.InvitationService.SendRoomInvitation(
            CreateRequest(1), RoomTransportTestContext.CreateCall("host"));

        Assert.AreEqual(RetryAfterSeconds, response.RetryAfterSeconds);
    }

    [TestMethod]
    [DataRow(RoomInvitationOperationStatus.NotFriends, StatusCode.PermissionDenied)]
    [DataRow(RoomInvitationOperationStatus.PermissionDenied, StatusCode.PermissionDenied)]
    [DataRow(RoomInvitationOperationStatus.RoomUnavailable, StatusCode.FailedPrecondition)]
    public async Task SendRoomInvitation_RejectedResult_MapsStatusAsync(
        RoomInvitationOperationStatus status, StatusCode expected)
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        scenario.Invitations.Result = new RoomInvitationResult(status);

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            scenario.InvitationService.SendRoomInvitation(CreateRequest(1),
                RoomTransportTestContext.CreateCall("host")));

        Assert.AreEqual(expected, failure?.StatusCode);
    }

    [TestMethod]
    public async Task SendRoomInvitation_UnknownSession_ReturnsUnauthenticatedAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            scenario.InvitationService.SendRoomInvitation(CreateRequest(1),
                RoomTransportTestContext.CreateCall("unknown")));

        Assert.AreEqual(StatusCode.Unauthenticated, failure?.StatusCode);
    }

    [TestMethod]
    public async Task RespondRoomInvitation_SuspendedRecipient_ReturnsSuspensionCodeAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomInvitationEntry invitation = CreateInvitation(scenario);
        scenario.Sanctions.IsSuspended = true;

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            scenario.InvitationService.RespondRoomInvitation(new RespondRoomInvitationRequest
            {
                InvitationId = invitation.InvitationId, Accept = true
            }, RoomTransportTestContext.CreateCall("guest")));

        Assert.AreEqual(GrpcFailureCodes.AccountSuspended,
            failure?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    public async Task RespondRoomInvitation_SuspendedRecipient_KeepsInvitationPendingAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomInvitationEntry invitation = CreateInvitation(scenario);
        scenario.Sanctions.IsSuspended = true;

        await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            scenario.InvitationService.RespondRoomInvitation(new RespondRoomInvitationRequest
            {
                InvitationId = invitation.InvitationId, Accept = true
            }, RoomTransportTestContext.CreateCall("guest")));
        ListRoomInvitationsResponse inbox = await scenario.InvitationService.ListRoomInvitations(
            new ListRoomInvitationsRequest(), RoomTransportTestContext.CreateCall("guest"));

        Assert.AreEqual(RoomInvitationState.Pending, inbox.Invitations.Single().State);
    }

    [TestMethod]
    public async Task RespondRoomInvitation_SuspendedRecipient_CanRejectAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomInvitationEntry invitation = CreateInvitation(scenario);
        scenario.Sanctions.IsSuspended = true;

        RespondRoomInvitationResponse response =
            await scenario.InvitationService.RespondRoomInvitation(new RespondRoomInvitationRequest
            {
                InvitationId = invitation.InvitationId, Accept = false
            }, RoomTransportTestContext.CreateCall("guest"));

        Assert.AreEqual(RoomInvitationState.Rejected, response.Invitation.State);
    }

    [TestMethod]
    public async Task RespondRoomInvitation_PendingInvitation_MapsAcceptedStateAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomInvitationEntry invitation = CreateInvitation(scenario);

        RespondRoomInvitationResponse response =
            await scenario.InvitationService.RespondRoomInvitation(new RespondRoomInvitationRequest
            {
                InvitationId = invitation.InvitationId, Accept = true
            }, RoomTransportTestContext.CreateCall("guest"));

        Assert.AreEqual(RoomInvitationState.Accepted, response.Invitation.State);
    }

    [TestMethod]
    public async Task RespondRoomInvitation_UpdatedRoom_MapsLatestConfigurationAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomInvitationEntry invitation = CreateInvitation(scenario);
        PrivateRoom room = scenario.Rooms.JoinRoom(invitation.Sender,
            new RoomLocator(invitation.RoomId, string.Empty)).Room!;
        scenario.Rooms.UpdateRoomConfiguration(new UpdateRoomConfigurationCommand(room.RoomId,
            new LobbyConfiguration(UpdatedCaptureGoal, GameTimeSeconds, TurnTimeSeconds),
            room.Version), HostUserId);

        RespondRoomInvitationResponse response =
            await scenario.InvitationService.RespondRoomInvitation(new RespondRoomInvitationRequest
            {
                InvitationId = invitation.InvitationId, Accept = true
            }, RoomTransportTestContext.CreateCall("guest"));

        Assert.AreEqual(new RoomConfiguration
        {
            CaptureGoal = UpdatedCaptureGoal, GameTimeSeconds = GameTimeSeconds,
            TurnTimeSeconds = TurnTimeSeconds
        }, response.Room?.Configuration);
    }

    [TestMethod]
    public async Task CancelRoomInvitation_Host_MapsUnavailableStateAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        RoomInvitationEntry invitation = CreateInvitation(scenario);

        CancelRoomInvitationResponse response =
            await scenario.InvitationService.CancelRoomInvitation(new CancelRoomInvitationRequest
            {
                InvitationId = invitation.InvitationId
            }, RoomTransportTestContext.CreateCall("host"));

        Assert.AreEqual(RoomInvitationState.Unavailable, response.Invitation.State);
    }

    [TestMethod]
    public async Task ListRoomInvitations_UnrelatedPlayer_ReturnsEmptyInboxAsync()
    {
        using RoomTransportTestContext scenario = new RoomTransportTestContext();
        CreateInvitation(scenario);

        ListRoomInvitationsResponse response = await scenario.InvitationService.ListRoomInvitations(
            new ListRoomInvitationsRequest(), RoomTransportTestContext.CreateCall("other"));

        Assert.IsEmpty(response.Invitations);
    }

    private static SendRoomInvitationRequest CreateRequest(int roomId)
    {
        return new SendRoomInvitationRequest
        {
            RoomId = roomId, RecipientUserId = FriendUserId,
            DeliveryChannel = RoomInvitationDeliveryChannel.Email, CultureName = "es-MX"
        };
    }

    private static RoomInvitationEntry CreateInvitation(RoomTransportTestContext scenario)
    {
        PrivateRoom room =
            scenario.Rooms.CreatePrivateRoom(new LobbyParticipant(HostUserId, "Host"),
            new LobbyConfiguration(CaptureGoal, GameTimeSeconds, TurnTimeSeconds)).Room!;
        return scenario.Rooms.SendRoomInvitation(new SendRoomInvitationCommand(room.RoomId,
            FriendUserId) { SendByEmail = true }, new LobbyParticipant(FriendUserId, "Friend"),
            HostUserId).Invitation!;
    }
}
