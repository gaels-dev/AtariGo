using Microsoft.EntityFrameworkCore;
using AtariGo.Server.Application.Reports;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Tests.Games;
using AtariGo.Server.Tests.RoomInvitations;

namespace AtariGo.Server.Tests.Reports;
[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed partial class ReportServiceTests
{
    private const int ReporterCount = 6;

    [TestMethod]
    public async Task SubmitReportAsync_DistinctReporters_MatchesResultStatus()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        for (int index = 0; index < ReporterCount; index++)
        {
            SessionIdentity identity = new SessionIdentity(
                reporters[index].UserId,
                reporters[index].UserName);
            SubmitReportCommand command = new SubmitReportCommand(
                games[index].GameId,
                ReportSubmissionCategory.Inactivity,
                null);
            ReportSubmissionResult result = await service.SubmitReportAsync(
                identity,
                command,
                CancellationToken.None);
            Assert.AreEqual(ReportSubmissionStatus.Accepted, result.Status);
        }

        List<Sanction> sanctions = await context.Sanctions.AsNoTracking().Where(
            sanction => sanction.UserId == target.UserId).OrderBy(
                sanction => sanction.Threshold).ToListAsync();
        AccountSanctionService access = new AccountSanctionService(context, TimeProvider.System);
        _ = await access.HasActiveSuspensionAsync(target.UserId, CancellationToken.None);
    }


    [TestMethod]
    [DataRow("MatchesSanctionsCount")]
    [DataRow("MatchesSanctionsThreshold")]
    [DataRow("MatchesSanctionsThreshold2")]
    [DataRow("MatchesSanctionsSanctionType")]
    [DataRow("MatchesEndsAtSanctionsStartedAtTotalDays")]
    [DataRow("MatchesEndsAtSanctionsStartedAtTotalDays2")]
    public async Task SubmitReportAsync_DistinctReporters_MatchesExpectedValues2(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        for (int index = 0; index < ReporterCount; index++)
        {
            SessionIdentity identity = new SessionIdentity(
                reporters[index].UserId,
                reporters[index].UserName);
            SubmitReportCommand command = new SubmitReportCommand(
                games[index].GameId,
                ReportSubmissionCategory.Inactivity,
                null);
            ReportSubmissionResult result = await service.SubmitReportAsync(
                identity,
                command,
                CancellationToken.None);
        }

        List<Sanction> sanctions = await context.Sanctions.AsNoTracking().Where(
            sanction => sanction.UserId == target.UserId).OrderBy(
                sanction => sanction.Threshold).ToListAsync();
        observations["MatchesSanctionsCount"] = ((object? )(2), (object? )(sanctions.Count));
        observations["MatchesSanctionsThreshold"] = (
            (object? )(3),
            (object? )(sanctions[0].Threshold));
        observations["MatchesSanctionsThreshold2"] = (
            (object? )(6),
            (object? )(sanctions[1].Threshold));
        observations["MatchesSanctionsSanctionType"] = (
            (object? )("TemporarySuspension"),
            (object? )(sanctions[0].SanctionType));
        observations["MatchesEndsAtSanctionsStartedAtTotalDays"] = (
            (object? )(double)(1),
            (object? )((sanctions[0].EndsAt - sanctions[0].StartedAt).TotalDays));
        observations["MatchesEndsAtSanctionsStartedAtTotalDays2"] = (
            (object? )(double)(3),
            (object? )((sanctions[1].EndsAt - sanctions[1].StartedAt).TotalDays));
        AccountSanctionService access = new AccountSanctionService(context, TimeProvider.System);
        _ = await access.HasActiveSuspensionAsync(target.UserId, CancellationToken.None);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SubmitReportAsync_DistinctReporters_AcceptsTargetUserIdCancellationTokenNone()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        for (int index = 0; index < ReporterCount; index++)
        {
            SessionIdentity identity = new SessionIdentity(
                reporters[index].UserId,
                reporters[index].UserName);
            SubmitReportCommand command = new SubmitReportCommand(
                games[index].GameId,
                ReportSubmissionCategory.Inactivity,
                null);
            ReportSubmissionResult result = await service.SubmitReportAsync(
                identity,
                command,
                CancellationToken.None);
        }

        List<Sanction> sanctions = await context.Sanctions.AsNoTracking().Where(
            sanction => sanction.UserId == target.UserId).OrderBy(
                sanction => sanction.Threshold).ToListAsync();
        AccountSanctionService access = new AccountSanctionService(context, TimeProvider.System);
        Assert.IsTrue(await access.HasActiveSuspensionAsync(target.UserId, CancellationToken.None));
    }


    [TestMethod]
    [DataRow("MatchesDuplicateStatus")]
    [DataRow("MatchesMutedStatus")]
    [DataRow("MatchesContextReportsCountAsync")]
    [DataRow("MatchesContextSanctionsCountAsync")]
    public async Task SubmitReportAsync_DuplicateGameAndActiveMute_MatchesExpectedValues(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        for (int index = 0; index < 3; index++)
        {
            await service.SubmitReportAsync(
                new SessionIdentity(reporters[index].UserId, reporters[index].UserName),
                new SubmitReportCommand(games[index].GameId, ReportSubmissionCategory.Chat, null),
                CancellationToken.None);
        }

        ReportSubmissionResult duplicate = await service.SubmitReportAsync(
            new SessionIdentity(reporters[0].UserId, reporters[0].UserName),
            new SubmitReportCommand(games[0].GameId, ReportSubmissionCategory.Chat, null),
            CancellationToken.None);
        ReportSubmissionResult muted = await service.SubmitReportAsync(
            new SessionIdentity(reporters[3].UserId, reporters[3].UserName),
            new SubmitReportCommand(games[3].GameId, ReportSubmissionCategory.Chat, null),
            CancellationToken.None);
        observations["MatchesDuplicateStatus"] = (
            (object? )(ReportSubmissionStatus.AlreadyReported),
            (object? )(duplicate.Status));
        observations["MatchesMutedStatus"] = (
            (object? )(ReportSubmissionStatus.ChatMuted),
            (object? )(muted.Status));
        observations["MatchesContextReportsCountAsync"] = (
            (object? )(3),
            (object? )(await context.Reports.CountAsync()));
        observations["MatchesContextSanctionsCountAsync"] = (
            (object? )(1),
            (object? )(await context.Sanctions.CountAsync()));
        AccountSanctionService access = new AccountSanctionService(context, TimeProvider.System);
        _ = await access.HasActiveSuspensionAsync(target.UserId, CancellationToken.None);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        SubmitReportAsync_DuplicateGameAndActiveMute_RejectsTargetUserIdCancellationTokenNone()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        for (int index = 0; index < 3; index++)
        {
            await service.SubmitReportAsync(
                new SessionIdentity(reporters[index].UserId, reporters[index].UserName),
                new SubmitReportCommand(games[index].GameId, ReportSubmissionCategory.Chat, null),
                CancellationToken.None);
        }

        ReportSubmissionResult duplicate = await service.SubmitReportAsync(
            new SessionIdentity(reporters[0].UserId, reporters[0].UserName),
            new SubmitReportCommand(games[0].GameId, ReportSubmissionCategory.Chat, null),
            CancellationToken.None);
        ReportSubmissionResult muted = await service.SubmitReportAsync(
            new SessionIdentity(reporters[3].UserId, reporters[3].UserName),
            new SubmitReportCommand(games[3].GameId, ReportSubmissionCategory.Chat, null),
            CancellationToken.None);
        _ = await context.Reports.CountAsync();
        _ = await context.Sanctions.CountAsync();
        AccountSanctionService access = new AccountSanctionService(context, TimeProvider.System);
        Assert.IsFalse(
            await access.HasActiveSuspensionAsync(target.UserId, CancellationToken.None));
    }


    [TestMethod]
    [DataRow("MatchesSanctionsCount")]
    [DataRow("MatchesSanctionsThreshold")]
    [DataRow("MatchesSanctionsThreshold2")]
    public async Task SubmitReportAsync_WindowReturnsToThree_MatchesExpectedValues(
        string observationName)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ManualTimeProvider time = new ManualTimeProvider();
        ReportService service = new ReportService(context, time);
        for (int index = 0; index < ReporterCount; index++)
        {
            if (index == 3)
            {
                time.Advance(TimeSpan.FromDays(31));
            }

            await service.SubmitReportAsync(
                new SessionIdentity(reporters[index].UserId, reporters[index].UserName),
                new SubmitReportCommand(
                    games[index].GameId,
                    ReportSubmissionCategory.Inactivity,
                    null),
                CancellationToken.None);
        }

        List<Sanction> sanctions = await context.Sanctions.AsNoTracking().OrderBy(
            sanction => sanction.StartedAt).ToListAsync();
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesSanctionsCount" => ((object? )(2), (object? )(sanctions.Count)),
            "MatchesSanctionsThreshold" => ((object? )(3), (object? )(sanctions[0].Threshold)),
            "MatchesSanctionsThreshold2" => ((object? )(3), (object? )(sanctions[1].Threshold)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        SubmitReportAsync_WindowReturnsToThree_AcceptsSanctionsStartedAtSanctionsEndsAt()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (_, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ManualTimeProvider time = new ManualTimeProvider();
        ReportService service = new ReportService(context, time);
        for (int index = 0; index < ReporterCount; index++)
        {
            if (index == 3)
            {
                time.Advance(TimeSpan.FromDays(31));
            }

            await service.SubmitReportAsync(
                new SessionIdentity(reporters[index].UserId, reporters[index].UserName),
                new SubmitReportCommand(
                    games[index].GameId,
                    ReportSubmissionCategory.Inactivity,
                    null),
                CancellationToken.None);
        }

        List<Sanction> sanctions = await context.Sanctions.AsNoTracking().OrderBy(
            sanction => sanction.StartedAt).ToListAsync();
        Assert.IsTrue(sanctions[1].StartedAt > sanctions[0].EndsAt);
    }


    [TestMethod]
    [DataRow("MatchesResultStatus")]
    [DataRow("MatchesLatestEndsAt")]
    public async Task SubmitReportAsync_PreviousLaterEnd_MatchesExpectedValues(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (User target, List<User> reporters, List<Game> games) = await SeedAsync(context);
        ReportService service = new ReportService(context, TimeProvider.System);
        for (int index = 0; index < 2; index++)
        {
            await service.SubmitReportAsync(
                new SessionIdentity(reporters[index].UserId, reporters[index].UserName),
                new SubmitReportCommand(
                    games[index].GameId,
                    ReportSubmissionCategory.Inactivity,
                    null),
                CancellationToken.None);
        }

        Report firstReport = await context.Reports.OrderBy(report => report.ReportId).FirstAsync();
        DateTime laterEnd = firstReport.CreatedAt.AddDays(7);
        context.Sanctions.Add(
            new Sanction {
                UserId = target.UserId,
                TriggeringReport = firstReport,
                SanctionType = "TemporarySuspension",
                Threshold = 9,
                StartedAt = firstReport.CreatedAt,
                EndsAt = laterEnd });
        await context.SaveChangesAsync();
        ReportSubmissionResult result = await service.SubmitReportAsync(
            new SessionIdentity(reporters[2].UserId, reporters[2].UserName),
            new SubmitReportCommand(games[2].GameId, ReportSubmissionCategory.Inactivity, null),
            CancellationToken.None);
        observations["MatchesResultStatus"] = (
            (object? )(ReportSubmissionStatus.Accepted),
            (object? )(result.Status));
        Sanction latest = await context.Sanctions.AsNoTracking().SingleAsync(
            sanction => sanction.Threshold == 3);
        observations["MatchesLatestEndsAt"] = ((object? )(laterEnd), (object? )(latest.EndsAt));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static async Task<(User Target, List<User> Reporters, List<Game> Games)> SeedAsync(
        AtariGoDbContext context)
    {
        DateTime now = DateTime.UtcNow;
        User target = new User
        {
            UserName = "Target",
            Email = "target@example.test",
            State = "Active",
            RegistrationDate = now
        };
        List<User> reporters = new List<User>();
        List<Game> games = new List<Game>();
        for (int index = 0; index < ReporterCount; index++)
        {
            User reporter = new User
            {
                UserName = "Reporter" + index,
                Email = "reporter" + index + "@example.test",
                State = "Active",
                RegistrationDate = now
            };
            reporters.Add(reporter);
            Game game = new Game
            {
                GameConfiguration = new GameConfiguration
                {
                    CaptureGoal = 1,
                    GameTimeSeconds = 600,
                    TurnTimeSeconds = 30
                },
                GameType = "Public",
                State = "InProgress",
                StartedAt = now
            };
            game.GamePlayers.Add(
                new GamePlayer {
                    User = reporter,
                    StoneColor = "Black",
                    TurnOrder = 1,
                    Result = "Pending",
                    JoinedAt = now });
            game.GamePlayers.Add(
                new GamePlayer {
                    User = target,
                    StoneColor = "White",
                    TurnOrder = 2,
                    Result = "Pending",
                    JoinedAt = now });
            games.Add(game);
        }

        context.Games.AddRange(games);
        await context.SaveChangesAsync();
        return (target, reporters, games);
    }
}