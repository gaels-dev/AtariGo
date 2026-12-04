using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AtariGo.Contracts;
using AtariGo.Server.Application.Profile;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Tests.PasswordRecovery;
using ProfileUpdateStatus = AtariGo.Server.Application.Profile.ProfileUpdateStatus;

namespace AtariGo.Server.Tests.Authentication;
[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed class RegistrationGrpcServiceTests
{
    [TestMethod]
    [DataRow("MatchesResponseResult")]
    [DataRow("MatchesUserEmail")]
    [DataRow("MatchesUserState")]
    [DataRow("MatchesUserCredentialPasswordHashValidPassword9")]
    [DataRow("MatchesContextAuthenticationCodesCountAsync")]
    [DataRow("MatchesSessionUserIdUserUserId")]
    [DataRow("MatchesHostEmailCodesCount")]
    public async Task RegisterAccount_ValidRequest_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        var client = new Registration.RegistrationClient(host.Channel);
        RegisterAccountResponse response = await client.RegisterAccountAsync(ValidRequest());
        await using AtariGoDbContext context = host.Database.CreateContext();
        User user = await context.Users.Include(
            account => account.Credential).Include(account => account.Profile).SingleAsync(
            account => account.UserName == "Muñoz");
        observations["MatchesResponseResult"] = (
            (object? )(RegistrationResult.Success),
            (object? )(response.Result));
        observations["MatchesUserEmail"] = (
            (object? )("player+go@example.test"),
            (object? )(user.Email));
        observations["MatchesUserState"] = ((object? )("Active"), (object? )(user.State));
        observations["MatchesUserCredentialPasswordHashValidPassword9"] = (
            (object? )(PasswordVerificationResult.Success),
            (object? )(new PasswordHasher<User>().VerifyHashedPassword(
                user,
                user.Credential!.PasswordHash,
                " ValidPassword9 ")));
        observations["MatchesContextAuthenticationCodesCountAsync"] = (
            (object? )(0),
            (object? )(await context.AuthenticationCodes.CountAsync()));
        observations["MatchesSessionUserIdUserUserId"] = (
            (object? )(0),
            (object? )(await context.Sessions.CountAsync(
                session => session.UserId == user.UserId)));
        observations["MatchesHostEmailCodesCount"] = (
            (object? )(0),
            (object? )(host.Email.Codes.Count));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("HasUserProfile")]
    [DataRow("HasUserCredential")]
    public async Task RegisterAccount_ValidRequest_ProvidesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        var client = new Registration.RegistrationClient(host.Channel);
        RegisterAccountResponse response = await client.RegisterAccountAsync(ValidRequest());
        await using AtariGoDbContext context = host.Database.CreateContext();
        User user = await context.Users.Include(
            account => account.Credential).Include(account => account.Profile).SingleAsync(
            account => account.UserName == "Muñoz");
        observations["HasUserProfile"] = user.Profile;
        observations["HasUserCredential"] = user.Credential;
        _ = new PasswordHasher<User>().VerifyHashedPassword(
            user,
            user.Credential!.PasswordHash,
            " ValidPassword9 ");
        _ = await context.AuthenticationCodes.CountAsync();
        _ = await context.Sessions.CountAsync(session => session.UserId == user.UserId);
        object? actualObservation = observations[observationName];
        Assert.IsNotNull(actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesClientRegisterAccountAsyncInvalidNameResult")]
    [DataRow("MatchesClientRegisterAccountAsyncInvalidEmailResult")]
    [DataRow("MatchesClientRegisterAccountAsyncDuplicateNameResult")]
    [DataRow("MatchesClientRegisterAccountAsyncDuplicateEmailResult")]
    [DataRow("MatchesContextUsersCountAsync")]
    [DataRow("MatchesContextCredentialsCountAsync")]
    [DataRow("MatchesContextAuthenticationCodesCountAsync")]
    public async Task RegisterAccount_InvalidAndDuplicateRequests_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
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
        observations["MatchesClientRegisterAccountAsyncInvalidNameResult"] = (
            (object? )(RegistrationResult.Error),
            (object? )((await client.RegisterAccountAsync(invalidName)).Result));
        observations["MatchesClientRegisterAccountAsyncInvalidEmailResult"] = (
            (object? )(RegistrationResult.Error),
            (object? )((await client.RegisterAccountAsync(invalidEmail)).Result));
        observations["MatchesClientRegisterAccountAsyncDuplicateNameResult"] = (
            (object? )(RegistrationResult.UsernameTaken),
            (object? )((await client.RegisterAccountAsync(duplicateName)).Result));
        observations["MatchesClientRegisterAccountAsyncDuplicateEmailResult"] = (
            (object? )(RegistrationResult.EmailTaken),
            (object? )((await client.RegisterAccountAsync(duplicateEmail)).Result));
        await using AtariGoDbContext context = host.Database.CreateContext();
        observations["MatchesContextUsersCountAsync"] = (
            (object? )(2),
            (object? )(await context.Users.CountAsync()));
        observations["MatchesContextCredentialsCountAsync"] = (
            (object? )(2),
            (object? )(await context.Credentials.CountAsync()));
        observations["MatchesContextAuthenticationCodesCountAsync"] = (
            (object? )(0),
            (object? )(await context.AuthenticationCodes.CountAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ReservedUserNames_RegistrationAndProfile_MatchesRegistrationResultAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        var client = new Registration.RegistrationClient(host.Channel);
        await using AtariGoDbContext context = host.Database.CreateContext();
        User owner = await context.Users.SingleAsync(user => user.UserName == "Owner");
        ProfileService profile = new ProfileService(context, host.Clock);
        foreach (string name in new[]
        {
            "gúest",
            "GÜEST",
            "Ｇｕｅｓｔ",
            "Gueſt",
            "Gu\u0190st",
            "\u0370Guest"
        }

        )
        {
            RegisterAccountRequest request = ValidRequest();
            request.UserName = name;
            RegisterAccountResponse registration = await client.RegisterAccountAsync(request);
            ProfileUpdateResult update = await profile.UpdateAsync(
                new ProfileUpdateInput(owner.UserId, name, 1),
                CancellationToken.None);
            Assert.AreEqual(RegistrationResult.ReservedUserName, registration.Result, name);
        }

        _ = await context.Users.AsNoTracking().Where(
            user => user.UserId == owner.UserId).Select(user => user.UserName).SingleAsync();
        _ = await context.Users.CountAsync();
        _ = await context.Credentials.CountAsync();
    }


    [TestMethod]
    public async Task ReservedUserNames_RegistrationAndProfile_MatchesUpdateStatus2Async()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        var client = new Registration.RegistrationClient(host.Channel);
        await using AtariGoDbContext context = host.Database.CreateContext();
        User owner = await context.Users.SingleAsync(user => user.UserName == "Owner");
        ProfileService profile = new ProfileService(context, host.Clock);
        foreach (string name in new[]
        {
            "gúest",
            "GÜEST",
            "Ｇｕｅｓｔ",
            "Gueſt",
            "Gu\u0190st",
            "\u0370Guest"
        }

        )
        {
            RegisterAccountRequest request = ValidRequest();
            request.UserName = name;
            RegisterAccountResponse registration = await client.RegisterAccountAsync(request);
            ProfileUpdateResult update = await profile.UpdateAsync(
                new ProfileUpdateInput(owner.UserId, name, 1),
                CancellationToken.None);
            Assert.AreEqual(ProfileUpdateStatus.InvalidUserName, update.Status, name);
        }

        _ = await context.Users.AsNoTracking().Where(
            user => user.UserId == owner.UserId).Select(user => user.UserName).SingleAsync();
        _ = await context.Users.CountAsync();
        _ = await context.Credentials.CountAsync();
    }


    [TestMethod]
    [DataRow("MatchesUserUserUserNameSingleAsync")]
    [DataRow("MatchesContextUsersCountAsync")]
    [DataRow("MatchesContextCredentialsCountAsync")]
    public async Task ReservedUserNames_RegistrationAndProfile_MatchesExpectedValues3Async(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        var client = new Registration.RegistrationClient(host.Channel);
        await using AtariGoDbContext context = host.Database.CreateContext();
        User owner = await context.Users.SingleAsync(user => user.UserName == "Owner");
        ProfileService profile = new ProfileService(context, host.Clock);
        foreach (string name in new[]
        {
            "gúest",
            "GÜEST",
            "Ｇｕｅｓｔ",
            "Gueſt",
            "Gu\u0190st",
            "\u0370Guest"
        }

        )
        {
            RegisterAccountRequest request = ValidRequest();
            request.UserName = name;
            RegisterAccountResponse registration = await client.RegisterAccountAsync(request);
            ProfileUpdateResult update = await profile.UpdateAsync(
                new ProfileUpdateInput(owner.UserId, name, 1),
                CancellationToken.None);
        }

        observations["MatchesUserUserUserNameSingleAsync"] = (
            (object? )("Owner"),
            (object? )(await context.Users.AsNoTracking().Where(
                user => user.UserId == owner.UserId).Select(user => user.UserName).SingleAsync()));
        observations["MatchesContextUsersCountAsync"] = (
            (object? )(2),
            (object? )(await context.Users.CountAsync()));
        observations["MatchesContextCredentialsCountAsync"] = (
            (object? )(2),
            (object? )(await context.Credentials.CountAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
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