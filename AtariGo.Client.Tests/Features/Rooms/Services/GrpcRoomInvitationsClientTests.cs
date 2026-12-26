using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Tests.Shared.Services.Transport;
using AtariGo.Client.Features.Rooms.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Rooms.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GrpcRoomInvitationsClientTests
{
    [TestMethod]
    public async Task SendAsync_Invitation_UsesExpectedEndpointAndPayloadAsync()
    {
        // Arrange
        var invitation = new SendRoomInvitationRequest { RoomId = 42, RecipientUserId = 2 };

        // Act
        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.SendAsync(invitation, token),
            "sender", CancellationToken.None);

        // Assert
        Assert.AreEqual("SendRoomInvitation", call.MethodName);
        Assert.AreEqual(invitation, call.Request);
    }

    [TestMethod]
    public async Task ListAsync_Invitation_UsesExpectedEndpointAndPayloadAsync()
    {
        // Arrange
        var invitation = new ListRoomInvitationsRequest { RoomId = 42 };

        // Act
        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.ListAsync(invitation.RoomId, token),
            "sender", CancellationToken.None);

        // Assert
        Assert.AreEqual("ListRoomInvitations", call.MethodName);
        Assert.AreEqual(invitation, call.Request);
    }

    [TestMethod]
    public async Task RespondAsync_Invitation_UsesExpectedEndpointAndPayloadAsync()
    {
        // Arrange
        var invitation = new RespondRoomInvitationRequest { InvitationId = 7, Accept = true };

        // Act
        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.RespondAsync(invitation, token),
            "sender", CancellationToken.None);

        // Assert
        Assert.AreEqual("RespondRoomInvitation", call.MethodName);
        Assert.AreEqual(invitation, call.Request);
    }

    [TestMethod]
    public async Task CancelAsync_Invitation_UsesExpectedEndpointAndPayloadAsync()
    {
        // Arrange
        var invitation = new CancelRoomInvitationRequest { InvitationId = 7 };

        // Act
        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.CancelAsync(invitation.InvitationId, token),
            "sender", CancellationToken.None);

        // Assert
        Assert.AreEqual("CancelRoomInvitation", call.MethodName);
        Assert.AreEqual(invitation, call.Request);
    }

    [TestMethod]
    public async Task SendAsync_TwoSessions_KeepsIdentitiesSeparateAsync()
    {
        // Arrange
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var sender = new GrpcRoomInvitationsClient("sender", invoker);
        var recipient = new GrpcRoomInvitationsClient("recipient", invoker);
        var invitation = new SendRoomInvitationRequest { RoomId = 42, RecipientUserId = 2 };

        // Act
        await sender.SendAsync(invitation, CancellationToken.None);
        await recipient.SendAsync(invitation, CancellationToken.None);

        // Assert
        CollectionAssert.AreEqual(new[] { "Bearer sender", "Bearer recipient" },
            recorder.Calls.Select(call => call.Headers.GetValue("authorization")).ToArray());
    }

    [TestMethod]
    public async Task SendAsync_OwnerCancellation_PropagatesTokenAsync()
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();
        var invitation = new SendRoomInvitationRequest { RoomId = 42, RecipientUserId = 2 };

        // Act
        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.SendAsync(invitation, token), "sender", cancellation.Token);

        // Assert
        Assert.AreEqual(cancellation.Token, call.Options.CancellationToken);
    }

    [TestMethod]
    public async Task SendAsync_UnaryCall_AppliesFiniteDeadlineAsync()
    {
        // Arrange
        var invitation = new SendRoomInvitationRequest { RoomId = 42, RecipientUserId = 2 };
        DateTime earliest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);

        // Act
        RecordedGrpcCall call = await RecordCallAsync(
            (client, token) => client.SendAsync(invitation, token),
            "sender", CancellationToken.None);
        DateTime latest = DateTime.UtcNow.AddSeconds(GrpcCallPolicy.RequestTimeoutSeconds);

        // Assert
        Assert.IsTrue(call.Options.Deadline >= earliest);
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
