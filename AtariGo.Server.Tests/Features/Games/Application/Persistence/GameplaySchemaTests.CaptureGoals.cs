using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Data;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Application.Persistence;

public sealed partial class GameplaySchemaTests
{
    private const int CheckConstraintViolationNumber = 547;

    [TestMethod]
    [DataRow((byte)1)]
    [DataRow((byte)3)]
    [DataRow((byte)5)]
    public async Task Insert_AllowedCaptureGoal_PersistsConfigurationAsync(byte goal)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await InsertCaptureGoalAsync(context, goal);
        int count = await context.GameConfigurations.AsNoTracking().CountAsync(
            configuration => configuration.CaptureGoal == goal);

        Assert.AreEqual(1, count);
    }

    [TestMethod]
    [DataRow((byte)0)]
    [DataRow((byte)2)]
    [DataRow((byte)4)]
    [DataRow((byte)6)]
    [DataRow(byte.MaxValue)]
    public async Task Insert_InvalidCaptureGoal_ThrowsSqlExceptionAsync(byte goal)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();

        await Assert.ThrowsAsync<SqlException>(() => InsertCaptureGoalAsync(context, goal));
    }

    [TestMethod]
    [DataRow((byte)0)]
    [DataRow((byte)2)]
    [DataRow((byte)4)]
    [DataRow((byte)6)]
    [DataRow(byte.MaxValue)]
    public async Task Insert_InvalidCaptureGoal_ReturnsConstraintViolationNumberAsync(byte goal)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        SqlException? failure = await TestExceptionCapture.CaptureAsync<SqlException>(
            () => InsertCaptureGoalAsync(context, goal));

        Assert.AreEqual(CheckConstraintViolationNumber, failure?.Number);
    }

    [TestMethod]
    [DataRow((byte)0)]
    [DataRow((byte)2)]
    [DataRow((byte)4)]
    [DataRow((byte)6)]
    [DataRow(byte.MaxValue)]
    public async Task Insert_InvalidCaptureGoal_IdentifiesCaptureGoalConstraintAsync(byte goal)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        SqlException? failure = await TestExceptionCapture.CaptureAsync<SqlException>(
            () => InsertCaptureGoalAsync(context, goal));

        Assert.Contains("CK_GameConfigurations_CaptureGoal", failure?.Message ?? string.Empty);
    }

    private static Task<int> InsertCaptureGoalAsync(AtariGoDbContext context, byte goal)
    {
        return context.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO dbo.GameConfigurations (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
            VALUES ({goal}, 0, 30)
            """);
    }
}
