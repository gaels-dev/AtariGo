using Microsoft.EntityFrameworkCore;
using AtariGo.Server.Application.Reports;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Tests.Games;

namespace AtariGo.Server.Tests.Reports;
public sealed partial class ReportServiceTests
{
    [TestMethod]
    [DataRow(ReportSubmissionCategory.Chat, "Chat", "MatchesResultStatus")]
    [DataRow(ReportSubmissionCategory.Inactivity, "Inactivity", "MatchesResultStatus")]
    [DataRow(ReportSubmissionCategory.Manipulation, "Manipulation", "MatchesResultStatus")]
    [DataRow(ReportSubmissionCategory.Chat, "Chat", "MatchesSavedCategory")]
    [DataRow(ReportSubmissionCategory.Inactivity, "Inactivity", "MatchesSavedCategory")]
    [DataRow(ReportSubmissionCategory.Manipulation, "Manipulation", "MatchesSavedCategory")]
    [DataRow(ReportSubmissionCategory.Chat, "Chat", "MatchesResultReportId")]
    [DataRow(ReportSubmissionCategory.Inactivity, "Inactivity", "MatchesResultReportId")]
    [DataRow(ReportSubmissionCategory.Manipulation, "Manipulation", "MatchesResultReportId")]
    public async Task SubmitReportAsync_ValidCategory_MatchesExpectedValuesAsync(
        ReportSubmissionCategory category,
        string expected,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        SessionIdentity identity = new SessionIdentity(reporters[0].UserId, reporters[0].UserName);
        SubmitReportCommand command = new SubmitReportCommand(games[0].GameId, category, null);
        ReportSubmissionResult result = await service.SubmitReportAsync(
            identity,
            command,
            CancellationToken.None);
        observations["MatchesResultStatus"] = (
            (object? )(ReportSubmissionStatus.Accepted),
            (object? )(result.Status));
        Report saved = await context.Reports.AsNoTracking().SingleAsync();
        observations["MatchesSavedCategory"] = ((object? )(expected), (object? )(saved.Category));
        observations["MatchesResultReportId"] = (
            (object? )(saved.ReportId),
            (object? )(result.ReportId));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(ReportSubmissionCategory.Unspecified, "MatchesResultStatus")]
    [DataRow((ReportSubmissionCategory)999, "MatchesResultStatus")]
    [DataRow(ReportSubmissionCategory.Unspecified, "MatchesResultReportId")]
    [DataRow((ReportSubmissionCategory)999, "MatchesResultReportId")]
    [DataRow(ReportSubmissionCategory.Unspecified, "MatchesContextReportsCountAsync")]
    [DataRow((ReportSubmissionCategory)999, "MatchesContextReportsCountAsync")]
    [DataRow(ReportSubmissionCategory.Unspecified, "MatchesContextSanctionsCountAsync")]
    [DataRow((ReportSubmissionCategory)999, "MatchesContextSanctionsCountAsync")]
    public async Task SubmitReportAsync_InvalidCategory_MatchesExpectedValuesAsync(
        ReportSubmissionCategory category,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        SessionIdentity identity = new SessionIdentity(reporters[0].UserId, reporters[0].UserName);
        SubmitReportCommand command = new SubmitReportCommand(games[0].GameId, category, null);
        ReportSubmissionResult result = await service.SubmitReportAsync(
            identity,
            command,
            CancellationToken.None);
        observations["MatchesResultStatus"] = (
            (object? )(ReportSubmissionStatus.InvalidRequest),
            (object? )(result.Status));
        observations["MatchesResultReportId"] = ((object? )(long)(0), (object? )(result.ReportId));
        observations["MatchesContextReportsCountAsync"] = (
            (object? )(0),
            (object? )(await context.Reports.CountAsync()));
        observations["MatchesContextSanctionsCountAsync"] = (
            (object? )(0),
            (object? )(await context.Sanctions.CountAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }
}