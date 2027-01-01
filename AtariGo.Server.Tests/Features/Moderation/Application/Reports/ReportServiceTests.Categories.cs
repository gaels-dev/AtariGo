using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Tests.Support;
using AtariGo.Server.Tests.Features.Moderation.Support;
using AtariGo.Server.Features.Moderation.Application.Reports;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Features.Moderation.Application.Reports;

public sealed partial class ReportServiceTests
{
    [TestMethod]
    public async Task SubmitReportAsync_ValidCategory_ReturnsAcceptedResultStatusAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) =
            await ModerationTestData.SeedAsync(context, SingleReporterCount);
        ReportService service = new ReportService(context, TimeProvider.System);
        SessionIdentity identity = new SessionIdentity(reporters[0].UserId, reporters[0].UserName);
        SubmitReportCommand command =
            new SubmitReportCommand(games[0].GameId, ReportSubmissionCategory.Inactivity, null);
        ReportSubmissionResult result = await service.SubmitReportAsync(identity,
            command, CancellationToken.None);

        Assert.AreEqual(ReportSubmissionStatus.Accepted, result.Status);
    }

    [TestMethod]
    [DataRow(ReportSubmissionCategory.Chat, "Chat")]
    [DataRow(ReportSubmissionCategory.Inactivity, "Inactivity")]
    [DataRow(ReportSubmissionCategory.Manipulation, "Manipulation")]
    public async Task SubmitReportAsync_ValidCategory_PreservesExpectedSavedCategoryAsync(
        ReportSubmissionCategory category, string expected)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) =
            await ModerationTestData.SeedAsync(context, SingleReporterCount);
        ReportService service = new ReportService(context, TimeProvider.System);
        SessionIdentity identity = new SessionIdentity(reporters[0].UserId, reporters[0].UserName);
        SubmitReportCommand command = new SubmitReportCommand(games[0].GameId, category, null);
        ReportSubmissionResult result = await service.SubmitReportAsync(identity,
            command, CancellationToken.None);
        Report saved = await context.Reports.AsNoTracking().SingleAsync();

        Assert.AreEqual(expected, saved.Category);
    }

    [TestMethod]
    public async Task
    SubmitReportAsync_ValidCategory_PreservesExpectedResultReportIdAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) =
            await ModerationTestData.SeedAsync(context, SingleReporterCount);
        ReportService service = new ReportService(context, TimeProvider.System);
        SessionIdentity identity = new SessionIdentity(reporters[0].UserId, reporters[0].UserName);
        SubmitReportCommand command =
            new SubmitReportCommand(games[0].GameId, ReportSubmissionCategory.Inactivity, null);
        ReportSubmissionResult result = await service.SubmitReportAsync(identity,
            command, CancellationToken.None);
        Report saved = await context.Reports.AsNoTracking().SingleAsync();

        Assert.AreEqual(saved.ReportId, result.ReportId);
    }
}
