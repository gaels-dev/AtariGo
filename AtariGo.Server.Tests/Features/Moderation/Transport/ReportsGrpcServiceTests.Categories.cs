using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Tests.Support;
using AtariGo.Server.Features.Moderation.Transport;
using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Contracts;
using AtariGo.Server.Features.Moderation.Application.Reports;
using AtariGo.Server.Data;

namespace AtariGo.Server.Tests.Features.Moderation.Transport;

public sealed partial class ReportsGrpcServiceTests
{
    [TestMethod]
    [DataRow(ReportCategory.Chat, ReportSubmissionCategory.Chat)]
    [DataRow(ReportCategory.Inactivity, ReportSubmissionCategory.Inactivity)]
    [DataRow(ReportCategory.Manipulation, ReportSubmissionCategory.Manipulation)]
    public async Task SubmitReport_ValidCategory_PreservesExpectedCategoryAsync(
        ReportCategory category, ReportSubmissionCategory expected)
    {
        RecordingReportService reports = new RecordingReportService();
        ReportsGrpcService service = new ReportsGrpcService(reports,
            new TestRoomSessionService(), NullLogger<ReportsGrpcService>.Instance);
        GameSessionTestCallContext call = new GameSessionTestCallContext("test-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        SubmitReportResponse result = await service.SubmitReport(

            new SubmitReportRequest { GameId = 123, Category = category,
            Description = "Report details" }, call);

        Assert.AreEqual(expected, reports.LastCommand?.Category);
    }

    [TestMethod]
    public async Task SubmitReport_ValidCategory_HasExpectedGameIdAsync()
    {
        RecordingReportService reports = new RecordingReportService();
        ReportsGrpcService service = new ReportsGrpcService(reports,
            new TestRoomSessionService(), NullLogger<ReportsGrpcService>.Instance);
        GameSessionTestCallContext call = new GameSessionTestCallContext("test-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        SubmitReportResponse result = await service.SubmitReport(

            new SubmitReportRequest { GameId = 123, Category = ReportCategory.Inactivity,
            Description = "Report details" }, call);

        Assert.AreEqual(123L, reports.LastCommand?.GameId);
    }

    [TestMethod]
    public async Task SubmitReport_ValidCategory_ReturnsReportDetailsDescriptionAsync()
    {
        RecordingReportService reports = new RecordingReportService();
        ReportsGrpcService service = new ReportsGrpcService(reports,
            new TestRoomSessionService(), NullLogger<ReportsGrpcService>.Instance);
        GameSessionTestCallContext call = new GameSessionTestCallContext("test-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        SubmitReportResponse result = await service.SubmitReport(

            new SubmitReportRequest { GameId = 123, Category = ReportCategory.Inactivity,
            Description = "Report details" }, call);

        Assert.AreEqual("Report details", reports.LastCommand?.Description);
    }

    [TestMethod]
    public async Task SubmitReport_ValidCategory_ReturnsAcceptedResultResultAsync()
    {
        RecordingReportService reports = new RecordingReportService();
        ReportsGrpcService service = new ReportsGrpcService(reports,
            new TestRoomSessionService(), NullLogger<ReportsGrpcService>.Instance);
        GameSessionTestCallContext call = new GameSessionTestCallContext("test-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        SubmitReportResponse result = await service.SubmitReport(

            new SubmitReportRequest { GameId = 123, Category = ReportCategory.Inactivity,
            Description = "Report details" }, call);

        Assert.AreEqual(ReportResult.Accepted, result.Result);
    }

    [TestMethod]
    public async Task SubmitReport_ValidCategory_HasExpectedResultReportIdAsync()
    {
        RecordingReportService reports = new RecordingReportService();
        ReportsGrpcService service = new ReportsGrpcService(reports,
            new TestRoomSessionService(), NullLogger<ReportsGrpcService>.Instance);
        GameSessionTestCallContext call = new GameSessionTestCallContext("test-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        SubmitReportResponse result = await service.SubmitReport(

            new SubmitReportRequest { GameId = 123, Category = ReportCategory.Inactivity,
            Description = "Report details" }, call);

        Assert.AreEqual(42L, result.ReportId);
    }

    [TestMethod]
    [DataRow((ReportCategory)0)]
    [DataRow((ReportCategory)999)]
    public async Task SubmitReport_InvalidCategory_ReturnsInvalidRequestResultResultAsync(
        ReportCategory category)
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        ReportsGrpcService service = new ReportsGrpcService(new ReportService(context,
            TimeProvider.System), new TestRoomSessionService(),
                NullLogger<ReportsGrpcService>.Instance);
        GameSessionTestCallContext call = new GameSessionTestCallContext("test-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest { GameId = 123, Category = category }, call);

        Assert.AreEqual(ReportResult.InvalidRequest, result.Result);
    }
}
