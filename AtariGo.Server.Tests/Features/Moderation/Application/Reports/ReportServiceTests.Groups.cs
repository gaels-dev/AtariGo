using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Moderation.Application.Reports;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Moderation.Application.Reports;

public sealed partial class ReportServiceTests
{
    [TestMethod]
    [DataRow(ReportSubmissionCategory.Inactivity, 0, "Inactivity")]
    [DataRow(ReportSubmissionCategory.Chat, 0, null)]
    [DataRow(ReportSubmissionCategory.Inactivity, 24, null)]
    public async Task FindActiveSuspensionAsync_TypeAndExpiry_ReturnsOnlyActiveSuspensionAsync(
        ReportSubmissionCategory category, int elapsedHours, string? expectedCategory)
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, _, List<Game> games) = await SeedAsync(context);
        ManualTimeProvider time = new ManualTimeProvider();
        DateTime endsAt = time.GetUtcNow().UtcDateTime.AddHours(24);
        ReportService service = new ReportService(context, time);
        for (int index = 0; index < 3; index++)
        {
            await SubmitGameReportAsync(service, games[index], category);
        }
        time.Advance(TimeSpan.FromHours(elapsedHours));
        AccountSuspension? expected = null;
        if (expectedCategory is not null)
        {
            expected = new AccountSuspension(expectedCategory, endsAt);
        }
        var sanctions = new AccountSanctionService(context, time);

        // Act
        AccountSuspension? suspension = await sanctions.FindActiveSuspensionAsync(
            target.UserId, CancellationToken.None);

        // Assert
        Assert.AreEqual(expected, suspension);
    }

    [TestMethod]
    public async Task SubmitReportAsync_UsedReportLeavesWindow_DoesNotReuseRemainingReportsAsync()
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, _, List<Game> games) = await SeedAsync(context);
        ManualTimeProvider time = new ManualTimeProvider();
        ReportService service = new ReportService(context, time);
        await SubmitGameReportAsync(service, games[0], ReportSubmissionCategory.Inactivity);
        time.Advance(TimeSpan.FromDays(1));
        await SubmitGameReportAsync(service, games[1], ReportSubmissionCategory.Inactivity);
        await SubmitGameReportAsync(service, games[2], ReportSubmissionCategory.Inactivity);
        time.Advance(TimeSpan.FromDays(29) + TimeSpan.FromHours(1));

        // Act
        await SubmitGameReportAsync(service, games[3], ReportSubmissionCategory.Inactivity);

        // Assert
        Assert.AreEqual(1, await context.Sanctions.CountAsync());
    }

    [TestMethod]
    [DataRow(30, 1)]
    [DataRow(31, 0)]
    public async Task SubmitReportAsync_PendingReportsReachWindowBoundary_RespectsThirtyDaysAsync(
        int elapsedDays, int expectedSanctions)
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, _, List<Game> games) = await SeedAsync(context);
        ManualTimeProvider time = new ManualTimeProvider();
        ReportService service = new ReportService(context, time);
        await SubmitGameReportAsync(service, games[0], ReportSubmissionCategory.Inactivity);
        await SubmitGameReportAsync(service, games[1], ReportSubmissionCategory.Inactivity);
        time.Advance(TimeSpan.FromDays(elapsedDays));

        // Act
        await SubmitGameReportAsync(service, games[2], ReportSubmissionCategory.Inactivity);

        // Assert
        Assert.AreEqual(expectedSanctions, await context.Sanctions.CountAsync());
    }

    [TestMethod]
    public async Task SubmitReportAsync_RepeatedReporterInSameGroup_CountsOnlyOnceAsync()
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) = await SeedAsync(context);
        Game rematch = CreateReportableGame(reporters[0], target);
        context.Games.Add(rematch);
        await context.SaveChangesAsync();
        ReportService service = new ReportService(context, TimeProvider.System);
        await SubmitGameReportAsync(service, games[0], ReportSubmissionCategory.Inactivity);
        await SubmitGameReportAsync(service, rematch, ReportSubmissionCategory.Inactivity);

        // Act
        await SubmitGameReportAsync(service, games[1], ReportSubmissionCategory.Inactivity);

        // Assert
        Assert.AreEqual(0, await context.Sanctions.CountAsync());
    }

    [TestMethod]
    public async Task SubmitReportAsync_SameReportersInNewGames_CanCompleteNextGroupAsync()
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) = await SeedAsync(context);
        List<Game> rematches = reporters.Take(3)
            .Select(reporter => CreateReportableGame(reporter, target)).ToList();
        context.Games.AddRange(rematches);
        await context.SaveChangesAsync();
        ReportService service = new ReportService(context, TimeProvider.System);
        for (int index = 0; index < 3; index++)
        {
            await SubmitGameReportAsync(service, games[index], ReportSubmissionCategory.Inactivity);
        }

        // Act
        foreach (Game rematch in rematches)
        {
            await SubmitGameReportAsync(service, rematch, ReportSubmissionCategory.Inactivity);
        }

        // Assert
        Assert.AreEqual(2, await context.Sanctions.CountAsync());
    }

    [TestMethod]
    public async Task SubmitReportAsync_OtherSuspensionCategory_DoesNotConsumePendingGroupAsync()
    {
        // Arrange
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, _, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        await SubmitGameReportAsync(service, games[0], ReportSubmissionCategory.Inactivity);
        await SubmitGameReportAsync(service, games[3], ReportSubmissionCategory.Manipulation);
        await SubmitGameReportAsync(service, games[1], ReportSubmissionCategory.Inactivity);
        await SubmitGameReportAsync(service, games[4], ReportSubmissionCategory.Manipulation);
        await SubmitGameReportAsync(service, games[2], ReportSubmissionCategory.Inactivity);

        // Act
        await SubmitGameReportAsync(service, games[5], ReportSubmissionCategory.Manipulation);

        // Assert
        Assert.AreEqual(2, await context.Sanctions.CountAsync(sanction =>
            sanction.SanctionType == DatabaseValues.SanctionTypes.TemporarySuspension));
    }
}
