using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Tests.Support;
using AtariGo.Server.Tests.Features.Moderation.Support;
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
    private const int SingleReporterCount = 1;
    private const int ReportsPerSanction = 3;
    private const int SanctionDurationHours = 24;
    private const int ReportWindowDays = 30;
    private const int OverlappingGroupDelayHours = 1;
    private const int WindowBoundaryOffsetHours = 1;
    private const int ReportSpacingDays = 1;
    private const int ExtendedSuspensionDays = 7;

    [TestMethod]
    public async Task SubmitReportAsync_CompletedGroup_StoresExpectedThresholdAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, _, List<Game> games) = await ModerationTestData.SeedAsync(context, ReportsPerSanction);
        ReportService service = new ReportService(context, TimeProvider.System);

        foreach (Game game in games)
        {
            await SubmitGameReportAsync(service, game, ReportSubmissionCategory.Inactivity);
        }
        Sanction sanction = await context.Sanctions.AsNoTracking().SingleAsync();

        Assert.AreEqual(ReportsPerSanction, sanction.Threshold);
    }

    [TestMethod]
    [DataRow(ReportSubmissionCategory.Chat, SanctionDurationHours + 1,
        DatabaseValues.SanctionTypes.ChatMute)]
    [DataRow(ReportSubmissionCategory.Inactivity, OverlappingGroupDelayHours,
        DatabaseValues.SanctionTypes.TemporarySuspension)]
    [DataRow(ReportSubmissionCategory.Manipulation, OverlappingGroupDelayHours,
        DatabaseValues.SanctionTypes.TemporarySuspension)]
    public async Task SubmitReportAsync_DistinctGroups_CreateFixedSanctionsAsync(
        ReportSubmissionCategory category, int groupDelayHours, string expectedType)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, _, List<Game> games) =
            await ModerationTestData.SeedAsync(context, ReporterCount);
        ManualTimeProvider time = new ManualTimeProvider();
        ReportService service = new ReportService(context, time);
        for (int index = 0; index < ReporterCount; index++)
        {
            if (index == ReportsPerSanction)
            {
                time.Advance(TimeSpan.FromHours(groupDelayHours));
            }

            await SubmitGameReportAsync(service, games[index], category);
        }

        List<Sanction> sanctions = await context.Sanctions.AsNoTracking().Where(
            sanction => sanction.UserId == target.UserId
                && sanction.SanctionType == expectedType)
            .OrderBy(sanction => sanction.TriggeringReportId).ToListAsync();

        Assert.AreSequenceEqual(new[] { (double)SanctionDurationHours,
            SanctionDurationHours }, sanctions.Select(
            sanction => (sanction.EndsAt - sanction.StartedAt).TotalHours).ToArray());
    }

    [TestMethod]
    public async Task
    SubmitReportAsync_DuplicateGame_ReturnsAlreadyReportedAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) =
            await ModerationTestData.SeedAsync(context, SingleReporterCount);
        ReportService service = new ReportService(context, TimeProvider.System);
        await SubmitGameReportAsync(service, games[0], ReportSubmissionCategory.Chat);

        ReportSubmissionResult duplicate = await service.SubmitReportAsync(
            new SessionIdentity(reporters[0].UserId, reporters[0].UserName),
                new SubmitReportCommand(games[0].GameId, ReportSubmissionCategory.Chat,
                    null), CancellationToken.None);

        Assert.AreEqual(ReportSubmissionStatus.AlreadyReported, duplicate.Status);
    }

    [TestMethod]
    public async Task SubmitReportAsync_ActiveChatMute_ReturnsChatMutedAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) =
            await ModerationTestData.SeedAsync(context, ReportsPerSanction + 1);
        ReportService service = new ReportService(context, TimeProvider.System);
        for (int index = 0; index < ReportsPerSanction; index++)
        {
            await service.SubmitReportAsync(new SessionIdentity(reporters[index].UserId,
                reporters[index].UserName), new SubmitReportCommand(games[index].GameId,
                    ReportSubmissionCategory.Chat, null), CancellationToken.None);
        }

        ReportSubmissionResult muted = await service.SubmitReportAsync(
            new SessionIdentity(reporters[3].UserId, reporters[3].UserName),
                new SubmitReportCommand(games[3].GameId, ReportSubmissionCategory.Chat,
                    null), CancellationToken.None);

        Assert.AreEqual(ReportSubmissionStatus.ChatMuted, muted.Status);
    }

    [TestMethod]
    public async Task SubmitReportAsync_DuplicateGameAndActiveMute_HasThreeReportsCountAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) =
            await ModerationTestData.SeedAsync(context, ReportsPerSanction + 1);
        ReportService service = new ReportService(context, TimeProvider.System);
        for (int index = 0; index < ReportsPerSanction; index++)
        {
            await service.SubmitReportAsync(new SessionIdentity(reporters[index].UserId,
                reporters[index].UserName), new SubmitReportCommand(games[index].GameId,
                    ReportSubmissionCategory.Chat, null), CancellationToken.None);
        }

        await service.SubmitReportAsync(
            new SessionIdentity(reporters[0].UserId, reporters[0].UserName),
                new SubmitReportCommand(games[0].GameId, ReportSubmissionCategory.Chat,
                    null), CancellationToken.None);
        await service.SubmitReportAsync(
            new SessionIdentity(reporters[3].UserId, reporters[3].UserName),
                new SubmitReportCommand(games[3].GameId, ReportSubmissionCategory.Chat,
                    null), CancellationToken.None);

        Assert.AreEqual(ReportsPerSanction, await context.Reports.CountAsync());
    }

    [TestMethod]
    public async Task SubmitReportAsync_DuplicateGameAndActiveMute_HasOneSanctionsCountAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) =
            await ModerationTestData.SeedAsync(context, ReportsPerSanction + 1);
        ReportService service = new ReportService(context, TimeProvider.System);
        for (int index = 0; index < ReportsPerSanction; index++)
        {
            await service.SubmitReportAsync(new SessionIdentity(reporters[index].UserId,
                reporters[index].UserName), new SubmitReportCommand(games[index].GameId,
                    ReportSubmissionCategory.Chat, null), CancellationToken.None);
        }

        await service.SubmitReportAsync(
            new SessionIdentity(reporters[0].UserId, reporters[0].UserName),
                new SubmitReportCommand(games[0].GameId, ReportSubmissionCategory.Chat,
                    null), CancellationToken.None);
        await service.SubmitReportAsync(
            new SessionIdentity(reporters[3].UserId, reporters[3].UserName),
                new SubmitReportCommand(games[3].GameId, ReportSubmissionCategory.Chat,
                    null), CancellationToken.None);

        Assert.AreEqual(1, await context.Sanctions.CountAsync());
    }

    [TestMethod]
    public async Task SubmitReportAsync_NewGroupAfterThirtyDays_KeepsExpectedSanctionsCountAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) =
            await ModerationTestData.SeedAsync(context, ReporterCount);
        ManualTimeProvider time = new ManualTimeProvider();
        ReportService service = new ReportService(context, time);
        for (int index = 0; index < ReporterCount; index++)
        {
            if (index == ReportsPerSanction)
            {
                time.Advance(TimeSpan.FromDays(ReportWindowDays + 1));
            }

            await service.SubmitReportAsync(new SessionIdentity(reporters[index].UserId,
                reporters[index].UserName), new SubmitReportCommand(games[index].GameId,
                ReportSubmissionCategory.Inactivity, null), CancellationToken.None);
        }

        List<Sanction> sanctions = await context.Sanctions.AsNoTracking().OrderBy(
            sanction => sanction.StartedAt).ToListAsync();

        Assert.HasCount(2, sanctions);
    }

    [TestMethod]
    public async Task
    SubmitReportAsync_NewGroupAfterThirtyDays_IsGreaterThanSanctionsStartedAtAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) =
            await ModerationTestData.SeedAsync(context, ReporterCount);
        ManualTimeProvider time = new ManualTimeProvider();
        ReportService service = new ReportService(context, time);
        for (int index = 0; index < ReporterCount; index++)
        {
            if (index == ReportsPerSanction)
            {
                time.Advance(TimeSpan.FromDays(ReportWindowDays + 1));
            }

            await service.SubmitReportAsync(new SessionIdentity(reporters[index].UserId,
                reporters[index].UserName), new SubmitReportCommand(games[index].GameId,
                ReportSubmissionCategory.Inactivity, null), CancellationToken.None);
        }

        List<Sanction> sanctions = await context.Sanctions.AsNoTracking().OrderBy(
            sanction => sanction.StartedAt).ToListAsync();

        Assert.IsGreaterThan(sanctions[0].EndsAt, sanctions[1].StartedAt);
    }

    [TestMethod]
    public async Task SubmitReportAsync_PreviousLaterEnd_PreservesLaterExpirationAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) =
            await ModerationTestData.SeedAsync(context, ReporterCount);
        ReportService service = new ReportService(context, TimeProvider.System);
        for (int index = 0; index < ReportsPerSanction; index++)
        {
            await SubmitGameReportAsync(service, games[index], ReportSubmissionCategory.Inactivity);
        }

        Sanction previous = await context.Sanctions.SingleAsync();
        DateTime laterEnd = previous.StartedAt.AddDays(ExtendedSuspensionDays);
        previous.EndsAt = laterEnd;
        await context.SaveChangesAsync();
        for (int index = ReportsPerSanction; index < ReporterCount - 1; index++)
        {
            await SubmitGameReportAsync(service, games[index], ReportSubmissionCategory.Inactivity);
        }

        await SubmitGameReportAsync(service, games[5], ReportSubmissionCategory.Inactivity);
        Sanction latest = await context.Sanctions.AsNoTracking()
            .OrderByDescending(sanction => sanction.SanctionId).FirstAsync();

        Assert.AreEqual(laterEnd, latest.EndsAt);
    }

    private static Task<ReportSubmissionResult> SubmitGameReportAsync(ReportService service,
        Game game, ReportSubmissionCategory category)
    {
        User reporter = game.GamePlayers.Single(
            player => player.TurnOrder == ModerationTestData.ReporterTurnOrder).User!;
        SessionIdentity identity = new SessionIdentity(reporter.UserId, reporter.UserName);
        SubmitReportCommand command = new SubmitReportCommand(game.GameId, category, null);
        return service.SubmitReportAsync(identity, command, CancellationToken.None);
    }
}
