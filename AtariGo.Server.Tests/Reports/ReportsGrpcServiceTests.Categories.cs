using Microsoft.Extensions.Logging.Abstractions;
using AtariGo.Contracts;
using AtariGo.Server.Application.Reports;
using AtariGo.Server.Data;
using AtariGo.Server.Services;
using AtariGo.Server.Tests.Games;
using AtariGo.Server.Tests.Rooms;

namespace AtariGo.Server.Tests.Reports;
public sealed partial class ReportsGrpcServiceTests
{
    [TestMethod]
    [DataRow(ReportCategory.Chat, ReportSubmissionCategory.Chat)]
    [DataRow(ReportCategory.Inactivity, ReportSubmissionCategory.Inactivity)]
    [DataRow(ReportCategory.Manipulation, ReportSubmissionCategory.Manipulation)]
    public async Task SubmitReport_ValidCategory_HasReportsLastCommandAsync(
        ReportCategory category,
        ReportSubmissionCategory expected)
    {
        RecordingReportService reports = new RecordingReportService();
        ReportsGrpcService service = new ReportsGrpcService(
            reports,
            new TestRoomSessionService(),
            NullLogger<ReportsGrpcService>.Instance);
        GameSessionTestCallContext call = new GameSessionTestCallContext("test-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest {
                GameId = 123,
                Category = category,
                Description = "Report details" },
            call);
        Assert.IsNotNull(reports.LastCommand);
    }


    [TestMethod]
    [DataRow(
        ReportCategory.Chat,
        ReportSubmissionCategory.Chat,
        "MatchesReportsLastCommandCategory")]
    [DataRow(
        ReportCategory.Inactivity,
        ReportSubmissionCategory.Inactivity,
        "MatchesReportsLastCommandCategory")]
    [DataRow(
        ReportCategory.Manipulation,
        ReportSubmissionCategory.Manipulation,
        "MatchesReportsLastCommandCategory")]
    [DataRow(ReportCategory.Chat, ReportSubmissionCategory.Chat, "MatchesReportsLastCommandGameId")]
    [DataRow(
        ReportCategory.Inactivity,
        ReportSubmissionCategory.Inactivity,
        "MatchesReportsLastCommandGameId")]
    [DataRow(
        ReportCategory.Manipulation,
        ReportSubmissionCategory.Manipulation,
        "MatchesReportsLastCommandGameId")]
    [DataRow(
        ReportCategory.Chat,
        ReportSubmissionCategory.Chat,
        "MatchesReportsLastCommandDescription")]
    [DataRow(
        ReportCategory.Inactivity,
        ReportSubmissionCategory.Inactivity,
        "MatchesReportsLastCommandDescription")]
    [DataRow(
        ReportCategory.Manipulation,
        ReportSubmissionCategory.Manipulation,
        "MatchesReportsLastCommandDescription")]
    [DataRow(ReportCategory.Chat, ReportSubmissionCategory.Chat, "MatchesResultResult")]
    [DataRow(ReportCategory.Inactivity, ReportSubmissionCategory.Inactivity, "MatchesResultResult")]
    [DataRow(
        ReportCategory.Manipulation,
        ReportSubmissionCategory.Manipulation,
        "MatchesResultResult")]
    [DataRow(ReportCategory.Chat, ReportSubmissionCategory.Chat, "MatchesResultReportId")]
    [DataRow(
        ReportCategory.Inactivity,
        ReportSubmissionCategory.Inactivity,
        "MatchesResultReportId")]
    [DataRow(
        ReportCategory.Manipulation,
        ReportSubmissionCategory.Manipulation,
        "MatchesResultReportId")]
    public async Task SubmitReport_ValidCategory_MatchesExpectedValuesAsync(
        ReportCategory category,
        ReportSubmissionCategory expected,
        string observationName)
    {
        RecordingReportService reports = new RecordingReportService();
        ReportsGrpcService service = new ReportsGrpcService(
            reports,
            new TestRoomSessionService(),
            NullLogger<ReportsGrpcService>.Instance);
        GameSessionTestCallContext call = new GameSessionTestCallContext("test-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest {
                GameId = 123,
                Category = category,
                Description = "Report details" },
            call);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesReportsLastCommandCategory" => (
                (object? )(expected),
                (object? )(reports.LastCommand!.Category)),
            "MatchesReportsLastCommandGameId" => (
                (object? )(123L),
                (object? )(reports.LastCommand!.GameId)),
            "MatchesReportsLastCommandDescription" => (
                (object? )("Report details"),
                (object? )(reports.LastCommand!.Description)),
            "MatchesResultResult" => ((object? )(ReportResult.Accepted), (object? )(result.Result)),
            "MatchesResultReportId" => ((object? )(42L), (object? )(result.ReportId)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow((ReportCategory)0, "MatchesResultResult")]
    [DataRow((ReportCategory)999, "MatchesResultResult")]
    [DataRow((ReportCategory)0, "MatchesResultReportId")]
    [DataRow((ReportCategory)999, "MatchesResultReportId")]
    public async Task SubmitReport_InvalidCategory_MatchesExpectedValuesAsync(
        ReportCategory category,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        ReportsGrpcService service = new ReportsGrpcService(
            new ReportService(context, TimeProvider.System),
            new TestRoomSessionService(),
            NullLogger<ReportsGrpcService>.Instance);
        GameSessionTestCallContext call = new GameSessionTestCallContext("test-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest { GameId = database.GameId, Category = category },
            call);
        observations["MatchesResultResult"] = (
            (object? )(ReportResult.InvalidRequest),
            (object? )(result.Result));
        observations["MatchesResultReportId"] = ((object? )(long)(0), (object? )(result.ReportId));
        _ = context.Reports.Any();
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow((ReportCategory)0)]
    [DataRow((ReportCategory)999)]
    public async Task SubmitReport_InvalidCategory_RejectsContextReportsAnyAsync(
        ReportCategory category)
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        ReportsGrpcService service = new ReportsGrpcService(
            new ReportService(context, TimeProvider.System),
            new TestRoomSessionService(),
            NullLogger<ReportsGrpcService>.Instance);
        GameSessionTestCallContext call = new GameSessionTestCallContext("test-credential");
        call.RequestHeaders.Clear();
        call.RequestHeaders.Add("authorization", "Bearer host");
        SubmitReportResponse result = await service.SubmitReport(
            new SubmitReportRequest { GameId = database.GameId, Category = category },
            call);
        Assert.IsFalse(context.Reports.Any());
    }
}