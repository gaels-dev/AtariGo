using Microsoft.EntityFrameworkCore;

using AtariGo.Contracts.Validation;
using AtariGo.Server.Data;
using AtariGo.Server.Features.Moderation.Application.Reports;
using AtariGo.Server.Features.Sessions.Application;

namespace AtariGo.Server.Tests.Features.Moderation.Application.Reports;

[TestClass]
[TestCategory("Unit")]
public sealed class ReportServiceUnitTests
{
    private const int ReporterId = 1;
    private const long GameId = 123;
    private const int OversizedDescriptionMultiplier = 10;

    [TestMethod]
    [DataRow(ReportSubmissionCategory.Unspecified)]
    [DataRow((ReportSubmissionCategory)999)]
    public async Task SubmitReportAsync_InvalidCategory_RejectsWithoutDatabaseAsync(
        ReportSubmissionCategory category)
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        ReportService service = new ReportService(context, TimeProvider.System);
        SessionIdentity identity = new SessionIdentity(ReporterId, "Reporter");
        SubmitReportCommand command = new SubmitReportCommand(GameId, category, null);

        ReportSubmissionResult result = await service.SubmitReportAsync(identity, command,
            CancellationToken.None);

        Assert.AreEqual(ReportSubmissionStatus.InvalidRequest, result.Status);
    }

    [TestMethod]
    [DataRow(DescriptionRules.MaximumLength + 1)]
    [DataRow(DescriptionRules.MaximumLength * OversizedDescriptionMultiplier)]
    public async Task SubmitReportAsync_TooLongDescription_RejectsWithoutDatabaseAsync(int length)
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        ReportService service = new ReportService(context, TimeProvider.System);
        SessionIdentity identity = new SessionIdentity(ReporterId, "Reporter");
        SubmitReportCommand command = new SubmitReportCommand(GameId,
            ReportSubmissionCategory.Inactivity, new string('ñ', length));

        ReportSubmissionResult result = await service.SubmitReportAsync(identity, command,
            CancellationToken.None);

        Assert.AreEqual(ReportSubmissionStatus.DescriptionTooLong, result.Status);
    }

    private static AtariGoDbContext CreateContextWithoutProvider()
    {
        return new AtariGoDbContext(new DbContextOptionsBuilder<AtariGoDbContext>().Options);
    }
}
