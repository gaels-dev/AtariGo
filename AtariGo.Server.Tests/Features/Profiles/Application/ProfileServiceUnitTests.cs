using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Data;
using AtariGo.Server.Features.Profiles.Application;

namespace AtariGo.Server.Tests.Features.Profiles.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class ProfileServiceUnitTests
{
    private const int PlayerId = 1;
    private const string ValidName = "NewName";

    [TestMethod]
    [DataRow("Guest")]
    [DataRow("invalid name")]
    public async Task UpdateAsync_InvalidName_RejectsWithoutDatabaseAsync(string userName)
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        ProfileService service = new ProfileService(context, TimeProvider.System);
        ProfileUpdateInput input = new ProfileUpdateInput(PlayerId, userName,
            DatabaseValues.AvatarIds.Default);

        ProfileUpdateResult result = await service.UpdateAsync(input, CancellationToken.None);

        Assert.AreEqual(ProfileUpdateStatus.InvalidUserName, result.Status);
    }

    [TestMethod]
    [DataRow(DatabaseValues.AvatarIds.Default - 1)]
    [DataRow(DatabaseValues.AvatarIds.Maximum + 1)]
    public async Task UpdateAsync_InvalidAvatar_RejectsWithoutDatabaseAsync(int avatarId)
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        ProfileService service = new ProfileService(context, TimeProvider.System);
        ProfileUpdateInput input = new ProfileUpdateInput(PlayerId, ValidName, avatarId);

        ProfileUpdateResult result = await service.UpdateAsync(input, CancellationToken.None);

        Assert.AreEqual(ProfileUpdateStatus.InvalidAvatar, result.Status);
    }

    private static AtariGoDbContext CreateContextWithoutProvider()
    {
        return new AtariGoDbContext(new DbContextOptionsBuilder<AtariGoDbContext>().Options);
    }
}
