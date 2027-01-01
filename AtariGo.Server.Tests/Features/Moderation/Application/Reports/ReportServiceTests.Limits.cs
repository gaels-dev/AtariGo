using Microsoft.EntityFrameworkCore;

using AtariGo.Contracts.Validation;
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
    public async Task SubmitReportAsync_MaximumDescription_PersistsDescriptionAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) =
            await ModerationTestData.SeedAsync(context, SingleReporterCount);
        ReportService service = new ReportService(context, TimeProvider.System);
        string description = new string('ñ', DescriptionRules.MaximumLength);
        SubmitReportCommand command = new SubmitReportCommand(games[0].GameId,
            ReportSubmissionCategory.Inactivity, description);
        ReportSubmissionResult result = await service.SubmitReportAsync(
            new SessionIdentity(reporters[0].UserId, reporters[0].UserName), command,
                CancellationToken.None);
        Report saved = await context.Reports.AsNoTracking().SingleAsync();

        Assert.AreEqual(description, saved.Description);
    }
}
