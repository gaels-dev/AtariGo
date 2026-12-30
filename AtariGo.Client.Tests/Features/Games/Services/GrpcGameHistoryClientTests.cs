using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Games.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GrpcGameHistoryClientTests
{
    private const string ServerUrl = "https://localhost:7061";
    private const string OwnerToken = "owner";
    private const string ExpectedAuthorizationHeader = "Bearer owner";
    private const string AuthorizationHeaderKey = "authorization";
    private const long ValidGameId = 2;
    private const long InvalidGameId = 1;
    private const int ZeroEntries = 0;
    private const string OpponentName = "Guest-Rival";
    private const string IncompleteOpponentName = "Incomplete";
    private const string WonResult = "Won";
    private const string CompletedState = "Completed";
    private const string BlackColor = "Black";
    private const string WhiteColor = "White";
    private const string PrivateDetails = "Private details";

    [TestMethod]
    public async Task ListGamesByPlayerAsync_EmptyResponse_ReturnsNoFailureAsync()
    {
        using GrpcClientConnection connection = new GrpcClientConnection(new Uri(ServerUrl));
        GameHistoryResponseInterceptor interceptor = new GameHistoryResponseInterceptor();
        GrpcGameHistoryClient client = CreateClient(connection, interceptor);

        GameHistoryQueryResult result = await client.ListGamesByPlayerAsync(CancellationToken.None);

        Assert.AreEqual(ClientFailureReason.None, result.Failure);
    }

    [TestMethod]
    public async Task ListGamesByPlayerAsync_EmptyResponse_ReturnsNoEntriesAsync()
    {
        using GrpcClientConnection connection = new GrpcClientConnection(new Uri(ServerUrl));
        GameHistoryResponseInterceptor interceptor = new GameHistoryResponseInterceptor();
        GrpcGameHistoryClient client = CreateClient(connection, interceptor);

        GameHistoryQueryResult result = await client.ListGamesByPlayerAsync(CancellationToken.None);

        Assert.HasCount(ZeroEntries, result.Entries);
    }

    [TestMethod]
    public async Task ListGamesByPlayerAsync_ValidResponse_ReturnsNoFailureAsync()
    {
        using GrpcClientConnection connection = new GrpcClientConnection(new Uri(ServerUrl));
        GameHistoryResponseInterceptor interceptor = new GameHistoryResponseInterceptor
        {
            Response = Task.FromResult(CreateValidResponse())
        };
        GrpcGameHistoryClient client = CreateClient(connection, interceptor);

        GameHistoryQueryResult result = await client.ListGamesByPlayerAsync(CancellationToken.None);

        Assert.AreEqual(ClientFailureReason.None, result.Failure);
    }

    [TestMethod]
    public async Task ListGamesByPlayerAsync_ValidResponse_ReturnsOpponentNameAsync()
    {
        using GrpcClientConnection connection = new GrpcClientConnection(new Uri(ServerUrl));
        GameHistoryResponseInterceptor interceptor = new GameHistoryResponseInterceptor
        {
            Response = Task.FromResult(CreateValidResponse())
        };
        GrpcGameHistoryClient client = CreateClient(connection, interceptor);

        GameHistoryQueryResult result = await client.ListGamesByPlayerAsync(CancellationToken.None);

        Assert.AreEqual(OpponentName, result.Entries.Single().OpponentName);
    }

    [TestMethod]
    public async Task ListGamesByPlayerAsync_Unauthenticated_ReturnsSessionExpiredAsync()
    {
        using GrpcClientConnection connection = new GrpcClientConnection(new Uri(ServerUrl));
        GameHistoryResponseInterceptor interceptor = new GameHistoryResponseInterceptor
        {
            Response = Task.FromException<ListGamesByPlayerResponse>(
                new RpcException(new Status(StatusCode.Unauthenticated, PrivateDetails)))
        };
        GrpcGameHistoryClient client = CreateClient(connection, interceptor);

        GameHistoryQueryResult result = await client.ListGamesByPlayerAsync(CancellationToken.None);

        Assert.AreEqual(ClientFailureReason.SessionExpired, result.Failure);
    }

    [TestMethod]
    public async Task ListGamesByPlayerAsync_InvalidSummary_ReturnsRequestFailedAsync()
    {
        using GrpcClientConnection connection = new GrpcClientConnection(new Uri(ServerUrl));
        GameHistoryResponseInterceptor interceptor = new GameHistoryResponseInterceptor
        {
            Response = Task.FromResult(CreateInvalidResponse())
        };
        GrpcGameHistoryClient client = CreateClient(connection, interceptor);

        GameHistoryQueryResult result = await client.ListGamesByPlayerAsync(CancellationToken.None);

        Assert.AreEqual(ClientFailureReason.RequestFailed, result.Failure);
    }

    [TestMethod]
    public async Task ListGamesByPlayerAsync_InvalidSummary_ReturnsNoEntriesAsync()
    {
        using GrpcClientConnection connection = new GrpcClientConnection(new Uri(ServerUrl));
        GameHistoryResponseInterceptor interceptor = new GameHistoryResponseInterceptor
        {
            Response = Task.FromResult(CreateInvalidResponse())
        };
        GrpcGameHistoryClient client = CreateClient(connection, interceptor);

        GameHistoryQueryResult result = await client.ListGamesByPlayerAsync(CancellationToken.None);

        Assert.HasCount(ZeroEntries, result.Entries);
    }

    [TestMethod]
    public async Task ListGamesByPlayerAsync_ValidCall_SendsBearerAuthorizationHeaderAsync()
    {
        using GrpcClientConnection connection = new GrpcClientConnection(new Uri(ServerUrl));
        GameHistoryResponseInterceptor interceptor = new GameHistoryResponseInterceptor();
        GrpcGameHistoryClient client = CreateClient(connection, interceptor);

        await client.ListGamesByPlayerAsync(CancellationToken.None);

        Assert.AreEqual(
            ExpectedAuthorizationHeader,
            interceptor.Options.Headers?.GetValue(AuthorizationHeaderKey));
    }

    [TestMethod]
    public async Task ListGamesByPlayerAsync_ValidCall_ForwardsCancellationTokenAsync()
    {
        using GrpcClientConnection connection = new GrpcClientConnection(new Uri(ServerUrl));
        GameHistoryResponseInterceptor interceptor = new GameHistoryResponseInterceptor();
        GrpcGameHistoryClient client = CreateClient(connection, interceptor);
        using CancellationTokenSource cancellation = new CancellationTokenSource();

        await client.ListGamesByPlayerAsync(cancellation.Token);

        Assert.AreEqual(cancellation.Token, interceptor.Options.CancellationToken);
    }

    [TestMethod]
    public async Task ListGamesByPlayerAsync_ValidCall_SetsFutureDeadlineAsync()
    {
        using GrpcClientConnection connection = new GrpcClientConnection(new Uri(ServerUrl));
        GameHistoryResponseInterceptor interceptor = new GameHistoryResponseInterceptor();
        GrpcGameHistoryClient client = CreateClient(connection, interceptor);
        DateTime earliest = DateTime.UtcNow;

        await client.ListGamesByPlayerAsync(CancellationToken.None);

        Assert.IsTrue(interceptor.Options.Deadline > earliest);
    }

    private static GrpcGameHistoryClient CreateClient(
        GrpcClientConnection connection,
        GameHistoryResponseInterceptor interceptor)
    {
        return new GrpcGameHistoryClient(
            OwnerToken,
            connection.CallInvoker.Intercept(interceptor));
    }

    private static ListGamesByPlayerResponse CreateValidResponse()
    {
        ListGamesByPlayerResponse response = new ListGamesByPlayerResponse();
        response.Entries.Add(new GameHistorySummary
        {
            GameId = ValidGameId,
            PlayedAtUnixMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            OpponentName = OpponentName,
            Result = WonResult,
            State = CompletedState,
            StoneColor = BlackColor,
            OpponentStoneColor = WhiteColor
        });
        return response;
    }

    private static ListGamesByPlayerResponse CreateInvalidResponse()
    {
        ListGamesByPlayerResponse response = new ListGamesByPlayerResponse();
        response.Entries.Add(new GameHistorySummary
        {
            GameId = InvalidGameId,
            OpponentName = IncompleteOpponentName
        });
        return response;
    }
}