using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Games.Application.History;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Application.History;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed class GameHistoryServiceTests
{
    private const int OwnerId = 1;
    private const int RegisteredRivalId = 2;
    private const int PlayerWithoutGamesId = 3;
    private const int DefaultOwnedGameCount = 2;
    private const int ExtraHistoryGames = 2;
    private const int GamesPerDate = 2;
    private const int FirstTurnOrder = 1;
    private const int SecondTurnOrder = 2;
    private const int CaptureGoal = 1;
    private const int ExpectedOpponentCount = 1;
    private const int TurnTimeSeconds = 30;
    private const int UnrelatedGameIndex = 99;
    private static readonly DateTime firstPlayedAtUtc = new DateTime(
        2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public async Task ListGamesByPlayerAsync_MixedHistory_ReturnsLatestOwnedGamesInOrderAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        IReadOnlyList<Game> games = await SeedAsync(database,
            GameHistoryService.MaximumHistoryEntries + ExtraHistoryGames);
        long[] expected = games.Skip(ExtraHistoryGames).Reverse().Select(game => game.GameId)
            .ToArray();
        await using AtariGoDbContext context = database.CreateContext();
        GameHistoryService service = new GameHistoryService(context);

        IReadOnlyList<GameHistoryEntry> history = await service.ListGamesByPlayerAsync(
            new SessionIdentity(OwnerId, "Owner"), CancellationToken.None);

        Assert.AreSequenceEqual(expected, history.Select(entry => entry.GameId));
    }

    [TestMethod]
    public async Task ListGamesByPlayerAsync_GuestAndRegisteredRivals_ProjectsSummariesAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        IReadOnlyList<Game> games = await SeedAsync(database);
        GameHistoryEntry[] expected =
        {
            CreateExpectedEntry(games[1].GameId, "Guest-Rival"),
            CreateExpectedEntry(games[0].GameId, "RegisteredRival")
        };
        await using AtariGoDbContext context = database.CreateContext();
        GameHistoryService service = new GameHistoryService(context);

        IReadOnlyList<GameHistoryEntry> history = await service.ListGamesByPlayerAsync(
            new SessionIdentity(OwnerId, "Owner"), CancellationToken.None);

        Assert.AreSequenceEqual(expected, history);
    }

    [TestMethod]
    public async Task ListGamesByPlayerAsync_OnlyOtherPlayersHaveGames_ReturnsEmptyHistoryAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await SeedAsync(database);
        await using AtariGoDbContext context = database.CreateContext();
        GameHistoryService service = new GameHistoryService(context);

        IReadOnlyList<GameHistoryEntry> history = await service.ListGamesByPlayerAsync(
            new SessionIdentity(PlayerWithoutGamesId, "NoGames"), CancellationToken.None);

        Assert.IsEmpty(history);
    }

    [TestMethod]
    public async Task ListGamesByPlayerAsync_MissingOpponent_RejectsIncompleteSummaryAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await SeedAsync(database, includeOpponents: false);
        await using AtariGoDbContext context = database.CreateContext();
        GameHistoryService service = new GameHistoryService(context);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ListGamesByPlayerAsync(
            new SessionIdentity(OwnerId, "Owner"), CancellationToken.None));
    }

    private static async Task<IReadOnlyList<Game>> SeedAsync(
        SqlServerTestDatabase database, int count = DefaultOwnedGameCount,
        bool includeOpponents = true)
    {
        await using AtariGoDbContext context = database.CreateContext();
        context.Users.Add(CreateUser("Owner"));
        context.Users.Add(CreateUser("RegisteredRival"));
        context.Users.Add(CreateUser("NoGames"));
        await context.SaveChangesAsync();
        List<Game> games = new List<Game>();
        for (int index = 0; index < count; index++)
        {
            Game game = CreateGame(index, OwnerId);
            if (index == count - 1)
            {
                game.StartedAt = null;
            }
            if (!includeOpponents)
            {
                game.GamePlayers.Remove(game.GamePlayers.Last());
            }
            games.Add(game);
        }
        context.Games.AddRange(games);
        context.Games.Add(CreateGame(UnrelatedGameIndex, RegisteredRivalId));
        await context.SaveChangesAsync();
        return games;
    }

    private static GameHistoryEntry CreateExpectedEntry(long gameId, string opponentName)
    {
        return new GameHistoryEntry
        {
            GameId = gameId,
            PlayedAtUtc = firstPlayedAtUtc,
            OpponentName = opponentName,
            Result = DatabaseValues.GamePlayerResults.Surrendered,
            StoneColor = DatabaseValues.StoneColors.Black,
            OpponentStoneColor = DatabaseValues.StoneColors.White,
            State = DatabaseValues.GameStates.Completed,
            OpponentCount = ExpectedOpponentCount
        };
    }

    private static User CreateUser(string name)
    {
        return new User
        {
            UserName = name,
            Email = name + "@example.test",
            State = DatabaseValues.AccountStates.Active,
            RegistrationDate = firstPlayedAtUtc
        };
    }

    private static Game CreateGame(int index, int ownerId)
    {
        DateTime date = firstPlayedAtUtc.AddDays(index / GamesPerDate);
        bool isGuest = index % GamesPerDate != 0;
        Game game = new Game
        {
            GameType = DatabaseValues.GameTypes.Public,
            State = DatabaseValues.GameStates.Completed,
            EndReason = DatabaseValues.GameEndReasons.Surrender,
            StartedAt = date,
            GameConfiguration = new GameConfiguration
            {
                CaptureGoal = CaptureGoal, TurnTimeSeconds = TurnTimeSeconds
            }
        };
        game.GamePlayers.Add(new GamePlayer
        {
            UserId = ownerId,
            StoneColor = DatabaseValues.StoneColors.Black,
            TurnOrder = FirstTurnOrder,
            JoinedAt = date,
            Result = DatabaseValues.GamePlayerResults.Surrendered
        });
        game.GamePlayers.Add(new GamePlayer
        {
            UserId = isGuest ? null : RegisteredRivalId,
            GuestIdentityId = isGuest ? Guid.NewGuid() : null,
            GuestName = isGuest ? "Guest-Rival" : null,
            StoneColor = DatabaseValues.StoneColors.White,
            TurnOrder = SecondTurnOrder,
            JoinedAt = date,
            Result = DatabaseValues.GamePlayerResults.Won
        });
        return game;
    }
}
