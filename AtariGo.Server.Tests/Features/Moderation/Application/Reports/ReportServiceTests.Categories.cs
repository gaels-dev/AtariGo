using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Tests.Support;
using AtariGo.Server.Features.Moderation.Application.Reports;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Features.Moderation.Application.Reports;

public sealed partial class ReportServiceTests
{
    [TestMethod]
    [DataRow(ReportSubmissionCategory.Chat, "Chat")]
    [DataRow(ReportSubmissionCategory.Inactivity, "Inactivity")]
    [DataRow(ReportSubmissionCategory.Manipulation, "Manipulation")]
    public async Task SubmitReportAsync_ValidCategory_PersistsExpectedValueAsync(
        ReportSubmissionCategory category, string expected)
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        SessionIdentity identity = new SessionIdentity(reporters[0].UserId, reporters[0].UserName);
        SubmitReportCommand command = new SubmitReportCommand(games[0].GameId, category, null);

        // Act
        ReportSubmissionResult result = await service.SubmitReportAsync(
            identity, command, CancellationToken.None);

        // Assert
        Assert.AreEqual(ReportSubmissionStatus.Accepted, result.Status);
        Report saved = await context.Reports.AsNoTracking().SingleAsync();
        Assert.AreEqual(expected, saved.Category);
        Assert.AreEqual(saved.ReportId, result.ReportId);
    }

    [TestMethod]
    [DataRow(ReportSubmissionCategory.Unspecified)]
    [DataRow((ReportSubmissionCategory)999)]
    public async Task SubmitReportAsync_InvalidCategory_DoesNotPersistReportAsync(
        ReportSubmissionCategory category)
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        SessionIdentity identity = new SessionIdentity(reporters[0].UserId, reporters[0].UserName);
        SubmitReportCommand command = new SubmitReportCommand(games[0].GameId, category, null);

        // Act
        ReportSubmissionResult result = await service.SubmitReportAsync(
            identity, command, CancellationToken.None);

        // Assert
        Assert.AreEqual(ReportSubmissionStatus.InvalidRequest, result.Status);
        Assert.AreEqual(0, result.ReportId);
        Assert.AreEqual(0, await context.Reports.CountAsync());
        Assert.AreEqual(0, await context.Sanctions.CountAsync());
    }
}
