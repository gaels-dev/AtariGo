using System.Globalization;

using Microsoft.EntityFrameworkCore;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Data;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Tests.Features.Matchmaking.Support;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Matchmaking.Transport;

[TestClass]
[TestCategory("Unit")]
public sealed class MatchmakingGrpcServiceUnitTests
{
    private const string GuestCredentialHeader = "x-guest-credential";
    private const int HostUserId = 1;
    private const int RegisteredAvatarId = 3;
    private const long GameId = 1;

    [TestMethod]
    public async Task SearchPublicMatch_SuspendedAccount_ReturnsPermissionDeniedAsync()
    {
        using DirectMatchmakingTestContext context = new();
        context.Sanctions.IsSuspended = true;
        await using MatchmakingTestCall call = CreateHostCall();

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            call.StartSearchAsync(context.Service));

        Assert.AreEqual(StatusCode.PermissionDenied, failure?.StatusCode);
    }

    [TestMethod]
    public async Task SearchPublicMatch_SuspendedAccount_MapsSuspensionExpiryAsync()
    {
        using DirectMatchmakingTestContext context = new();
        context.Sanctions.IsSuspended = true;
        string expected = new DateTimeOffset(context.Sanctions.Suspension.EndsAtUtc)
            .ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        await using MatchmakingTestCall call = CreateHostCall();

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            call.StartSearchAsync(context.Service));

        Assert.AreEqual(expected,
            failure?.Trailers.GetValue(GrpcFailureCodes.SuspensionEndsAtTrailerKey));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SearchPublicMatch_AmbiguousCredentials_ReturnsUnauthenticatedAsync(
        bool duplicateGuest)
    {
        using DirectMatchmakingTestContext context = new();
        IssuedGuestIdentity guest = context.Guests.Create("Guest-Ambiguous");
        await using MatchmakingTestCall call = CreateAmbiguousCall(guest, duplicateGuest);

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            call.StartSearchAsync(context.Service));

        Assert.AreEqual(StatusCode.Unauthenticated, failure?.StatusCode);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SearchPublicMatch_AmbiguousCredentials_ReturnsSafeDetailAsync(
        bool duplicateGuest)
    {
        using DirectMatchmakingTestContext context = new();
        IssuedGuestIdentity guest = context.Guests.Create("Guest-Ambiguous");
        await using MatchmakingTestCall call = CreateAmbiguousCall(guest, duplicateGuest);

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            call.StartSearchAsync(context.Service));

        Assert.AreEqual("The access could not be validated. Sign in again.",
            failure?.Status.Detail);
    }

    [TestMethod]
    public async Task SearchPublicMatch_CreationFailure_MapsServerUnavailableCodeAsync()
    {
        using DirectMatchmakingTestContext context = new(new AdvancingMatchmakingTimeProvider());

        RpcException? failure = await ReadCreationFailureAsync(context);

        Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
            failure?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    public async Task SearchPublicMatch_CreationFailure_ReturnsSafeDetailAsync()
    {
        using DirectMatchmakingTestContext context = new(new AdvancingMatchmakingTimeProvider());

        RpcException? failure = await ReadCreationFailureAsync(context);

        Assert.AreEqual(DatabaseConnectionSettings.OperationFailureMessage, failure?.Status.Detail);
    }

    [TestMethod]
    public async Task SearchPublicMatch_RevokedGuest_ReturnsUnauthenticatedAsync()
    {
        using DirectMatchmakingTestContext context = new();
        IssuedGuestIdentity guest = context.Guests.Create("Guest-Revoked");
        await context.Guests.RevokeAsync(guest.Credential);
        await using MatchmakingTestCall call = CreateGuestCall(guest);

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            call.StartSearchAsync(context.Service));

        Assert.AreEqual(StatusCode.Unauthenticated, failure?.StatusCode);
    }

    [TestMethod]
    public async Task RevokeGuestIdentity_ConnectedGuest_RevokesConnectionAsync()
    {
        using DirectMatchmakingTestContext context = new();
        IssuedGuestIdentity guest = context.Guests.Create("Guest-Revoked");
        using GameSessionConnection connection = ConnectGuest(context, guest);
        await using MatchmakingTestCall call = CreateGuestCall(guest);

        await context.Service.RevokeGuestIdentity(new RevokeGuestIdentityRequest(), call);

        Assert.IsTrue(connection.IsRevoked);
    }

    [TestMethod]
    public async Task RevokeGuestIdentity_ConnectedGuest_CancelsConnectionAsync()
    {
        using DirectMatchmakingTestContext context = new();
        IssuedGuestIdentity guest = context.Guests.Create("Guest-Revoked");
        using GameSessionConnection connection = ConnectGuest(context, guest);
        await using MatchmakingTestCall call = CreateGuestCall(guest);

        await context.Service.RevokeGuestIdentity(new RevokeGuestIdentityRequest(), call);

        Assert.IsTrue(connection.RevocationToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task RevokeGuestIdentity_ConnectedGuest_RemovesCurrentConnectionAsync()
    {
        using DirectMatchmakingTestContext context = new();
        IssuedGuestIdentity guest = context.Guests.Create("Guest-Revoked");
        using GameSessionConnection connection = ConnectGuest(context, guest);
        await using MatchmakingTestCall call = CreateGuestCall(guest);

        await context.Service.RevokeGuestIdentity(new RevokeGuestIdentityRequest(), call);

        Assert.IsFalse(context.Games.IsCurrent(connection));
    }

    [TestMethod]
    [DataRow(true, RegisteredAvatarId, "Host")]
    [DataRow(false, 0, "Guest-Opponent")]
    public async Task SearchPublicMatch_Countdown_MapsOpponentIdentityAsync(
        bool registeredOpponent, int avatarId, string opponentName)
    {
        using DirectMatchmakingTestContext context = new();
        IssuedGuestIdentity guest = context.Guests.Create("Guest-Player");
        await using MatchmakingTestCall call = PrepareCountdown(context, guest, registeredOpponent);
        call.StopAfter = MatchmakingEvent.EventOneofCase.MatchCountdownStarted;
        MatchmakingEvent expected = new()
        {
            MatchCountdownStarted = new MatchCountdownStarted
            {
                OpponentName = opponentName, OpponentAvatarId = avatarId,
                CountdownEndsAtUnixMilliseconds = context.Time.GetUtcNow()
                    .AddSeconds(PublicGameRules.CountdownSeconds).ToUnixTimeMilliseconds()
            }
        };

        await call.StartSearchAsync(context.Service);

        Assert.AreEqual(expected, call.Messages.Last());
    }

    [TestMethod]
    public async Task SearchPublicMatch_AlreadyQueued_ReturnsFailedPreconditionAsync()
    {
        using DirectMatchmakingTestContext context = new();
        IssuedGuestIdentity guest = context.Guests.Create("Guest-Same");
        context.QueueGuest(guest);
        await using MatchmakingTestCall call = CreateGuestCall(guest);

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            call.StartSearchAsync(context.Service));

        Assert.AreEqual(StatusCode.FailedPrecondition, failure?.StatusCode);
    }

    private static async Task<RpcException?> ReadCreationFailureAsync(
        DirectMatchmakingTestContext context)
    {
        context.Lifecycle.Completion.SetException(new DbUpdateException("PRIVATE_MATCH_VALUE"));
        context.QueueGuest(context.Guests.Create("Guest-Opponent"));
        IssuedGuestIdentity guest = context.Guests.Create("Guest-Player");
        await using MatchmakingTestCall call = CreateGuestCall(guest);
        call.StopAfter = MatchmakingEvent.EventOneofCase.None;
        return await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            call.StartSearchAsync(context.Service));
    }

    private static MatchmakingTestCall PrepareCountdown(DirectMatchmakingTestContext context,
        IssuedGuestIdentity guest, bool registeredOpponent)
    {
        if (registeredOpponent)
        {
            context.Queue.Join(new MatchmakingPlayer
            {
                PlayerKey = GameSessionRules.CreateUserKey(HostUserId), UserId = HostUserId,
                DisplayName = "Host", AvatarId = RegisteredAvatarId
            });
            return CreateGuestCall(guest);
        }
        context.QueueGuest(context.Guests.Create("Guest-Opponent"));
        return CreateHostCall();
    }

    private static GameSessionConnection ConnectGuest(DirectMatchmakingTestContext context,
        IssuedGuestIdentity guest)
    {
        return context.Games.Connect(new GameSessionDefinition
        {
            GameId = GameId, CaptureGoal = PublicGameRules.CaptureGoal,
            TurnTimeSeconds = PublicGameRules.TurnTimeSeconds,
            Player = new GameSessionParticipant(GameSessionRules.CreateGuestKey(
                guest.Identity.GuestId), guest.Identity.DisplayName,
                    DatabaseValues.StoneColors.Black),
            Opponent = new GameSessionParticipant(GameSessionRules.CreateUserKey(HostUserId),
                "Other", DatabaseValues.StoneColors.White)
        });
    }

    private static MatchmakingTestCall CreateAmbiguousCall(IssuedGuestIdentity guest,
        bool duplicateGuest)
    {
        MatchmakingTestCall call = CreateGuestCall(guest);
        if (duplicateGuest)
        {
            call.RequestHeaders.Add(GuestCredentialHeader, guest.Credential);
        }
        else
        {
            call.RequestHeaders.Add("authorization", "Bearer host");
        }
        return call;
    }

    private static MatchmakingTestCall CreateGuestCall(IssuedGuestIdentity guest)
    {
        MatchmakingTestCall call = new();
        call.RequestHeaders.Add(GuestCredentialHeader, guest.Credential);
        return call;
    }

    private static MatchmakingTestCall CreateHostCall()
    {
        MatchmakingTestCall call = new();
        call.RequestHeaders.Add("authorization", "Bearer host");
        return call;
    }
}
