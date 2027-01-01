using Microsoft.Extensions.Logging.Abstractions;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Data;
using AtariGo.Server.Features.Games.Application.History;
using AtariGo.Server.Features.Games.Transport;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Tests.Features.Authentication.Transport;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Transport.History;

[TestClass]
[TestCategory("Unit")]
public sealed class GameHistoryGrpcServiceTests
{
    private const int PlayerId = 1;
    private const int PlayerAvatarId = 3;
    private static readonly DateTime playedAtUtc = new DateTime(
        2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    [DataRow("authorization", "Bearer expired")]
    [DataRow("x-guest-credential", "guest")]
    [DataRow(null, null)]
    public async Task ListGamesByPlayer_InvalidCredentials_ReturnsUnauthenticatedAsync(
        string? header, string? value)
    {
        GameHistoryServiceStub history = new GameHistoryServiceStub();
        GameHistoryGrpcService service = CreateService(history);
        ServerCallContext call = CreateCall(header, value);

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.ListGamesByPlayer(new ListGamesByPlayerRequest(), call));

        Assert.AreEqual(StatusCode.Unauthenticated, failure?.StatusCode);
    }

    [TestMethod]
    public async Task ListGamesByPlayer_ValidSession_QueriesAuthenticatedPlayerAsync()
    {
        GameHistoryServiceStub history = new GameHistoryServiceStub();
        GameHistoryGrpcService service = CreateService(history);
        SessionIdentity expected = new SessionIdentity(PlayerId, "Host")
        {
            AvatarId = PlayerAvatarId
        };

        await service.ListGamesByPlayer(new ListGamesByPlayerRequest(), CreateCall());

        Assert.AreEqual(expected, history.LastIdentity);
    }

    [TestMethod]
    public async Task ListGamesByPlayer_CompleteSummary_MapsResponseAsync()
    {
        GameHistoryEntry entry = new GameHistoryEntry
        {
            GameId = 42,
            PlayedAtUtc = DateTime.SpecifyKind(playedAtUtc, DateTimeKind.Unspecified),
            OpponentName = "Guest-Rival",
            Result = DatabaseValues.GamePlayerResults.Surrendered,
            StoneColor = DatabaseValues.StoneColors.Black,
            OpponentStoneColor = DatabaseValues.StoneColors.White,
            State = DatabaseValues.GameStates.Completed,
            OpponentCount = 1
        };
        GameHistoryServiceStub history = new GameHistoryServiceStub { Entries = new[] { entry } };
        GameHistoryGrpcService service = CreateService(history);
        GameHistorySummary expected = new GameHistorySummary
        {
            GameId = entry.GameId,
            PlayedAtUnixMilliseconds = new DateTimeOffset(playedAtUtc).ToUnixTimeMilliseconds(),
            OpponentName = entry.OpponentName,
            Result = entry.Result,
            StoneColor = entry.StoneColor,
            OpponentStoneColor = entry.OpponentStoneColor,
            State = entry.State
        };

        ListGamesByPlayerResponse response = await service.ListGamesByPlayer(
            new ListGamesByPlayerRequest(), CreateCall());

        Assert.AreEqual(expected, response.Entries.Single());
    }

    [TestMethod]
    public async Task ListGamesByPlayer_IncompleteSummary_ReturnsInternalAsync()
    {
        GameHistoryGrpcService service = CreateService(new GameHistoryServiceStub
        {
            Failure = new InvalidOperationException("Private incomplete summary details.")
        });

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.ListGamesByPlayer(new ListGamesByPlayerRequest(), CreateCall()));

        Assert.AreEqual(StatusCode.Internal, failure?.StatusCode);
    }

    [TestMethod]
    public async Task ListGamesByPlayer_IncompleteSummary_ReturnsSafeMessageAsync()
    {
        GameHistoryGrpcService service = CreateService(new GameHistoryServiceStub
        {
            Failure = new InvalidOperationException("Private incomplete summary details.")
        });

        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(() =>
            service.ListGamesByPlayer(new ListGamesByPlayerRequest(), CreateCall()));

        Assert.AreEqual("The game history is unavailable.", failure?.Status.Detail);
    }

    private static GameHistoryGrpcService CreateService(GameHistoryServiceStub history)
    {
        return new GameHistoryGrpcService(history, new TestRoomSessionService(),
            NullLogger<GameHistoryGrpcService>.Instance);
    }

    private static ServerCallContext CreateCall(
        string? header = "authorization", string? value = "Bearer host")
    {
        AuthenticationTestCallContext call = new AuthenticationTestCallContext();
        if (header is not null)
        {
            call.RequestHeaders.Add(header, value ?? string.Empty);
        }
        return call;
    }
}
