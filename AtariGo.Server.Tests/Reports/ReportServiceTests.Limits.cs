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
    [DataRow(199, ReportSubmissionStatus.Accepted)]
    [DataRow(200, ReportSubmissionStatus.Accepted)]
    [DataRow(201, ReportSubmissionStatus.DescriptionTooLong)]
    [DataRow(2000, ReportSubmissionStatus.DescriptionTooLong)]
    public async Task SubmitReportAsync_DescriptionBoundary_MatchesResultStatusAsync(
        int length,
        ReportSubmissionStatus expected)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        string description = new string ('ñ', length);
        SubmitReportCommand command = new SubmitReportCommand(
            games[0].GameId,
            ReportSubmissionCategory.Inactivity,
            description);
        ReportSubmissionResult result = await service.SubmitReportAsync(
            new SessionIdentity(reporters[0].UserId, reporters[0].UserName),
            command,
            CancellationToken.None);
        Assert.AreEqual(expected, result.Status);
        if (expected == ReportSubmissionStatus.Accepted)
        {
            Report saved = await context.Reports.AsNoTracking().SingleAsync();
        }
        else
        {
            _ = await context.Reports.CountAsync();
        }
    }


    [TestMethod]
    [DataRow(199, ReportSubmissionStatus.Accepted, "MatchesSavedDescription")]
    [DataRow(200, ReportSubmissionStatus.Accepted, "MatchesSavedDescription")]
    [DataRow(201, ReportSubmissionStatus.DescriptionTooLong, "MatchesSavedDescription")]
    [DataRow(2000, ReportSubmissionStatus.DescriptionTooLong, "MatchesSavedDescription")]
    [DataRow(199, ReportSubmissionStatus.Accepted, "MatchesContextReportsCountAsync")]
    [DataRow(200, ReportSubmissionStatus.Accepted, "MatchesContextReportsCountAsync")]
    [DataRow(201, ReportSubmissionStatus.DescriptionTooLong, "MatchesContextReportsCountAsync")]
    [DataRow(2000, ReportSubmissionStatus.DescriptionTooLong, "MatchesContextReportsCountAsync")]
    public async Task SubmitReportAsync_DescriptionBoundary_MatchesExpectedValues2Async(
        int length,
        ReportSubmissionStatus expected,
        string observationName)
    {
        var observations = new Dictionary<string, List<(object? Value0, object? Value1)>>
        {
            ["MatchesSavedDescription"] = new List<(object? Value0, object? Value1)>(),
            ["MatchesContextReportsCountAsync"] = new List<(object? Value0, object? Value1)>()
        };
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        string description = new string ('ñ', length);
        SubmitReportCommand command = new SubmitReportCommand(
            games[0].GameId,
            ReportSubmissionCategory.Inactivity,
            description);
        ReportSubmissionResult result = await service.SubmitReportAsync(
            new SessionIdentity(reporters[0].UserId, reporters[0].UserName),
            command,
            CancellationToken.None);
        if (expected == ReportSubmissionStatus.Accepted)
        {
            Report saved = await context.Reports.AsNoTracking().SingleAsync();
            observations["MatchesSavedDescription"].Add(
                ((object? )(description), (object? )(saved.Description)));
        }
        else
        {
            observations["MatchesContextReportsCountAsync"].Add(
                ((object? )(0), (object? )(await context.Reports.CountAsync())));
        }

        List<object?> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<object?> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }
}