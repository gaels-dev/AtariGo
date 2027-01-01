using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Data;
using AtariGo.Server.Features.Leaderboard.Application;
using AtariGo.Server.Features.Profiles.Application;

namespace AtariGo.Server.Tests.Features.Profiles.Application;

[TestClass]
[TestCategory("Integration")]
public sealed class ProfileServiceTests
{
    private const int PlayerId = 1;
    private const int InitialWins = 1;
    private const int ExistingGameCount = 2;
    private const int UpdatedAvatar = 4;
    private const int RankingAvatar = 5;
    private const int FirstLockedAvatar = DatabaseValues.AvatarIds.InitialUnlockedMaximum + 1;
    private const int NextLockedAvatar = FirstLockedAvatar + 1;
    private const int UnlockWins = DatabaseValues.AvatarIds.WinsPerUnlock;
    private const int RankingLimit = 10;
    private const string OriginalName = "PlayerOne";
    private const string ExistingName = "PlayerTwo";
    private const string UpdatedName = "NewName";
    private const string PlayerEmail = "first@example.test";

    [TestMethod]
    public async Task GetAsync_CompletedGames_ReturnsProfileWithCompletedWinsAsync()
    {
        await using SqliteConnection connection = await CreateDatabaseAsync(UnlockWins);
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        UserProfileSnapshot expected = CreateSnapshot(OriginalName,
            DatabaseValues.AvatarIds.Default, UnlockWins);

        UserProfileSnapshot? profile = await service.GetAsync(PlayerId, CancellationToken.None);

        Assert.AreEqual(expected, profile);
    }

    [TestMethod]
    public async Task UpdateAsync_ValidProfile_ReturnsUpdatedAsync()
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        ProfileUpdateInput input = new ProfileUpdateInput(PlayerId, UpdatedName, UpdatedAvatar);

        ProfileUpdateResult result = await service.UpdateAsync(input, CancellationToken.None);

