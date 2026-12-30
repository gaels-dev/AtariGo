using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Tests.Support;
using AtariGo.Server.Features.Moderation.Application.Reports;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Features.Moderation.Application.Reports;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed partial class ReportServiceTests
{
    private const int ReporterCount = 6;

    [TestMethod]
    [DataRow(ReportSubmissionCategory.Chat, 25, "ChatMute")]
    [DataRow(ReportSubmissionCategory.Inactivity, 1, "TemporarySuspension")]
    [DataRow(ReportSubmissionCategory.Manipulation, 1, "TemporarySuspension")]
    public async Task SubmitReportAsync_DistinctGroups_CreateFixedSanctionsAsync(
        ReportSubmissionCategory category,
        int groupDelayHours,
        string expectedType)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, _, List<Game> games) = await SeedAsync(context);
        ManualTimeProvider time = new ManualTimeProvider();
        ReportService service = new ReportService(context, time);
        for (int index = 0; index < ReporterCount; index++)
        {
            if (index == 3)
            {
                time.Advance(TimeSpan.FromHours(groupDelayHours));
            }

            await SubmitGameReportAsync(service, games[index], category);
        }

        List<Sanction> sanctions = await context.Sanctions.AsNoTracking().Where(
            sanction => sanction.UserId == target.UserId && sanction
                .SanctionType == expectedType).OrderBy(
                sanction => sanction.TriggeringReportId).ToListAsync();

        Assert.AreSequenceEqual(
            new[] { 24d, 24d },
            sanctions.Select(
                sanction => (sanction.EndsAt - sanction.StartedAt).TotalHours).ToArray());
    }

    [TestMethod]
    public async Task SubmitReportAsync_DuplicateGameAndActiveMute_AreRejected()
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        for (int index = 0; index < 3; index++)
        {
            await service.SubmitReportAsync(
                new SessionIdentity(reporters[index].UserId, reporters[index].UserName),
                new SubmitReportCommand(games[index].GameId, ReportSubmissionCategory.Chat, null),
                CancellationToken.None);
        }

        // Act
        ReportSubmissionResult duplicate = await service.SubmitReportAsync(
            new SessionIdentity(reporters[0].UserId, reporters[0].UserName),
            new SubmitReportCommand(games[0].GameId, ReportSubmissionCategory.Chat, null),
            CancellationToken.None);
        ReportSubmissionResult muted = await service.SubmitReportAsync(
            new SessionIdentity(reporters[3].UserId, reporters[3].UserName),
            new SubmitReportCommand(games[3].GameId, ReportSubmissionCategory.Chat, null),
            CancellationToken.None);

        // Assert
        Assert.AreEqual(ReportSubmissionStatus.AlreadyReported, duplicate.Status);
        Assert.AreEqual(ReportSubmissionStatus.ChatMuted, muted.Status);
        Assert.AreEqual(3, await context.Reports.CountAsync());
        Assert.AreEqual(1, await context.Sanctions.CountAsync());
        AccountSanctionService access = new AccountSanctionService(
            context, TimeProvider.System);
        Assert.IsFalse(await access.HasActiveSuspensionAsync(
            target.UserId, CancellationToken.None));
    }

    [TestMethod]
    public async Task SubmitReportAsync_NewGroupAfterThirtyDays_KeepsExpectedSanctionsCountAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ManualTimeProvider time = new ManualTimeProvider();
        ReportService service = new ReportService(context, time);
        for (int index = 0; index < ReporterCount; index++)
        {
            if (index == 3)
            {
                time.Advance(TimeSpan.FromDays(31));
            }

            await service.SubmitReportAsync(
                new SessionIdentity(reporters[index].UserId, reporters[index].UserName),
                new SubmitReportCommand(
                    games[index].GameId,
                    ReportSubmissionCategory.Inactivity,
                    null),
                CancellationToken.None);
        }

        List<Sanction> sanctions = await context.Sanctions.AsNoTracking().OrderBy(
            sanction => sanction.StartedAt).ToListAsync();

        Assert.HasCount(2, sanctions);
    }

    [TestMethod]
    public async Task
    SubmitReportAsync_NewGroupAfterThirtyDays_PreservesExpectedSanctionsFirstThresholdAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ManualTimeProvider time = new ManualTimeProvider();
        ReportService service = new ReportService(context, time);
        for (int index = 0; index < ReporterCount; index++)
        {
            if (index == 3)
            {
                time.Advance(TimeSpan.FromDays(31));
            }

            await service.SubmitReportAsync(
                new SessionIdentity(reporters[index].UserId, reporters[index].UserName),
                new SubmitReportCommand(
                    games[index].GameId,
                    ReportSubmissionCategory.Inactivity,
                    null),
                CancellationToken.None);
        }

        List<Sanction> sanctions = await context.Sanctions.AsNoTracking().OrderBy(
            sanction => sanction.StartedAt).ToListAsync();

        Assert.AreEqual(3, sanctions[0].Threshold);
    }

    [TestMethod]
    public async Task
    SubmitReport_NewGroupAfterThirtyDays_PreservesExpectedSanctionsSecondThresholdAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ManualTimeProvider time = new ManualTimeProvider();
        ReportService service = new ReportService(context, time);
        for (int index = 0; index < ReporterCount; index++)
        {
            if (index == 3)
            {
                time.Advance(TimeSpan.FromDays(31));
            }

            await service.SubmitReportAsync(
                new SessionIdentity(reporters[index].UserId, reporters[index].UserName),
                new SubmitReportCommand(
                    games[index].GameId,
                    ReportSubmissionCategory.Inactivity,
                    null),
                CancellationToken.None);
        }

        List<Sanction> sanctions = await context.Sanctions.AsNoTracking().OrderBy(
            sanction => sanction.StartedAt).ToListAsync();

        Assert.AreEqual(3, sanctions[1].Threshold);
    }

    [TestMethod]
    public async Task
    SubmitReportAsync_NewGroupAfterThirtyDays_IsGreaterThanSanctionsStartedAtAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ManualTimeProvider time = new ManualTimeProvider();
        ReportService service = new ReportService(context, time);
        for (int index = 0; index < ReporterCount; index++)
        {
            if (index == 3)
            {
                time.Advance(TimeSpan.FromDays(31));
            }

            await service.SubmitReportAsync(
                new SessionIdentity(reporters[index].UserId, reporters[index].UserName),
                new SubmitReportCommand(
                    games[index].GameId,
                    ReportSubmissionCategory.Inactivity,
                    null),
                CancellationToken.None);
        }

        List<Sanction> sanctions = await context.Sanctions.AsNoTracking().OrderBy(
            sanction => sanction.StartedAt).ToListAsync();

        Assert.IsGreaterThan(sanctions[0].EndsAt, sanctions[1].StartedAt);
    }

    [TestMethod]
    public async Task SubmitReportAsync_PreviousLaterEnd_PreservesLaterExpirationAsync()
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        for (int index = 0; index < 3; index++)
        {
            await SubmitGameReportAsync(service, games[index], ReportSubmissionCategory.Inactivity);
        }
        Sanction previous = await context.Sanctions.SingleAsync();
        DateTime laterEnd = previous.StartedAt.AddDays(7);
        previous.EndsAt = laterEnd;
        previous.Threshold = 9;
        await context.SaveChangesAsync();
        for (int index = 3; index < 5; index++)
        {
            await SubmitGameReportAsync(service, games[index], ReportSubmissionCategory.Inactivity);
        }

        // Act
        await SubmitGameReportAsync(service, games[5], ReportSubmissionCategory.Inactivity);

        // Assert
        Sanction latest = await context.Sanctions.AsNoTracking()
            .SingleAsync(sanction => sanction.Threshold == 3);
        Assert.AreEqual(laterEnd, latest.EndsAt);
    }

    private static async Task<(User Target, List<User> Reporters, List<Game> Games)> SeedAsync(
        AtariGoDbContext context)
    {
        DateTime now = DateTime.UtcNow;
        User target = new User
        {
            UserName = "Target", Email = "target@example.test",
            State = "Active", RegistrationDate = now
        };
        List<User> reporters = new List<User>();
        List<Game> games = new List<Game>();
        for (int index = 0; index < ReporterCount; index++)
        {
            User reporter = new User
            {
                UserName = "Reporter" + index,
                Email = "reporter" + index + "@example.test",
                State = "Active", RegistrationDate = now
            };
            reporters.Add(reporter);
            games.Add(CreateReportableGame(reporter, target));
        }
        context.Games.AddRange(games);
        await context.SaveChangesAsync();
        return (target, reporters, games);
    }

    private static Game CreateReportableGame(User reporter, User target)
    {
        DateTime now = DateTime.UtcNow;
        Game game = new Game
        {
            GameConfiguration = new GameConfiguration
            {
                CaptureGoal = 1, GameTimeSeconds = 600, TurnTimeSeconds = 30
            },
            GameType = "Public", State = "InProgress", StartedAt = now
        };
        game.GamePlayers.Add(new GamePlayer
        {
            User = reporter, StoneColor = "Black", TurnOrder = 1,
            Result = "Pending", JoinedAt = now
        });
        game.GamePlayers.Add(new GamePlayer
        {
            User = target, StoneColor = "White", TurnOrder = 2,
            Result = "Pending", JoinedAt = now
        });
        return game;
    }

    private static Task<ReportSubmissionResult> SubmitGameReportAsync(ReportService service,
        Game game, ReportSubmissionCategory category)
    {
        User reporter = game.GamePlayers.Single(player => player.TurnOrder == 1).User!;
        SessionIdentity identity = new SessionIdentity(reporter.UserId, reporter.UserName);
        SubmitReportCommand command = new SubmitReportCommand(game.GameId, category, null);
        return service.SubmitReportAsync(identity, command, CancellationToken.None);
    }
}
