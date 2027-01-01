using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;

using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Authentication.Application;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed class AccountCredentialStoreTests
{
    [TestMethod]
    public async Task LockAccountAsync_AmbiguousIdentifier_ReturnsNullAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = CreateContext(database);
        context.Users.AddRange(CreateUser("Owner", "a@b.co"),
            CreateUser("a@b.co", "other@example.test"));
        await context.SaveChangesAsync();
        var accounts = new AccountCredentialStore(context);
        await using IDbContextTransaction transaction =
            await context.Database.BeginTransactionAsync();

        User? account = await accounts.LockAccountAsync("a@b.co", CancellationToken.None);

        Assert.IsNull(account);
    }

    [TestMethod]
    [DataRow("Owner")]
    [DataRow("owner@example.test")]
    public async Task LockAccountAsync_UserNameOrEmail_ReturnsAccountAsync(string identifier)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = CreateContext(database);
        User owner = CreateUser("Owner", "owner@example.test");
        context.Users.Add(owner);
        await context.SaveChangesAsync();
        var accounts = new AccountCredentialStore(context);
        await using IDbContextTransaction transaction =
            await context.Database.BeginTransactionAsync();

        User? account = await accounts.LockAccountAsync(identifier, CancellationToken.None);

        Assert.AreEqual(owner.UserId, account?.UserId);
    }

    private static AtariGoDbContext CreateContext(SqlServerTestDatabase database)
    {
        DbContextOptions<AtariGoDbContext> options =
            new DbContextOptionsBuilder<AtariGoDbContext>()
                .UseSqlServer(database.ConnectionString)
                .ConfigureWarnings(warnings => warnings.Throw(
                    CoreEventId.RowLimitingOperationWithoutOrderByWarning)).Options;
        return new AtariGoDbContext(options);
    }

    private static User CreateUser(string userName, string email)
    {
        return new User
        {
            UserName = userName,
            Email = email,
            State = DatabaseValues.AccountStates.Active,
            RegistrationDate = DateTime.UtcNow
        };
    }
}
