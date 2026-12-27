using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Authentication.Application;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed class RegistrationServiceTests
{
    [TestMethod]
    public async Task PrepareAsync_ValidData_ReturnsPreparedAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        RegistrationService service = CreateService(context);

        RegistrationPreparation preparation = await service.PrepareAsync(CreateCommand(),
            CancellationToken.None);

        Assert.AreEqual(RegistrationStatus.Prepared, preparation.Status);
    }

    [TestMethod]
    [DataRow(RegistrationStatus.Success)]
    [DataRow(RegistrationStatus.Error)]
    public async Task RegisterAccountAsync_UnpreparedStatus_DoesNotSaveAccountAsync(
        RegistrationStatus status)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        RegistrationService service = CreateService(context);
        RegistrationPreparation preparation = await service.PrepareAsync(CreateCommand(),
            CancellationToken.None);
        preparation = preparation with { Status = status };

        await service.RegisterAccountAsync(preparation, CancellationToken.None);

        Assert.IsFalse(await context.Users.AnyAsync());
    }

    private static RegistrationService CreateService(AtariGoDbContext context)
    {
        return new RegistrationService(context, new PasswordHasher<User>(),
            new RegistrationValidator(), NullLogger<RegistrationService>.Instance,
            TimeProvider.System);
    }

    private static RegisterAccountCommand CreateCommand()
    {
        return new RegisterAccountCommand
        {
            UserName = "Player",
            Email = "player@example.test",
            Password = "ValidPassword9",
            PasswordConfirmation = "ValidPassword9"
        };
    }
}
