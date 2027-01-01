using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Tests.Features.Moderation.Support;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Moderation.Application.Sanctions;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed class AccountSanctionServiceTests
{
    private const int ReporterCount = 1;
    private const int ReportsPerSanction = 3;
    private const int SuspensionHours = 24;

    [TestMethod]
    [DataRow(DatabaseValues.SanctionTypes.TemporarySuspension, 0,
        DatabaseValues.ReportCategories.Inactivity)]
    [DataRow(DatabaseValues.SanctionTypes.ChatMute, 0, null)]
    [DataRow(DatabaseValues.SanctionTypes.TemporarySuspension, SuspensionHours, null)]
    public async Task FindActiveSuspensionAsync_TypeAndExpiry_ReturnsExpectedSuspensionAsync(
        string sanctionType, int elapsedHours, string? expectedCategory)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        ManualTimeProvider time = new ManualTimeProvider();
        DateTime now = time.GetUtcNow().UtcDateTime;
        DateTime endsAt = now.AddHours(SuspensionHours);
        (User target, List<User> reporters, List<Game> games) =
            await ModerationTestData.SeedAsync(context, ReporterCount);
        string category = sanctionType == DatabaseValues.SanctionTypes.ChatMute
            ? DatabaseValues.ReportCategories.Chat : DatabaseValues.ReportCategories.Inactivity;
        context.Sanctions.Add(new Sanction
        {
            User = target, SanctionType = sanctionType, Threshold = ReportsPerSanction,
            StartedAt = now, EndsAt = endsAt,
            TriggeringReport = new Report
            {
                Reporter = reporters[0], ReportedUser = target, Game = games[0], CreatedAt = now,
                Category = category
            }
        });
        await context.SaveChangesAsync();
        time.Advance(TimeSpan.FromHours(elapsedHours));
        AccountSanctionService service = new AccountSanctionService(context, time);
        AccountSuspension? expected = null;
        if (expectedCategory is not null)
        {
            expected = new AccountSuspension(expectedCategory, endsAt);
        }

        AccountSuspension? result = await service.FindActiveSuspensionAsync(target.UserId,
            CancellationToken.None);

        Assert.AreEqual(expected, result);
    }
}
