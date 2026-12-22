using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Features.Moderation.Transport;
using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Contracts;
using AtariGo.Server.Features.Moderation.Application.Reports;
using AtariGo.Server.Data;
using AtariGo.Server.Services;
using AtariGo.Server.Tests.Rooms;

namespace AtariGo.Server.Tests.Features.Moderation.Transport;

public sealed partial class ReportsGrpcServiceTests
{
    [TestMethod]
    [DataRow(ReportCategory.Chat, ReportSubmissionCategory.Chat)]
    [DataRow(ReportCategory.Inactivity, ReportSubmissionCategory.Inactivity)]
    [DataRow(ReportCategory.Manipulation, ReportSubmissionCategory.Manipulation)]
    public async Task SubmitReport_ValidCategory_DelegatesApplicationCategoryAsync(
        ReportCategory category, ReportSubmissionCategory expected)
    {
        // Arrange
        RecordingReportService reports = new RecordingReportService();
        ReportsGrpcService service = new ReportsGrpcService(reports,
            new TestRoomSessionService(), NullLogger<ReportsGrpcService>.Instance);
        GameSessionTestCallContext call = new GameSessionTestCallContext("test-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");

        // Act
        SubmitReportResponse result = await service.SubmitReport(new SubmitReportRequest
        {
            GameId = 123, Category = category, Description = "Report details"
        }, call);

        // Assert
        Assert.IsNotNull(reports.LastCommand);
        Assert.AreEqual(expected, reports.LastCommand.Category);
        Assert.AreEqual(123L, reports.LastCommand.GameId);
        Assert.AreEqual("Report details", reports.LastCommand.Description);
        Assert.AreEqual(ReportResult.Accepted, result.Result);
        Assert.AreEqual(42L, result.ReportId);
    }

    [TestMethod]
    [DataRow((ReportCategory)0)]
    [DataRow((ReportCategory)999)]
    public async Task SubmitReport_InvalidCategory_ReturnsInvalidRequestAsync(
        ReportCategory category)
    {
        // Arrange
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        ReportsGrpcService service = new ReportsGrpcService(
            new ReportService(context, TimeProvider.System), new TestRoomSessionService(),
            NullLogger<ReportsGrpcService>.Instance);
        GameSessionTestCallContext call = new GameSessionTestCallContext("test-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");

        // Act
        SubmitReportResponse result = await service.SubmitReport(new SubmitReportRequest
        {
            GameId = database.GameId, Category = category
        }, call);

        // Assert
        Assert.AreEqual(ReportResult.InvalidRequest, result.Result);
        Assert.AreEqual(0, result.ReportId);
        Assert.IsFalse(context.Reports.Any());
    }
}
