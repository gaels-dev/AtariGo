using System.Net;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Server.Tests.Support;
using AtariGo.Server.Features.Games.Transport;
using AtariGo.Contracts;
using AtariGo.Server.Features.Games.Application.History;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Features.Games.Transport.History;

[TestClass]
[TestCategory("Integration")]
public sealed class GameHistoryGrpcServiceTests
{
    private const int DynamicPort = 0;
    private const int RequestTimeoutSeconds = 10;

    [TestMethod]
    public async Task ListGamesByPlayer_SqlServer_ThrowsRpcExceptionAsync()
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

        await Assert.ThrowsAsync<RpcException>(() => ReadAsync(client, "expired"));
    }

    [TestMethod]
    public async Task ListGamesByPlayer_SqlServer_ThrowsRpcExceptionAfterRetryAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));

        await Assert.ThrowsAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);
    }

    [TestMethod]
    public async Task ListGamesByPlayer_SqlServer_PreservesHistoryEntriesSequenceAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException? guest = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);

        Assert.AreSequenceEqual(
            expectedIds,
            history.Entries.Select(entry => entry.GameId).ToArray());
    }

    [TestMethod]
    public async Task ListGamesByPlayer_SqlServer_KeepsExpectedHistoryEntriesCountAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException? guest = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);

        Assert.HasCount(20, history.Entries);
    }

    [TestMethod]
    public async Task
    ListGamesByPlayer_SqlServer_ReturnsGuestRivalHistoryEntriesFirstOpponentNameAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException? guest = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);

        Assert.AreEqual("Guest-Rival", history.Entries[0].OpponentName);
    }

    [TestMethod]
    public async Task
    ListGamesByPlayer_SqlServer_ReturnsRegisteredRivalHistoryEntriesSecondOpponentNameAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException? guest = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);

        Assert.AreEqual("RegisteredRival", history.Entries[1].OpponentName);
    }

    [TestMethod]
    public async Task ListGamesByPlayer_SqlServer_ReturnsBlackHistoryEntriesFirstStoneColorAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException? guest = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);

        Assert.AreEqual("Black", history.Entries[0].StoneColor);
    }

    [TestMethod]
    public async Task
    ListGamesByPlayer_SqlServer_ReturnsWhiteHistoryEntriesFirstOpponentStoneColorAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException? guest = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);

        Assert.AreEqual("White", history.Entries[0].OpponentStoneColor);
    }

    [TestMethod]
    public async Task ListGamesByPlayer_SqlServer_ReturnsSurrenderedHistoryEntriesFirstResultAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException? guest = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);

        Assert.AreEqual("Surrendered", history.Entries[0].Result);
    }

    [TestMethod]
    public async Task
    ListGamesByPlayer_SqlServer_PreservesMatchingGameTimestampsAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException? guest = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);

        Assert.AreEqual(
            history.Entries[0].PlayedAtUnixMilliseconds,
            history.Entries[1].PlayedAtUnixMilliseconds);
    }

    [TestMethod]
    public async Task ListGamesByPlayer_SqlServer_LeavesEmptyEntriesEmptyAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException? guest = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);

        Assert.IsEmpty(empty.Entries);
    }

    [TestMethod]
    public async Task
    ListGamesByPlayer_SqlServer_ReturnsUnauthenticatedUnauthorizedStatusCodeAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException? guest = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);

        Assert.AreEqual(StatusCode.Unauthenticated, unauthorized?.StatusCode);
    }

    [TestMethod]
    public async Task ListGamesByPlayer_SqlServer_ReturnsUnauthenticatedGuestStatusCodeAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException? guest = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);

        Assert.AreEqual(StatusCode.Unauthenticated, guest?.StatusCode);
    }

    [TestMethod]
    public async Task
    ListGamesByPlayer_SqlServer_PreservesExpectedContextGamePlayersCountAsyncAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException? guest = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);

        Assert.AreEqual(playerCount, await context.GamePlayers.CountAsync());
    }

    [TestMethod]
    public async Task
    ListGamesByPlayer_SqlServer_PreservesStoredPlayerResultsAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException? guest = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);

        Assert.AreSequenceEqual(
            results,
            await context.GamePlayers.OrderBy(
                player => player.GamePlayerId).Select(player => player.Result).ToArrayAsync());
    }

    [TestMethod]
    public async Task ListGamesByPlayer_SqlServer_LeavesContextChangeTrackerEntriesEmptyAsync()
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
        RpcException? unauthorized = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => ReadAsync(client, "expired"));
        RpcException? guest = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => client.ListGamesByPlayerAsync(
                new ListGamesByPlayerRequest(),
                headers: new Metadata { { "x-guest-credential", "guest" } },
                deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);
        await context.GamePlayers.OrderBy(
            player => player.GamePlayerId).Select(player => player.Result).ToArrayAsync();

        Assert.IsEmpty(context.ChangeTracker.Entries());
    }

    [TestMethod]
    public async Task ListGamesByPlayer_IncompleteSummary_ReturnsErrorWithoutPartialHistoryAsync()
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await SeedAsync(database);
        await using AtariGoDbContext context = database.CreateContext();
        GamePlayer rival = await context.GamePlayers
            .OrderByDescending(player => player.GamePlayerId)
            .FirstAsync(player => player.UserId == null
                && player.Game.GamePlayers.Any(owner => owner.UserId == 1));
        context.GamePlayers.Remove(rival);
        await context.SaveChangesAsync();
        await using WebApplication app = await StartServerAsync(database.ConnectionString);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.GameHistory.GameHistoryClient(channel);
        // Act
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => ReadAsync(client, "host"));
        // Assert
        Assert.AreEqual(StatusCode.Internal, failure.StatusCode);
        Assert.AreEqual("The game history is unavailable.", failure.Status.Detail);
    }

    private static Task<ListGamesByPlayerResponse> ReadAsync(
        Contracts.GameHistory.GameHistoryClient client, string token)
    {
        return client.ListGamesByPlayerAsync(new ListGamesByPlayerRequest(),
            headers: new Metadata { { "authorization", "Bearer " + token } },
            deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync;
    }

    private static async Task<WebApplication> StartServerAsync(string connectionString)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, DynamicPort,
            endpoint => endpoint.Protocols = HttpProtocols.Http2));
        builder.Services.AddGrpc();
        builder.Services.AddDbContext<AtariGoDbContext>(options =>
            options.UseSqlServer(connectionString));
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
        return games.OrderByDescending(game => game.StartedAt ?? game.GamePlayers.First().JoinedAt)
            .ThenByDescending(game => game.GameId).Take(20).Select(game => game.GameId).ToArray();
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
            GameConfiguration = new GameConfiguration { CaptureGoal = 1, TurnTimeSeconds = 30 }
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
        game.GamePlayers.Add(new GamePlayer
        {
            UserId = ownerId,
            StoneColor = "Black",
            TurnOrder = 1,
            JoinedAt = date,
            Result = "Surrendered"
        });
        game.GamePlayers.Add(new GamePlayer
        {
            UserId = isGuest ? null : 2,
            GuestIdentityId = isGuest ? Guid.NewGuid() : null,
            GuestName = isGuest ? "Guest-Rival" : null,
            StoneColor = "White",
            TurnOrder = 2,
            JoinedAt = date,
            Result = "Won"
        });
        return game;
    }
}
