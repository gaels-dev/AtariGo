using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Moderation.Application.Reports;
using AtariGo.Server.Tests.Support;
using AtariGo.Server.Tests.Features.Moderation.Support;

namespace AtariGo.Server.Tests.Features.Moderation.Application.Reports;

public sealed partial class ReportServiceTests
{
    [TestMethod]
    public async Task SubmitReportAsync_UsedReportLeavesWindow_DoesNotReuseRemainingReportsAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, _, List<Game> games) =
            await ModerationTestData.SeedAsync(context, ReportsPerSanction + 1);
        ManualTimeProvider time = new ManualTimeProvider();
        ReportService service = new ReportService(context, time);
        await SubmitGameReportAsync(service, games[0], ReportSubmissionCategory.Inactivity);
        time.Advance(TimeSpan.FromDays(ReportSpacingDays));
        await SubmitGameReportAsync(service, games[1], ReportSubmissionCategory.Inactivity);
        await SubmitGameReportAsync(service, games[2], ReportSubmissionCategory.Inactivity);
        time.Advance(TimeSpan.FromDays(ReportWindowDays - 1)
            + TimeSpan.FromHours(WindowBoundaryOffsetHours));
        await SubmitGameReportAsync(service, games[3], ReportSubmissionCategory.Inactivity);

        Assert.AreEqual(1, await context.Sanctions.CountAsync());
    }

    [TestMethod]
    [DataRow(ReportWindowDays, 1)]
    [DataRow(ReportWindowDays + 1, 0)]
    public async Task
    SubmitReportAsync_PendingReportsReachWindowBoundary_RespectsThirtyDaysAsync(
        int elapsedDays, int expectedSanctions)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, _, List<Game> games) = await ModerationTestData.SeedAsync(context, ReportsPerSanction);
        ManualTimeProvider time = new ManualTimeProvider();
        ReportService service = new ReportService(context, time);
        await SubmitGameReportAsync(service, games[0], ReportSubmissionCategory.Inactivity);
        await SubmitGameReportAsync(service, games[1], ReportSubmissionCategory.Inactivity);
        time.Advance(TimeSpan.FromDays(elapsedDays));
        await SubmitGameReportAsync(service, games[2], ReportSubmissionCategory.Inactivity);

        Assert.AreEqual(expectedSanctions, await context.Sanctions.CountAsync());
    }

    [TestMethod]
    public async Task SubmitReportAsync_RepeatedReporterInSameGroup_CountsOnlyOnceAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) =
            await ModerationTestData.SeedAsync(context, ReportsPerSanction - 1);
        Game rematch = ModerationTestData.CreateReportableGame(reporters[0], target);
        context.Games.Add(rematch);
        await context.SaveChangesAsync();
        ReportService service = new ReportService(context, TimeProvider.System);
        await SubmitGameReportAsync(service, games[0], ReportSubmissionCategory.Inactivity);
        await SubmitGameReportAsync(service, rematch, ReportSubmissionCategory.Inactivity);
        await SubmitGameReportAsync(service, games[1], ReportSubmissionCategory.Inactivity);

        Assert.AreEqual(0, await context.Sanctions.CountAsync());
    }

    [TestMethod]
    public async Task SubmitReportAsync_SameReportersInNewGames_CanCompleteNextGroupAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) =
            await ModerationTestData.SeedAsync(context, ReportsPerSanction);
        List<Game> rematches = reporters.Take(ReportsPerSanction).Select(reporter =>
            ModerationTestData.CreateReportableGame(
            reporter, target)).ToList();
        context.Games.AddRange(rematches);
        await context.SaveChangesAsync();
        ReportService service = new ReportService(context, TimeProvider.System);
        for (int index = 0; index < ReportsPerSanction; index++)
        {
            await SubmitGameReportAsync(service, games[index], ReportSubmissionCategory.Inactivity);
        }

        foreach (Game rematch in rematches)
        {
            await SubmitGameReportAsync(service, rematch, ReportSubmissionCategory.Inactivity);
        }

        Assert.AreEqual(2, await context.Sanctions.CountAsync());
    }

    [TestMethod]
    public async Task SubmitReportAsync_OtherSuspensionCategory_DoesNotConsumePendingGroupAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, _, List<Game> games) = await ModerationTestData.SeedAsync(context, ReporterCount);
        ReportService service = new ReportService(context, TimeProvider.System);
        await SubmitGameReportAsync(service, games[0], ReportSubmissionCategory.Inactivity);
        await SubmitGameReportAsync(service, games[3], ReportSubmissionCategory.Manipulation);
        await SubmitGameReportAsync(service, games[1], ReportSubmissionCategory.Inactivity);
        await SubmitGameReportAsync(service, games[4], ReportSubmissionCategory.Manipulation);
        await SubmitGameReportAsync(service, games[2], ReportSubmissionCategory.Inactivity);
        await SubmitGameReportAsync(service, games[5], ReportSubmissionCategory.Manipulation);

        Assert.AreEqual(2, await context.Sanctions.CountAsync(
            sanction => sanction.SanctionType == DatabaseValues.SanctionTypes.TemporarySuspension));
    }
}
