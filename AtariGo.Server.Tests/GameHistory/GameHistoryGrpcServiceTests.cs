using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Grpc.Core;
using Grpc.Net.Client;
using AtariGo.Contracts;
using AtariGo.Server.Application.GameHistory;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Services;
using AtariGo.Server.Tests.Games;
using AtariGo.Server.Tests.Rooms;

namespace AtariGo.Server.Tests.GameHistory;
[TestClass]
[TestCategory("Integration")]
public sealed class GameHistoryGrpcServiceTests
{
    private const int DynamicPort = 0;

    private const int RequestTimeoutSeconds = 10;

    [TestMethod]
    public async Task ListGamesByPlayer_SqlServer_ThrowsAsyncReadAsyncClientExpiredAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        long[] expectedIds = await SeedAsync(database);
        await using WebApplication app = await StartServerAsync(database.ConnectionString);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.GameHistory.GameHistoryClient(channel);
        await using AtariGoDbContext context = database.CreateContext();
        int playerCount = await context.GamePlayers.CountAsync();
        string[] results = await context.GamePlayers.OrderBy(
            player => player.GamePlayerId).Select(player => player.Result).ToArrayAsync();
        ListGamesByPlayerResponse history = await ReadAsync(client, "host");
        ListGamesByPlayerResponse empty = await ReadAsync(client, "other");
        RpcException unauthorized = await Assert.ThrowsAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException guest = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);
        _ = history.Entries.Select(entry => entry.GameId).ToArray();
        _ = await context.GamePlayers.CountAsync();
        _ = await context.GamePlayers.OrderBy(
            player => player.GamePlayerId).Select(player => player.Result).ToArrayAsync();
        _ = context.ChangeTracker.Entries().Count();
    }


    [TestMethod]
    public async Task
        ListGamesByPlayer_SqlServer_ThrowsAsyncUtcNowAddSecondsRequestTimeoutSecondsResponseAsync2Async()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        long[] expectedIds = await SeedAsync(database);
        await using WebApplication app = await StartServerAsync(database.ConnectionString);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.GameHistory.GameHistoryClient(channel);
        await using AtariGoDbContext context = database.CreateContext();
        int playerCount = await context.GamePlayers.CountAsync();
        string[] results = await context.GamePlayers.OrderBy(
            player => player.GamePlayerId).Select(player => player.Result).ToArrayAsync();
        ListGamesByPlayerResponse history = await ReadAsync(client, "host");
        ListGamesByPlayerResponse empty = await ReadAsync(client, "other");
        RpcException unauthorized = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException guest = await Assert.ThrowsAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);
        _ = history.Entries.Select(entry => entry.GameId).ToArray();
        _ = await context.GamePlayers.CountAsync();
        _ = await context.GamePlayers.OrderBy(
            player => player.GamePlayerId).Select(player => player.Result).ToArrayAsync();
        _ = context.ChangeTracker.Entries().Count();
    }


    [TestMethod]
    [DataRow("MatchesEntryEntryGameIdToArray")]
    [DataRow("MatchesPlayerPlayerResultToArrayAsync")]
    public async Task ListGamesByPlayer_SqlServer_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (global::System.Collections.ICollection? Value0, global::System.Collections.ICollection? Value1)>(
            );
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        long[] expectedIds = await SeedAsync(database);
        await using WebApplication app = await StartServerAsync(database.ConnectionString);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.GameHistory.GameHistoryClient(channel);
        await using AtariGoDbContext context = database.CreateContext();
        int playerCount = await context.GamePlayers.CountAsync();
        string[] results = await context.GamePlayers.OrderBy(
            player => player.GamePlayerId).Select(player => player.Result).ToArrayAsync();
        ListGamesByPlayerResponse history = await ReadAsync(client, "host");
        ListGamesByPlayerResponse empty = await ReadAsync(client, "other");
        RpcException unauthorized = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException guest = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);
        observations["MatchesEntryEntryGameIdToArray"] = (
            (expectedIds).Cast<object?>().ToArray(),
            (history.Entries.Select(entry => entry.GameId).ToArray()).Cast<object?>().ToArray());
        _ = await context.GamePlayers.CountAsync();
        observations["MatchesPlayerPlayerResultToArrayAsync"] = (
            (results).Cast<object?>().ToArray(),
            (await context.GamePlayers.OrderBy(
                player => player.GamePlayerId).Select(
                    player => player.Result).ToArrayAsync()).Cast<object?>().ToArray());
        _ = context.ChangeTracker.Entries().Count();
        (
            global::System.Collections.ICollection? expectedObservation,
            global::System.Collections.ICollection? actualObservation) = observations[observationName];
        CollectionAssert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("HasCount")]
    [DataRow("HasCount2")]
    public async Task ListGamesByPlayer_SqlServer_HasCountExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (int Value0, int Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        long[] expectedIds = await SeedAsync(database);
        await using WebApplication app = await StartServerAsync(database.ConnectionString);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.GameHistory.GameHistoryClient(channel);
        await using AtariGoDbContext context = database.CreateContext();
        int playerCount = await context.GamePlayers.CountAsync();
        string[] results = await context.GamePlayers.OrderBy(
            player => player.GamePlayerId).Select(player => player.Result).ToArrayAsync();
        ListGamesByPlayerResponse history = await ReadAsync(client, "host");
        ListGamesByPlayerResponse empty = await ReadAsync(client, "other");
        RpcException unauthorized = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException guest = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);
        _ = history.Entries.Select(entry => entry.GameId).ToArray();
        observations["HasCount"] = (20, System.Linq.Enumerable.Count(history.Entries));
        observations["HasCount2"] = (0, System.Linq.Enumerable.Count(empty.Entries));
        _ = await context.GamePlayers.CountAsync();
        _ = await context.GamePlayers.OrderBy(
            player => player.GamePlayerId).Select(player => player.Result).ToArrayAsync();
        _ = context.ChangeTracker.Entries().Count();
        (int expectedObservation, int actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesHistoryEntriesOpponentName")]
    [DataRow("MatchesHistoryEntriesOpponentName2")]
    [DataRow("MatchesHistoryEntriesStoneColor")]
    [DataRow("MatchesHistoryEntriesOpponentStoneColor")]
    [DataRow("MatchesHistoryEntriesResult")]
    [DataRow("MatchesHistoryEntriesPlayedAtUnixMilliseconds")]
    [DataRow("MatchesUnauthorizedStatusCode")]
    [DataRow("MatchesGuestStatusCode")]
    [DataRow("MatchesContextGamePlayersCountAsync")]
    [DataRow("MatchesContextChangeTrackerEntriesCount")]
    public async Task ListGamesByPlayer_SqlServer_MatchesExpectedValues5Async(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        long[] expectedIds = await SeedAsync(database);
        await using WebApplication app = await StartServerAsync(database.ConnectionString);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.GameHistory.GameHistoryClient(channel);
        await using AtariGoDbContext context = database.CreateContext();
        int playerCount = await context.GamePlayers.CountAsync();
        string[] results = await context.GamePlayers.OrderBy(
            player => player.GamePlayerId).Select(player => player.Result).ToArrayAsync();
        ListGamesByPlayerResponse history = await ReadAsync(client, "host");
        ListGamesByPlayerResponse empty = await ReadAsync(client, "other");
        RpcException unauthorized = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException guest = await ExceptionRecorder.RecordAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);
        _ = history.Entries.Select(entry => entry.GameId).ToArray();
        observations["MatchesHistoryEntriesOpponentName"] = (
            (object? )("Guest-Rival"),
            (object? )(history.Entries[0].OpponentName));
        observations["MatchesHistoryEntriesOpponentName2"] = (
            (object? )("RegisteredRival"),
            (object? )(history.Entries[1].OpponentName));
        observations["MatchesHistoryEntriesStoneColor"] = (
            (object? )("Black"),
            (object? )(history.Entries[0].StoneColor));
        observations["MatchesHistoryEntriesOpponentStoneColor"] = (
            (object? )("White"),
            (object? )(history.Entries[0].OpponentStoneColor));
        observations["MatchesHistoryEntriesResult"] = (
            (object? )("Surrendered"),
            (object? )(history.Entries[0].Result));
        observations["MatchesHistoryEntriesPlayedAtUnixMilliseconds"] = (
            (object? )(history.Entries[0].PlayedAtUnixMilliseconds),
            (object? )(history.Entries[1].PlayedAtUnixMilliseconds));
        observations["MatchesUnauthorizedStatusCode"] = (
            (object? )(StatusCode.Unauthenticated),
            (object? )(unauthorized.StatusCode));
        observations["MatchesGuestStatusCode"] = (
            (object? )(StatusCode.Unauthenticated),
            (object? )(guest.StatusCode));
        observations["MatchesContextGamePlayersCountAsync"] = (
            (object? )(playerCount),
            (object? )(await context.GamePlayers.CountAsync()));
        _ = await context.GamePlayers.OrderBy(
            player => player.GamePlayerId).Select(player => player.Result).ToArrayAsync();
        observations["MatchesContextChangeTrackerEntriesCount"] = (
            (object? )(0),
            (object? )(context.ChangeTracker.Entries().Count()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ListGamesByPlayer_IncompleteSummary_ThrowsAsyncReadAsyncClientHostAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await SeedAsync(database);
        await using AtariGoDbContext context = database.CreateContext();
        GamePlayer rival = await context.GamePlayers.OrderByDescending(
            player => player.GamePlayerId).FirstAsync(
            player => player.UserId == null && player.Game.GamePlayers.Any(
                owner => owner.UserId == 1));
        context.GamePlayers.Remove(rival);
        await context.SaveChangesAsync();
        await using WebApplication app = await StartServerAsync(database.ConnectionString);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.GameHistory.GameHistoryClient(channel);
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => ReadAsync(client, "host"));
    }


    [TestMethod]
    [DataRow("MatchesFailureStatusCode")]
    [DataRow("MatchesFailureStatusDetail")]
    public async Task ListGamesByPlayer_IncompleteSummary_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await SeedAsync(database);
        await using AtariGoDbContext context = database.CreateContext();
        GamePlayer rival = await context.GamePlayers.OrderByDescending(
            player => player.GamePlayerId).FirstAsync(
            player => player.UserId == null && player.Game.GamePlayers.Any(
                owner => owner.UserId == 1));
        context.GamePlayers.Remove(rival);
        await context.SaveChangesAsync();
        await using WebApplication app = await StartServerAsync(database.ConnectionString);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.GameHistory.GameHistoryClient(channel);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => ReadAsync(client, "host"));
        observations["MatchesFailureStatusCode"] = (
            (object? )(StatusCode.Internal),
            (object? )(failure.StatusCode));
        observations["MatchesFailureStatusDetail"] = (
            (object? )("The game history is unavailable."),
            (object? )(failure.Status.Detail));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static Task<ListGamesByPlayerResponse> ReadAsync(
        Contracts.GameHistory.GameHistoryClient client,
        string token)
    {
        return client.ListGamesByPlayerAsync(
            new ListGamesByPlayerRequest(),
            headers: new Metadata { { "authorization", "Bearer " + token } },
            deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync;
    }


    private static async Task<WebApplication> StartServerAsync(string connectionString)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(
            options => options.Listen(
                IPAddress.Loopback,
                DynamicPort,
                endpoint => endpoint.Protocols = HttpProtocols.Http2));
        builder.Services.AddGrpc();
        builder.Services.AddDbContext<AtariGoDbContext>(
            options => options.UseSqlServer(connectionString));
        builder.Services.AddScoped<ISessionService, TestRoomSessionService>();
        builder.Services.AddScoped<IGameHistoryService, GameHistoryService>();
        WebApplication app = builder.Build();
        app.MapGrpcService<GameHistoryGrpcService>();
        await app.StartAsync();
        return app;
    }


    private static async Task<long[]> SeedAsync(SqlServerTestDatabase database)
    {
        await using AtariGoDbContext context = database.CreateContext();
        context.Users.Add(CreateUser("Owner"));
        context.Users.Add(CreateUser("RegisteredRival"));
        context.Users.Add(CreateUser("NoGames"));
        await context.SaveChangesAsync();
        var games = new List<Game>();
        for (int index = 0; index < 22; index++)
        {
            games.Add(CreateGame(index, 1));
        }

        context.Games.AddRange(games);
        context.Games.Add(CreateGame(99, 2));
        await context.SaveChangesAsync();
        return games.OrderByDescending(
            game => game.StartedAt ?? game.GamePlayers.First().JoinedAt).ThenByDescending(
                game => game.GameId).Take(20).Select(game => game.GameId).ToArray();
    }


    private static User CreateUser(string name)
    {
        return new User
        {
            UserName = name,
            Email = name + "@example.test",
            State = "Active",
            RegistrationDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };
    }


    private static Game CreateGame(int index, int ownerId)
    {
        DateTime date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(index / 2);
        bool isGuest = index % 2 != 0;
        var game = new Game
        {
            GameType = isGuest ? "Public" : "Private",
            State = "Completed",
            EndReason = "Surrender",
            StartedAt = index == 21 ? null : date,
            GameConfiguration = new GameConfiguration
            {
                CaptureGoal = 1,
                TurnTimeSeconds = 30
            }
        };
        if (!isGuest)
        {
            game.Room = new Room
            {
                CreatorId = ownerId,
                InvitationCode = "H" + index.ToString("D5"),
                State = "Active",
                CreatedAt = date
            };
        }

        game.GamePlayers.Add(
            new GamePlayer {
                UserId = ownerId,
                StoneColor = "Black",
                TurnOrder = 1,
                JoinedAt = date,
                Result = "Surrendered" });
        game.GamePlayers.Add(
            new GamePlayer {
                UserId = isGuest ? null : 2,
                GuestIdentityId = isGuest ? Guid.NewGuid() : null,
                GuestName = isGuest ? "Guest-Rival" : null,
                StoneColor = "White",
                TurnOrder = 2,
                JoinedAt = date,
                Result = "Won" });
        return game;
    }
}