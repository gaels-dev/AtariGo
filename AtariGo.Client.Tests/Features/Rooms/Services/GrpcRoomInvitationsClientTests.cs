using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Features.Rooms.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Client.Tests.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Rooms.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GrpcRoomInvitationsClientTests
{
    [TestMethod]
    public async Task SendAsync_Invitation_UsesExpectedEndpointAsync()
    {
        var invitation = new SendRoomInvitationRequest { RoomId = 42, RecipientUserId = 2 };

        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.SendAsync(invitation, token),
            "sender", CancellationToken.None);

        Assert.AreEqual("SendRoomInvitation", call.MethodName);
    }

    [TestMethod]
    public async Task SendAsync_Invitation_PreservesPayloadAsync()
    {
        var invitation = new SendRoomInvitationRequest { RoomId = 42, RecipientUserId = 2 };

        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.SendAsync(invitation, token),
            "sender", CancellationToken.None);

        Assert.AreEqual(invitation, call.Request);
    }

    [TestMethod]
    public async Task ListAsync_Invitation_UsesExpectedEndpointAsync()
    {
        var invitation = new ListRoomInvitationsRequest { RoomId = 42 };

        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.ListAsync(invitation.RoomId, token),
            "sender", CancellationToken.None);

        Assert.AreEqual("ListRoomInvitations", call.MethodName);
    }

    [TestMethod]
    public async Task ListAsync_Invitation_PreservesPayloadAsync()
    {
        var invitation = new ListRoomInvitationsRequest { RoomId = 42 };

        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.ListAsync(invitation.RoomId, token),
            "sender", CancellationToken.None);

        Assert.AreEqual(invitation, call.Request);
    }

    [TestMethod]
    public async Task RespondAsync_Invitation_UsesExpectedEndpointAsync()
    {
        var invitation = new RespondRoomInvitationRequest { InvitationId = 7, Accept = true };

        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.RespondAsync(invitation, token),
            "sender", CancellationToken.None);

        Assert.AreEqual("RespondRoomInvitation", call.MethodName);
    }

    [TestMethod]
    public async Task RespondAsync_Invitation_PreservesPayloadAsync()
    {
        var invitation = new RespondRoomInvitationRequest { InvitationId = 7, Accept = true };

        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.RespondAsync(invitation, token),
            "sender", CancellationToken.None);

        Assert.AreEqual(invitation, call.Request);
    }

    [TestMethod]
    public async Task CancelAsync_Invitation_UsesExpectedEndpointAsync()
    {
        var invitation = new CancelRoomInvitationRequest { InvitationId = 7 };

        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.CancelAsync(invitation.InvitationId, token),
            "sender", CancellationToken.None);

        Assert.AreEqual("CancelRoomInvitation", call.MethodName);
    }

    [TestMethod]
    public async Task CancelAsync_Invitation_PreservesPayloadAsync()
    {
        var invitation = new CancelRoomInvitationRequest { InvitationId = 7 };

        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.CancelAsync(invitation.InvitationId, token),
            "sender", CancellationToken.None);

        Assert.AreEqual(invitation, call.Request);
    }

    [TestMethod]
    public async Task SendAsync_TwoSessions_KeepsIdentitiesSeparateAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var sender = new GrpcRoomInvitationsClient("sender", invoker);
        var recipient = new GrpcRoomInvitationsClient("recipient", invoker);
        var invitation = new SendRoomInvitationRequest { RoomId = 42, RecipientUserId = 2 };

        await sender.SendAsync(invitation, CancellationToken.None);
        await recipient.SendAsync(invitation, CancellationToken.None);

        Assert.AreSequenceEqual(
            new[] { "Bearer sender", "Bearer recipient" },
            recorder.Calls.Select(call => call.Headers.GetValue("authorization")).ToArray());
    }

    [TestMethod]
    public async Task SendAsync_OwnerCancellation_PropagatesTokenAsync()
    {
        using var cancellation = new CancellationTokenSource();
        var invitation = new SendRoomInvitationRequest { RoomId = 42, RecipientUserId = 2 };

        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.SendAsync(invitation, token), "sender", cancellation.Token);

        Assert.AreEqual(cancellation.Token, call.Options.CancellationToken);
    }

    [TestMethod]
    public async Task SendAsync_UnaryCall_SetsDeadlineAfterRequestStartAsync()
    {
        var invitation = new SendRoomInvitationRequest { RoomId = 42, RecipientUserId = 2 };
        DateTime earliest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);

        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.SendAsync(invitation, token),
            "sender", CancellationToken.None);
        DateTime latest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);

        Assert.IsTrue(call.Options.Deadline >= earliest);
    }

    [TestMethod]
    public async Task SendAsync_UnaryCall_BoundsDeadlineByRequestCompletionAsync()
    {
        var invitation = new SendRoomInvitationRequest { RoomId = 42, RecipientUserId = 2 };
        DateTime earliest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);

        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.SendAsync(invitation, token),
            "sender", CancellationToken.None);
        DateTime latest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);

        Assert.IsTrue(call.Options.Deadline <= latest);
    }

    private static async Task<RecordedGrpcCall> RecordCallAsync(
        Func<GrpcRoomInvitationsClient, CancellationToken, Task> operation,
        string token, CancellationToken cancellationToken)
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var client = new GrpcRoomInvitationsClient(token, invoker);
        await operation(client, cancellationToken);
        return recorder.Calls.Single();
    }
}
