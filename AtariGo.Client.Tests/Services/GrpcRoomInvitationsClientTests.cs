using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Services.Transport;
using AtariGo.Client.Services.Rooms;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class GrpcRoomInvitationsClientTests
{
    [TestMethod]
    public async Task InvitationCalls_TwoSessions_MatchesCallCallMethodNameToArrayAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var sender = new GrpcRoomInvitationsClient("sender", invoker);
        var recipient = new GrpcRoomInvitationsClient("recipient", invoker);
        using var cancellation = new CancellationTokenSource();
        DateTime earliest = DateTime.UtcNow;
        await sender.SendAsync(
            new SendRoomInvitationRequest { RoomId = 42, RecipientUserId = 2 },
            cancellation.Token);
        await recipient.ListAsync(0, cancellation.Token);
        await recipient.RespondAsync(
            new RespondRoomInvitationRequest { InvitationId = 7, Accept = true },
            cancellation.Token);
        await sender.CancelAsync(7, cancellation.Token);
        CollectionAssert.AreEqual(
            new[] {
                "SendRoomInvitation",
                "ListRoomInvitations",
                "RespondRoomInvitation",
                "CancelRoomInvitation" },
            recorder.Calls.Select(call => call.MethodName).ToArray());
        _ = recorder.Calls.All(call => call.Options.CancellationToken == cancellation.Token);
        _ = recorder.Calls.All(call => call.Options.Deadline > earliest);
    }


    [TestMethod]
    [DataRow("MatchesCallsHeadersGetValueAuthorization")]
    [DataRow("MatchesCallsHeadersGetValueAuthorization2")]
    public async Task InvitationCalls_TwoSessions_MatchesExpectedValues2Async(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var sender = new GrpcRoomInvitationsClient("sender", invoker);
        var recipient = new GrpcRoomInvitationsClient("recipient", invoker);
        using var cancellation = new CancellationTokenSource();
        DateTime earliest = DateTime.UtcNow;
        await sender.SendAsync(
            new SendRoomInvitationRequest { RoomId = 42, RecipientUserId = 2 },
            cancellation.Token);
        await recipient.ListAsync(0, cancellation.Token);
        await recipient.RespondAsync(
            new RespondRoomInvitationRequest { InvitationId = 7, Accept = true },
            cancellation.Token);
        await sender.CancelAsync(7, cancellation.Token);
        _ = recorder.Calls.Select(call => call.MethodName).ToArray();
        observations["MatchesCallsHeadersGetValueAuthorization"] = (
            (object? )("Bearer sender"),
            (object? )(recorder.Calls[0].Headers.GetValue("authorization")));
        observations["MatchesCallsHeadersGetValueAuthorization2"] = (
            (object? )("Bearer recipient"),
            (object? )(recorder.Calls[2].Headers.GetValue("authorization")));
        _ = recorder.Calls.All(call => call.Options.CancellationToken == cancellation.Token);
        _ = recorder.Calls.All(call => call.Options.Deadline > earliest);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsOptionsCancellationTokenCancellationToken")]
    [DataRow("AcceptsCallOptionsDeadlineEarliest")]
    public async Task InvitationCalls_TwoSessions_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var recorder = new RecordingInterceptor();
        CallInvoker invoker = connection.CallInvoker.Intercept(recorder);
        var sender = new GrpcRoomInvitationsClient("sender", invoker);
        var recipient = new GrpcRoomInvitationsClient("recipient", invoker);
        using var cancellation = new CancellationTokenSource();
        DateTime earliest = DateTime.UtcNow;
        await sender.SendAsync(
            new SendRoomInvitationRequest { RoomId = 42, RecipientUserId = 2 },
            cancellation.Token);
        await recipient.ListAsync(0, cancellation.Token);
        await recipient.RespondAsync(
            new RespondRoomInvitationRequest { InvitationId = 7, Accept = true },
            cancellation.Token);
        await sender.CancelAsync(7, cancellation.Token);
        _ = recorder.Calls.Select(call => call.MethodName).ToArray();
        observations["AcceptsOptionsCancellationTokenCancellationToken"] = recorder.Calls.All(
            call => call.Options.CancellationToken == cancellation.Token);
        observations["AcceptsCallOptionsDeadlineEarliest"] = recorder.Calls.All(
            call => call.Options.Deadline > earliest);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }
}