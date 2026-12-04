using Grpc.Core;
using Grpc.Core.Interceptors;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Games;
using AtariGo.Client.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class GrpcGameHistoryClientTests
{
    [TestMethod]
    [DataRow("MatchesEmptyFailure")]
    [DataRow("MatchesValidFailure")]
    [DataRow("MatchesValidEntriesSingleOpponentName")]
    [DataRow("MatchesUnauthorizedFailure")]
    [DataRow("MatchesInvalidFailure")]
    [DataRow("MatchesOptionsHeadersGetValueAuthorization")]
    [DataRow("MatchesInterceptorOptionsCancellationToken")]
    public async Task ListGamesByPlayer_TransportAndInvalidSummary_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new GameHistoryResponseInterceptor();
        var client = new GrpcGameHistoryClient(
            "owner",
            connection.CallInvoker.Intercept(interceptor));
        using var cancellation = new CancellationTokenSource();
        DateTime earliest = DateTime.UtcNow;
        GameHistoryQueryResult empty = await client.ListGamesByPlayerAsync(cancellation.Token);
        var validResponse = new ListGamesByPlayerResponse();
        validResponse.Entries.Add(
            new GameHistorySummary {
                GameId = 2,
                PlayedAtUnixMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                OpponentName = "Guest-Rival",
                Result = "Won",
                State = "Completed",
                StoneColor = "Black",
                OpponentStoneColor = "White" });
        interceptor.Response = Task.FromResult(validResponse);
        GameHistoryQueryResult valid = await client.ListGamesByPlayerAsync(cancellation.Token);
        interceptor.Response = Task.FromException<ListGamesByPlayerResponse>(
            new RpcException(new Status(StatusCode.Unauthenticated, "Private details")));
        GameHistoryQueryResult unauthorized = await client.ListGamesByPlayerAsync(
            cancellation.Token);
        var response = new ListGamesByPlayerResponse();
        response.Entries.Add(new GameHistorySummary { GameId = 1, OpponentName = "Incomplete" });
        interceptor.Response = Task.FromResult(response);
        GameHistoryQueryResult invalid = await client.ListGamesByPlayerAsync(cancellation.Token);
        observations["MatchesEmptyFailure"] = (
            (object? )(ClientFailureReason.None),
            (object? )(empty.Failure));
        observations["MatchesValidFailure"] = (
            (object? )(ClientFailureReason.None),
            (object? )(valid.Failure));
        observations["MatchesValidEntriesSingleOpponentName"] = (
            (object? )("Guest-Rival"),
            (object? )(valid.Entries.Single().OpponentName));
        observations["MatchesUnauthorizedFailure"] = (
            (object? )(ClientFailureReason.SessionExpired),
            (object? )(unauthorized.Failure));
        observations["MatchesInvalidFailure"] = (
            (object? )(ClientFailureReason.RequestFailed),
            (object? )(invalid.Failure));
        observations["MatchesOptionsHeadersGetValueAuthorization"] = (
            (object? )("Bearer owner"),
            (object? )(interceptor.Options.Headers?.GetValue("authorization")));
        observations["MatchesInterceptorOptionsCancellationToken"] = (
            (object? )(cancellation.Token),
            (object? )(interceptor.Options.CancellationToken));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("HasCount")]
    [DataRow("HasCount2")]
    public async Task ListGamesByPlayer_TransportAndInvalidSummary_HasCountExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (int Value0, int Value1)>();
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new GameHistoryResponseInterceptor();
        var client = new GrpcGameHistoryClient(
            "owner",
            connection.CallInvoker.Intercept(interceptor));
        using var cancellation = new CancellationTokenSource();
        DateTime earliest = DateTime.UtcNow;
        GameHistoryQueryResult empty = await client.ListGamesByPlayerAsync(cancellation.Token);
        var validResponse = new ListGamesByPlayerResponse();
        validResponse.Entries.Add(
            new GameHistorySummary {
                GameId = 2,
                PlayedAtUnixMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                OpponentName = "Guest-Rival",
                Result = "Won",
                State = "Completed",
                StoneColor = "Black",
                OpponentStoneColor = "White" });
        interceptor.Response = Task.FromResult(validResponse);
        GameHistoryQueryResult valid = await client.ListGamesByPlayerAsync(cancellation.Token);
        interceptor.Response = Task.FromException<ListGamesByPlayerResponse>(
            new RpcException(new Status(StatusCode.Unauthenticated, "Private details")));
        GameHistoryQueryResult unauthorized = await client.ListGamesByPlayerAsync(
            cancellation.Token);
        var response = new ListGamesByPlayerResponse();
        response.Entries.Add(new GameHistorySummary { GameId = 1, OpponentName = "Incomplete" });
        interceptor.Response = Task.FromResult(response);
        GameHistoryQueryResult invalid = await client.ListGamesByPlayerAsync(cancellation.Token);
        observations["HasCount"] = (0, System.Linq.Enumerable.Count(empty.Entries));
        observations["HasCount2"] = (0, System.Linq.Enumerable.Count(invalid.Entries));
        _ = interceptor.Options.Headers?.GetValue("authorization");
        (int expectedObservation, int actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        ListGamesByPlayer_TransportAndInvalidSummary_AcceptsInterceptorOptionsDeadlineEarliestAsync()
    {
        using var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
        var interceptor = new GameHistoryResponseInterceptor();
        var client = new GrpcGameHistoryClient(
            "owner",
            connection.CallInvoker.Intercept(interceptor));
        using var cancellation = new CancellationTokenSource();
        DateTime earliest = DateTime.UtcNow;
        GameHistoryQueryResult empty = await client.ListGamesByPlayerAsync(cancellation.Token);
        var validResponse = new ListGamesByPlayerResponse();
        validResponse.Entries.Add(
            new GameHistorySummary {
                GameId = 2,
                PlayedAtUnixMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                OpponentName = "Guest-Rival",
                Result = "Won",
                State = "Completed",
                StoneColor = "Black",
                OpponentStoneColor = "White" });
        interceptor.Response = Task.FromResult(validResponse);
        GameHistoryQueryResult valid = await client.ListGamesByPlayerAsync(cancellation.Token);
        interceptor.Response = Task.FromException<ListGamesByPlayerResponse>(
            new RpcException(new Status(StatusCode.Unauthenticated, "Private details")));
        GameHistoryQueryResult unauthorized = await client.ListGamesByPlayerAsync(
            cancellation.Token);
        var response = new ListGamesByPlayerResponse();
        response.Entries.Add(new GameHistorySummary { GameId = 1, OpponentName = "Incomplete" });
        interceptor.Response = Task.FromResult(response);
        GameHistoryQueryResult invalid = await client.ListGamesByPlayerAsync(cancellation.Token);
        _ = interceptor.Options.Headers?.GetValue("authorization");
        Assert.IsTrue(interceptor.Options.Deadline > earliest);
    }
}