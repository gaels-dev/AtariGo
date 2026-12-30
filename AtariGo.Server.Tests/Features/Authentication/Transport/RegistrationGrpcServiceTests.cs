using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using Grpc.Core;

using ProfileUpdateStatus = AtariGo.Server.Features.Profiles.Application.ProfileUpdateStatus;

using AtariGo.Contracts;
using AtariGo.Server.Features.Profiles.Application;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Tests.Features.Authentication.Transport.PasswordRecovery;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed class RegistrationGrpcServiceTests
{
    [TestMethod]
    public async Task ConfirmRegistration_ValidCode_PersistsCompleteAccountAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        var client = new Registration.RegistrationClient(host.Channel);
        host.Email.ExpectedRecipient = "player+go@example.test";

        RegisterAccountResponse pending = await client.RegisterAccountAsync(ValidRequest());
        RegisterAccountResponse response = await client.ConfirmRegistrationAsync(
            new ConfirmRegistrationRequest
            {
                RegistrationToken = pending.RegistrationToken,
                Code = host.Email.Codes.Single()
            });

        await using AtariGoDbContext context = host.Database.CreateContext();
        User user = await context.Users.Include(account => account.Credential)
            .Include(account => account.Profile)
            .SingleAsync(account => account.UserName == "Muñoz");
        Assert.AreEqual(RegistrationResult.Success, response.Result);
        Assert.IsNotNull(user.Profile);
        Assert.IsNotNull(user.Credential);
        Assert.AreEqual(PasswordVerificationResult.Success,
            new PasswordHasher<User>().VerifyHashedPassword(user,
                user.Credential.PasswordHash, " ValidPassword9 "));
    }

    [TestMethod]
    public async Task RegisterAccount_CodeSent_DoesNotCreateUserAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.ExpectedRecipient = "player+go@example.test";
        var client = new Registration.RegistrationClient(host.Channel);

        await client.RegisterAccountAsync(ValidRequest());

        await using AtariGoDbContext context = host.Database.CreateContext();
        Assert.IsFalse(await context.Users.AnyAsync(user => user.UserName == "Muñoz"));
    }

    [TestMethod]
    [DataRow(false, RegistrationResult.InvalidCode)]
    [DataRow(true, RegistrationResult.CodeExpired)]
    public async Task ConfirmRegistration_InvalidOrExpiredCode_DoesNotCreateAccountAsync(
        bool expired, RegistrationResult expected)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.ExpectedRecipient = "player+go@example.test";
        var client = new Registration.RegistrationClient(host.Channel);
        RegisterAccountResponse pending = await client.RegisterAccountAsync(ValidRequest());
        string code = host.Email.Codes.Single();
        if (expired)
        {
            host.Clock.Advance(TimeSpan.FromMinutes(10));
        }
        else
        {
            string firstDigit = "0";
            if (code[0] == '0')
            {
                firstDigit = "1";
            }
            code = firstDigit + code[1..];
        }

        RegisterAccountResponse rejected = await client.ConfirmRegistrationAsync(
            new ConfirmRegistrationRequest
            {
                RegistrationToken = pending.RegistrationToken, Code = code
            });

        await using AtariGoDbContext context = host.Database.CreateContext();
        Assert.AreEqual(expected, rejected.Result);
        Assert.IsFalse(await context.Users.AnyAsync(user => user.UserName == "Muñoz"));
    }

    [TestMethod]
    public async Task CancelRegistration_PendingAccount_InvalidatesCodeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.ExpectedRecipient = "player+go@example.test";
        var client = new Registration.RegistrationClient(host.Channel);
        RegisterAccountResponse pending = await client.RegisterAccountAsync(ValidRequest());

        await client.CancelRegistrationAsync(new RegistrationChallengeRequest
        {
            RegistrationToken = pending.RegistrationToken
        });
        RegisterAccountResponse rejected = await client.ConfirmRegistrationAsync(
            new ConfirmRegistrationRequest
            {
                RegistrationToken = pending.RegistrationToken, Code = host.Email.Codes.Single()
            });

        Assert.AreEqual(RegistrationResult.InvalidChallenge, rejected.Result);
    }

    [TestMethod]
    public async Task RegisterAccount_MailDeliveryFails_DoesNotCreateAccountAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.ExpectedRecipient = "player+go@example.test";
        host.Email.FailDelivery = true;
        var client = new Registration.RegistrationClient(host.Channel);

        RegisterAccountResponse rejected = await client.RegisterAccountAsync(ValidRequest());

        await using AtariGoDbContext context = host.Database.CreateContext();
        Assert.AreEqual(RegistrationResult.DeliveryFailed, rejected.Result);
        Assert.IsFalse(await context.Users.AnyAsync(user => user.UserName == "Muñoz"));
    }

    [TestMethod]
    public async Task ConfirmRegistration_ConcurrentRepeat_ReturnsSuccessWithoutDuplicatesAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.ExpectedRecipient = "player+go@example.test";
        var client = new Registration.RegistrationClient(host.Channel);
        RegisterAccountResponse pending = await client.RegisterAccountAsync(ValidRequest());
        var confirmation = new ConfirmRegistrationRequest
        {
            RegistrationToken = pending.RegistrationToken,
            Code = host.Email.Codes.Single()
        };
        RegisterAccountResponse[] responses = await Task.WhenAll(
            client.ConfirmRegistrationAsync(confirmation.Clone()).ResponseAsync,
            client.ConfirmRegistrationAsync(confirmation.Clone()).ResponseAsync);

        Assert.AreSequenceEqual(
            new[] { RegistrationResult.Success, RegistrationResult.Success },
            responses.Select(response => response.Result).ToArray());
    }

    [TestMethod]
    [DataRow(false, RegistrationResult.RateLimited)]
    [DataRow(true, RegistrationResult.VerificationRequired)]
    public async Task ResendRegistrationCode_ResendDelay_ControlsDeliveryAsync(
        bool wait, RegistrationResult expected)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.ExpectedRecipient = "player+go@example.test";
        var client = new Registration.RegistrationClient(host.Channel);
        RegisterAccountResponse pending = await client.RegisterAccountAsync(ValidRequest());
        if (wait)
        {
            host.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        RegisterAccountResponse response = await client.ResendRegistrationCodeAsync(
            new RegistrationChallengeRequest { RegistrationToken = pending.RegistrationToken });

        Assert.AreEqual(expected, response.Result);
    }

    [TestMethod]
    public async Task ConfirmRegistration_ServerRestart_DiscardsPendingAccountAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.ExpectedRecipient = "player+go@example.test";
        var client = new Registration.RegistrationClient(host.Channel);
        RegisterAccountResponse pending = await client.RegisterAccountAsync(ValidRequest());
        var confirmation = new ConfirmRegistrationRequest
        {
            RegistrationToken = pending.RegistrationToken, Code = host.Email.Codes.Single()
        };

        await host.RestartAsync();
        var restartedClient = new Registration.RegistrationClient(host.Channel);
        RegisterAccountResponse response = await restartedClient.ConfirmRegistrationAsync(
            confirmation);

        await using AtariGoDbContext context = host.Database.CreateContext();
        Assert.AreEqual(RegistrationResult.InvalidChallenge, response.Result);
        Assert.IsFalse(await context.Users.AnyAsync(user => user.UserName == "Muñoz"));
    }

    [TestMethod]
    public async Task ConfirmRegistration_AttemptsExhausted_RejectsEvenCorrectCodeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.ExpectedRecipient = "player+go@example.test";
        var client = new Registration.RegistrationClient(host.Channel);
        RegisterAccountResponse pending = await client.RegisterAccountAsync(ValidRequest());
        for (int attempt = 0; attempt < 3; attempt++)
        {
            await client.ConfirmRegistrationAsync(new ConfirmRegistrationRequest
            {
                RegistrationToken = pending.RegistrationToken, Code = "invalid"
            });
        }

        RegisterAccountResponse response = await client.ConfirmRegistrationAsync(
            new ConfirmRegistrationRequest
            {
                RegistrationToken = pending.RegistrationToken, Code = host.Email.Codes.Single()
            });

        Assert.AreEqual(RegistrationResult.InvalidChallenge, response.Result);
    }

    [TestMethod]
    public async Task ConfirmRegistration_ProfileInsertFails_RollsBackCompleteAccountAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.ExpectedRecipient = "player+go@example.test";
        var client = new Registration.RegistrationClient(host.Channel);
        RegisterAccountResponse pending = await client.RegisterAccountAsync(ValidRequest());
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER dbo.RejectRegistrationProfile ON dbo.Profiles AFTER INSERT "
            + "AS THROW 51000, 'Simulated profile failure', 1;");

        RpcException? failure = null;
        try
        {
            await client.ConfirmRegistrationAsync(new ConfirmRegistrationRequest
            {
                RegistrationToken = pending.RegistrationToken, Code = host.Email.Codes.Single()
            });
        }
        catch (RpcException exception)
        {
            failure = exception;
        }

        Assert.IsNotNull(failure);
        Assert.AreEqual(2, await context.Users.CountAsync());
        Assert.AreEqual(2, await context.Credentials.CountAsync());
        Assert.AreEqual(0, await context.Profiles.CountAsync());
    }

    [TestMethod]
    public async Task RegisterAccount_InvalidAndDuplicateRequests_PreserveExistingAccountsAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        var client = new Registration.RegistrationClient(host.Channel);
        RegisterAccountRequest invalidName = ValidRequest();
        invalidName.UserName = "name@domain";
        RegisterAccountRequest invalidEmail = ValidRequest();
        invalidEmail.Email = "Display <player@example.test>";
        RegisterAccountRequest duplicateName = ValidRequest();
        duplicateName.UserName = "Owner";
        RegisterAccountRequest duplicateEmail = ValidRequest();
        duplicateEmail.Email = "Owner@example.test";

        Assert.AreEqual(RegistrationResult.Error,
            (await client.RegisterAccountAsync(invalidName)).Result);
        Assert.AreEqual(RegistrationResult.Error,
            (await client.RegisterAccountAsync(invalidEmail)).Result);
        Assert.AreEqual(RegistrationResult.UsernameTaken,
            (await client.RegisterAccountAsync(duplicateName)).Result);
        Assert.AreEqual(RegistrationResult.EmailTaken,
            (await client.RegisterAccountAsync(duplicateEmail)).Result);

        await using AtariGoDbContext context = host.Database.CreateContext();
        Assert.AreEqual(2, await context.Users.CountAsync());
        Assert.AreEqual(2, await context.Credentials.CountAsync());
        Assert.AreEqual(0, await context.AuthenticationCodes.CountAsync());
    }

    [TestMethod]
    public async Task ReservedUserNames_RegistrationAndProfile_PreserveAccountsAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.ExpectedRecipient = "player+go@example.test";
        var client = new Registration.RegistrationClient(host.Channel);
        await using AtariGoDbContext context = host.Database.CreateContext();
        User owner = await context.Users.SingleAsync(user => user.UserName == "Owner");
        ProfileService profile = new ProfileService(context, host.Clock);

        foreach (string name in new[]
            { "gúest", "GÜEST", "Ｇｕｅｓｔ", "Gueſt", "Gu\u0190st", "\u0370Guest" })
        {
            RegisterAccountRequest request = ValidRequest();
            request.UserName = name;
            host.Clock.Advance(TimeSpan.FromMinutes(1));

            RegisterAccountResponse registration = await client.RegisterAccountAsync(request);
            if (registration.Result == RegistrationResult.VerificationRequired)
            {
                registration = await client.ConfirmRegistrationAsync(new ConfirmRegistrationRequest
                {
                    RegistrationToken = registration.RegistrationToken,
                    Code = host.Email.Codes.Last()
                });
            }
            ProfileUpdateResult update = await profile.UpdateAsync(
                new ProfileUpdateInput(owner.UserId, name, 1), CancellationToken.None);

            Assert.AreEqual(RegistrationResult.ReservedUserName, registration.Result, name);
            Assert.AreEqual(ProfileUpdateStatus.InvalidUserName, update.Status, name);
        }

        Assert.AreEqual("Owner", await context.Users.AsNoTracking()
            .Where(user => user.UserId == owner.UserId).Select(user => user.UserName)
            .SingleAsync());
        Assert.AreEqual(2, await context.Users.CountAsync());
        Assert.AreEqual(2, await context.Credentials.CountAsync());
    }

    private static RegisterAccountRequest ValidRequest()
    {
        return new RegisterAccountRequest
        {
            UserName = " Muñoz ",
            Email = " player+go@example.test ",
            Password = " ValidPassword9 ",
            PasswordConfirmation = " ValidPassword9 "
        };
    }
}
