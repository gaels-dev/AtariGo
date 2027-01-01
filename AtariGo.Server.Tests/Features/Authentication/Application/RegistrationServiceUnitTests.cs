using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Authentication.Application;

namespace AtariGo.Server.Tests.Features.Authentication.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class RegistrationServiceUnitTests
{
    [TestMethod]
    public async Task PrepareAsync_ReservedUserName_RejectsWithoutDatabaseAsync()
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        RegistrationService service = CreateService(context);
        var command = new RegisterAccountCommand { UserName = "Guest" };

        RegistrationPreparation preparation = await service.PrepareAsync(command,
            CancellationToken.None);

        Assert.AreEqual(RegistrationStatus.ReservedUserName, preparation.Status);
    }

    [TestMethod]
    public async Task PrepareAsync_InvalidData_RejectsWithoutDatabaseAsync()
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        RegistrationService service = CreateService(context);
        var command = new RegisterAccountCommand { UserName = "Player" };

        RegistrationPreparation preparation = await service.PrepareAsync(command,
            CancellationToken.None);

        Assert.AreEqual(RegistrationStatus.Error, preparation.Status);
    }

    [TestMethod]
    [DataRow(RegistrationStatus.Success)]
    [DataRow(RegistrationStatus.Error)]
    public async Task RegisterAccountAsync_UnpreparedStatus_RejectsWithoutDatabaseAsync(
        RegistrationStatus status)
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        RegistrationService service = CreateService(context);
        var preparation = new RegistrationPreparation { Status = status, PasswordHash = "unused" };

        RegistrationStatus result = await service.RegisterAccountAsync(preparation,
            CancellationToken.None);

        Assert.AreEqual(RegistrationStatus.Error, result);
    }

    [TestMethod]
    public async Task RegisterAccountAsync_MissingPasswordHash_RejectsWithoutDatabaseAsync()
    {
        using AtariGoDbContext context = CreateContextWithoutProvider();
        RegistrationService service = CreateService(context);
        var preparation = new RegistrationPreparation { Status = RegistrationStatus.Prepared };

        RegistrationStatus result = await service.RegisterAccountAsync(preparation,
            CancellationToken.None);

        Assert.AreEqual(RegistrationStatus.Error, result);
    }

    private static AtariGoDbContext CreateContextWithoutProvider()
    {
        return new AtariGoDbContext(new DbContextOptionsBuilder<AtariGoDbContext>().Options);
    }

    private static RegistrationService CreateService(AtariGoDbContext context)
    {
        return new RegistrationService(context, new PasswordHasher<User>(),
            new RegistrationValidator(), NullLogger<RegistrationService>.Instance,
            TimeProvider.System);
    }
}
