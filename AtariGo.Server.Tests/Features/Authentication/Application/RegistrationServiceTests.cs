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
    public async Task RegisterAccountAsync_PreparedAccount_CreatesProfileAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        RegistrationService service = CreateService(context);
        RegistrationPreparation preparation = await service.PrepareAsync(CreateCommand(),
            CancellationToken.None);

        await service.RegisterAccountAsync(preparation, CancellationToken.None);
        context.ChangeTracker.Clear();
        User saved = await context.Users.SingleAsync();
        AtariGo.Server.Data.Entities.Profile profile = await context.Profiles.SingleAsync();

        Assert.AreEqual(saved.UserId, profile.UserId);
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