        Assert.AreEqual(ProfileUpdateStatus.Updated, result.Status);
    }

    [TestMethod]
    public async Task UpdateAsync_PaddedName_PersistsNormalizedProfileAsync()
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        ProfileUpdateInput input = new ProfileUpdateInput(PlayerId,
            "  " + UpdatedName + "  ", UpdatedAvatar);
        UserProfileSnapshot expected = CreateSnapshot(UpdatedName, UpdatedAvatar);

        await service.UpdateAsync(input, CancellationToken.None);
        await using AtariGoDbContext verification = CreateContext(connection);
        UserProfileSnapshot? saved = await new ProfileService(verification, TimeProvider.System)
            .GetAsync(PlayerId, CancellationToken.None);

        Assert.AreEqual(expected, saved);
    }

    [TestMethod]
    public async Task UpdateAsync_ExistingName_ReturnsUserNameTakenAsync()
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        ProfileUpdateInput input = new ProfileUpdateInput(PlayerId, ExistingName, UpdatedAvatar);

        ProfileUpdateResult result = await service.UpdateAsync(input, CancellationToken.None);

        Assert.AreEqual(ProfileUpdateStatus.UserNameTaken, result.Status);
    }

    [TestMethod]
    public async Task UpdateAsync_ExistingName_PreservesStoredProfileAsync()
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        ProfileUpdateInput input = new ProfileUpdateInput(PlayerId, ExistingName, UpdatedAvatar);
        UserProfileSnapshot expected = CreateSnapshot(OriginalName,
            DatabaseValues.AvatarIds.Default);

        await service.UpdateAsync(input, CancellationToken.None);
        await using AtariGoDbContext verification = CreateContext(connection);
        UserProfileSnapshot? saved = await new ProfileService(verification, TimeProvider.System)
            .GetAsync(PlayerId, CancellationToken.None);

        Assert.AreEqual(expected, saved);
    }

    [TestMethod]
    [DataRow(InitialWins, FirstLockedAvatar, ProfileUpdateStatus.AvatarLocked)]
    [DataRow(UnlockWins, FirstLockedAvatar, ProfileUpdateStatus.Updated)]
    [DataRow(UnlockWins, NextLockedAvatar, ProfileUpdateStatus.AvatarLocked)]
    public async Task UpdateAsync_AvatarWinRequirement_ReturnsExpectedStatusAsync(
        int completedWins, int avatarId, ProfileUpdateStatus expected)
    {
        await using SqliteConnection connection = await CreateDatabaseAsync(completedWins);
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        ProfileUpdateInput input = new ProfileUpdateInput(PlayerId, UpdatedName, avatarId);

        ProfileUpdateResult result = await service.UpdateAsync(input, CancellationToken.None);

        Assert.AreEqual(expected, result.Status);
    }

    [TestMethod]
    public async Task UpdateAsync_NextAvatarLocked_PreservesUnlockedProfileAsync()
    {
        await using SqliteConnection connection = await CreateDatabaseAsync(UnlockWins);
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        await service.UpdateAsync(new ProfileUpdateInput(PlayerId, UpdatedName, FirstLockedAvatar),
            CancellationToken.None);
        UserProfileSnapshot expected = CreateSnapshot(UpdatedName, FirstLockedAvatar, UnlockWins);

        await service.UpdateAsync(new ProfileUpdateInput(PlayerId, UpdatedName, NextLockedAvatar),
            CancellationToken.None);
        await using AtariGoDbContext verification = CreateContext(connection);
        UserProfileSnapshot? saved = await new ProfileService(verification, TimeProvider.System)
            .GetAsync(PlayerId, CancellationToken.None);

        Assert.AreEqual(expected, saved);
    }

    [TestMethod]
    public async Task GetTopPlayersAsync_UpdatedAvatar_ReturnsUpdatedRankingAsync()
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService profile = new ProfileService(context, TimeProvider.System);
        await profile.UpdateAsync(new ProfileUpdateInput(PlayerId, OriginalName, RankingAvatar),
            CancellationToken.None);
        await using AtariGoDbContext verification = CreateContext(connection);
        LeaderboardService leaderboard = new LeaderboardService(verification);
        PlayerLeaderboardEntry[] expected =
        {
            new PlayerLeaderboardEntry(OriginalName, InitialWins, RankingAvatar)
        };

        IReadOnlyList<PlayerLeaderboardEntry> entries = await leaderboard.GetTopPlayersAsync(
            RankingLimit, CancellationToken.None);

        Assert.AreSequenceEqual(expected, entries);
    }

    private static UserProfileSnapshot CreateSnapshot(
        string userName, int avatarId, int wins = InitialWins)
    {
        return new UserProfileSnapshot(userName, PlayerEmail) { Wins = wins, AvatarId = avatarId };
    }

    private static AtariGoDbContext CreateContext(SqliteConnection connection)
    {
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>()
            .UseSqlite(connection).Options;
        return new AtariGoDbContext(options);
    }

    private static async Task<SqliteConnection> CreateDatabaseAsync(int completedWins = InitialWins)
    {
        SqliteConnection connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TABLE Users (
                UserId INTEGER PRIMARY KEY, UserName TEXT NOT NULL UNIQUE,
                Email TEXT NOT NULL, State TEXT NOT NULL,
                RegistrationDate TEXT NOT NULL, LastUpdate TEXT NULL);
            CREATE TABLE Profiles (
                UserId INTEGER PRIMARY KEY, AvatarId INTEGER NOT NULL,
                Description TEXT NULL, LastUpdate TEXT NULL);
            CREATE TABLE Games (GameId INTEGER PRIMARY KEY, State TEXT NOT NULL);
            CREATE TABLE GamePlayers (
                GamePlayerId INTEGER PRIMARY KEY, GameId INTEGER NOT NULL,
                UserId INTEGER NULL, Result TEXT NOT NULL);
            INSERT INTO Users VALUES
                (1, 'PlayerOne', 'first@example.test', 'Active', '2026-01-01', NULL),
                (2, 'PlayerTwo', 'second@example.test', 'Active', '2026-01-01', NULL);
            INSERT INTO Profiles VALUES (1, 1, NULL, NULL), (2, 1, NULL, NULL);
            INSERT INTO Games VALUES (1, 'Completed'), (2, 'InProgress');
            INSERT INTO GamePlayers VALUES
                (1, 1, 1, 'Won'), (2, 2, 1, 'Won');
            """);
        for (int win = InitialWins; win < completedWins; win++)
        {
            int gameId = ExistingGameCount + win;
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO Games VALUES ({gameId}, 'Completed')");
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO GamePlayers VALUES ({gameId}, {gameId}, {PlayerId}, 'Won')");
        }
        return connection;
    }
}
