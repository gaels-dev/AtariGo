using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using AtariGo.Server.Application.Leaderboard;
using AtariGo.Server.Application.Profile;
using AtariGo.Server.Data;

namespace AtariGo.Server.Tests.Profile;
[TestClass]
[TestCategory("Integration")]
public sealed class ProfileServiceTests
{
    [TestMethod]
    public async Task GetAsync_CompletedGames_HasProfileAsync()
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        UserProfileSnapshot? profile = await service.GetAsync(1, CancellationToken.None);
        Assert.IsNotNull(profile);
    }


    [TestMethod]
    [DataRow("MatchesProfileUserName")]
    [DataRow("MatchesProfileEmail")]
    [DataRow("MatchesProfileWins")]
    [DataRow("MatchesProfileAvatarId")]
    public async Task GetAsync_CompletedGames_MatchesExpectedValuesAsync(string observationName)
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        UserProfileSnapshot? profile = await service.GetAsync(1, CancellationToken.None);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesProfileUserName" => ((object? )("PlayerOne"), (object? )(profile!.UserName)),
            "MatchesProfileEmail" => ((object? )("first@example.test"), (object? )(profile!.Email)),
            "MatchesProfileWins" => ((object? )(1), (object? )(profile!.Wins)),
            "MatchesProfileAvatarId" => ((object? )(1), (object? )(profile!.AvatarId)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesResultStatus")]
    [DataRow("MatchesSavedUserName")]
    [DataRow("MatchesSavedAvatarId")]
    [DataRow("MatchesSavedEmail")]
    public async Task UpdateAsync_ValidProfile_MatchesExpectedValuesAsync(string observationName)
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        ProfileUpdateInput input = new ProfileUpdateInput(1, "  NewName  ", 4);
        ProfileUpdateResult result = await service.UpdateAsync(input, CancellationToken.None);
        await using AtariGoDbContext verifyContext = CreateContext(connection);
        UserProfileSnapshot? saved = await new ProfileService(
            verifyContext,
            TimeProvider.System).GetAsync(1, CancellationToken.None);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesResultStatus" => (
                (object? )(ProfileUpdateStatus.Updated),
                (object? )(result.Status)),
            "MatchesSavedUserName" => ((object? )("NewName"), (object? )(saved!.UserName)),
            "MatchesSavedAvatarId" => ((object? )(4), (object? )(saved!.AvatarId)),
            "MatchesSavedEmail" => ((object? )("first@example.test"), (object? )(saved!.Email)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task UpdateAsync_ValidProfile_HasSavedAsync()
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        ProfileUpdateInput input = new ProfileUpdateInput(1, "  NewName  ", 4);
        ProfileUpdateResult result = await service.UpdateAsync(input, CancellationToken.None);
        await using AtariGoDbContext verifyContext = CreateContext(connection);
        UserProfileSnapshot? saved = await new ProfileService(
            verifyContext,
            TimeProvider.System).GetAsync(1, CancellationToken.None);
        Assert.IsNotNull(saved);
    }


    [TestMethod]
    [DataRow("MatchesReservedStatus")]
    [DataRow("MatchesTakenStatus")]
    [DataRow("MatchesInvalidAvatarStatus")]
    [DataRow("MatchesSavedUserName")]
    [DataRow("MatchesSavedAvatarId")]
    public async Task UpdateAsync_InvalidOrTakenName_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        ProfileUpdateResult reserved = await service.UpdateAsync(
            new ProfileUpdateInput(1, "Guest-Test", 2),
            CancellationToken.None);
        ProfileUpdateResult taken = await service.UpdateAsync(
            new ProfileUpdateInput(1, "PlayerTwo", 2),
            CancellationToken.None);
        ProfileUpdateResult invalidAvatar = await service.UpdateAsync(
            new ProfileUpdateInput(1, "NewName", 21),
            CancellationToken.None);
        UserProfileSnapshot? saved = await service.GetAsync(1, CancellationToken.None);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesReservedStatus" => (
                (object? )(ProfileUpdateStatus.InvalidUserName),
                (object? )(reserved.Status)),
            "MatchesTakenStatus" => (
                (object? )(ProfileUpdateStatus.UserNameTaken),
                (object? )(taken.Status)),
            "MatchesInvalidAvatarStatus" => (
                (object? )(ProfileUpdateStatus.InvalidAvatar),
                (object? )(invalidAvatar.Status)),
            "MatchesSavedUserName" => ((object? )("PlayerOne"), (object? )(saved!.UserName)),
            "MatchesSavedAvatarId" => ((object? )(1), (object? )(saved!.AvatarId)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task UpdateAsync_InvalidOrTakenName_HasSavedAsync()
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        ProfileUpdateResult reserved = await service.UpdateAsync(
            new ProfileUpdateInput(1, "Guest-Test", 2),
            CancellationToken.None);
        ProfileUpdateResult taken = await service.UpdateAsync(
            new ProfileUpdateInput(1, "PlayerTwo", 2),
            CancellationToken.None);
        ProfileUpdateResult invalidAvatar = await service.UpdateAsync(
            new ProfileUpdateInput(1, "NewName", 21),
            CancellationToken.None);
        UserProfileSnapshot? saved = await service.GetAsync(1, CancellationToken.None);
        Assert.IsNotNull(saved);
    }


    [TestMethod]
    [DataRow("MatchesLockedStatus")]
    [DataRow("MatchesUnlockedStatus")]
    [DataRow("MatchesNextLockedStatus")]
    [DataRow("MatchesSavedUserName")]
    [DataRow("MatchesSavedAvatarId")]
    [DataRow("MatchesSavedWins")]
    public async Task UpdateAsync_LockedAvatar_MatchesExpectedValuesAsync(string observationName)
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        ProfileUpdateResult locked = await service.UpdateAsync(
            new ProfileUpdateInput(1, "NewName", 6),
            CancellationToken.None);
        for (int gameId = 3; gameId <= 6; gameId++)
        {
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO Games VALUES ({gameId}, 'Completed')");
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO GamePlayers VALUES ({gameId}, {gameId}, 1, 'Won')");
        }

        ProfileUpdateResult unlocked = await service.UpdateAsync(
            new ProfileUpdateInput(1, "NewName", 6),
            CancellationToken.None);
        ProfileUpdateResult nextLocked = await service.UpdateAsync(
            new ProfileUpdateInput(1, "NewName", 7),
            CancellationToken.None);
        UserProfileSnapshot? saved = await service.GetAsync(1, CancellationToken.None);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesLockedStatus" => (
                (object? )(ProfileUpdateStatus.AvatarLocked),
                (object? )(locked.Status)),
            "MatchesUnlockedStatus" => (
                (object? )(ProfileUpdateStatus.Updated),
                (object? )(unlocked.Status)),
            "MatchesNextLockedStatus" => (
                (object? )(ProfileUpdateStatus.AvatarLocked),
                (object? )(nextLocked.Status)),
            "MatchesSavedUserName" => ((object? )("NewName"), (object? )(saved!.UserName)),
            "MatchesSavedAvatarId" => ((object? )(6), (object? )(saved!.AvatarId)),
            "MatchesSavedWins" => ((object? )(5), (object? )(saved!.Wins)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task UpdateAsync_LockedAvatar_HasSavedAsync()
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService service = new ProfileService(context, TimeProvider.System);
        ProfileUpdateResult locked = await service.UpdateAsync(
            new ProfileUpdateInput(1, "NewName", 6),
            CancellationToken.None);
        for (int gameId = 3; gameId <= 6; gameId++)
        {
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO Games VALUES ({gameId}, 'Completed')");
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO GamePlayers VALUES ({gameId}, {gameId}, 1, 'Won')");
        }

        ProfileUpdateResult unlocked = await service.UpdateAsync(
            new ProfileUpdateInput(1, "NewName", 6),
            CancellationToken.None);
        ProfileUpdateResult nextLocked = await service.UpdateAsync(
            new ProfileUpdateInput(1, "NewName", 7),
            CancellationToken.None);
        UserProfileSnapshot? saved = await service.GetAsync(1, CancellationToken.None);
        Assert.IsNotNull(saved);
    }


    [TestMethod]
    public async Task GetTopPlayersAsync_UpdatedProfile_HasCountAsync()
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService profile = new ProfileService(context, TimeProvider.System);
        await profile.UpdateAsync(
            new ProfileUpdateInput(1, "PlayerOne", 5),
            CancellationToken.None);
        LeaderboardService leaderboard = new LeaderboardService(context);
        IReadOnlyList<PlayerLeaderboardEntry> entries = await leaderboard.GetTopPlayersAsync(
            10,
            CancellationToken.None);
        Assert.HasCount(1, entries);
    }


    [TestMethod]
    [DataRow("MatchesEntriesAvatarId")]
    [DataRow("MatchesEntriesWins")]
    public async Task GetTopPlayersAsync_UpdatedProfile_MatchesExpectedValuesAsync(
        string observationName)
    {
        await using SqliteConnection connection = await CreateDatabaseAsync();
        await using AtariGoDbContext context = CreateContext(connection);
        ProfileService profile = new ProfileService(context, TimeProvider.System);
        await profile.UpdateAsync(
            new ProfileUpdateInput(1, "PlayerOne", 5),
            CancellationToken.None);
        LeaderboardService leaderboard = new LeaderboardService(context);
        IReadOnlyList<PlayerLeaderboardEntry> entries = await leaderboard.GetTopPlayersAsync(
            10,
            CancellationToken.None);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesEntriesAvatarId" => ((object? )(5), (object? )(entries[0].AvatarId)),
            "MatchesEntriesWins" => ((object? )(1), (object? )(entries[0].Wins)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static AtariGoDbContext CreateContext(SqliteConnection connection)
    {
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlite(
            connection).Options;
        return new AtariGoDbContext(options);
    }


    private static async Task<SqliteConnection> CreateDatabaseAsync()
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
        return connection;
    }
}