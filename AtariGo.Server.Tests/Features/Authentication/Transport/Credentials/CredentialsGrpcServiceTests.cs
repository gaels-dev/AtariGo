using System.Net;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Server.Tests.Support;
using AtariGo.Contracts;
using AtariGo.Server.Infrastructure.Email;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Features.Authentication.Application.Credentials;
using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;
using AtariGo.Server.Features.Authentication.Transport;
using AtariGo.Server.Infrastructure.Security;
using AtariGo.Server.Tests.Features.Authentication.Transport.PasswordRecovery;

namespace AtariGo.Server.Tests.Features.Authentication.Transport.Credentials;

[TestClass]
[TestCategory("Integration")]
public sealed class CredentialsGrpcServiceTests
{
    private const string OriginalPassword = "OriginalSecret8";
    private const string NewPassword = " NewSecret9 ";
    private const int RequestTimeoutSeconds = 10;
    private const int DynamicPort = 0;

    [TestMethod]
    public async Task ChangePassword_AuthenticatedRequest_ChangesHashAndRevokesSessionAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await SeedAsync(database);
        await using WebApplication app = await StartServerAsync(database.ConnectionString);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Credentials.CredentialsClient(channel);
        await using AtariGoDbContext context = database.CreateContext();
        string otherHash = await context.Credentials.Where(credential => credential.UserId == 2)
            .Select(credential => credential.PasswordHash).SingleAsync();
        IGameSessionRegistry games = app.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateSessionGame());
        long sessionId = await context.Sessions.Select(session => session.SessionId).SingleAsync();
        using SessionConnectionLease presence = app.Services
            .GetRequiredService<ISessionConnectionRegistry>()
            .Register(new SessionConnectionInfo(sessionId, 1, "Owner"))!;
        ChangePasswordResponse response = await SendAsync(client, CreateRequest(), "owner");
        using IServiceScope scope = app.Services.CreateScope();
        IAuthenticationService authentication = scope.ServiceProvider
            .GetRequiredService<IAuthenticationService>();
        LoginOperationResult oldLogin = await authentication.LoginAsync(new LoginCommand
        {
            Identifier = "Owner",
            Password = OriginalPassword
        },
            CancellationToken.None);
        LoginOperationResult newLogin = await authentication.LoginAsync(new LoginCommand
        {
            Identifier = "Owner",
            Password = NewPassword
        },
            CancellationToken.None);
        SessionIdentity? session = await scope.ServiceProvider.GetRequiredService<ISessionService>()
            .ValidateSessionAsync("owner", CancellationToken.None);
        Credential saved = await context.Credentials.AsNoTracking()
            .SingleAsync(credential => credential.UserId == 1);
        Assert.AreEqual(PasswordChangeStatus.Changed, response.Status);
        Assert.AreEqual(LoginStatus.InvalidCredentials, oldLogin.Status);
        Assert.AreEqual(LoginStatus.ChallengeRequired, newLogin.Status);
        Assert.IsNull(session);
        Assert.IsTrue(game.IsRevoked);
        Assert.IsFalse(games.IsCurrent(game));
        Assert.IsTrue(presence.IsRevoked);
        Assert.IsTrue(presence.CancellationToken.IsCancellationRequested);
        Assert.IsNotNull(saved.PasswordChangedAt);
        Assert.AreNotEqual(NewPassword, saved.PasswordHash);
        Assert.AreEqual(otherHash, await context.Credentials
            .Where(credential => credential.UserId == 2)
            .Select(credential => credential.PasswordHash).SingleAsync());
    }

    [TestMethod]
    public async Task ChangePassword_InvalidRequests_LeavesCredentialUntouchedAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await SeedAsync(database);
        await using WebApplication app = await StartServerAsync(database.ConnectionString);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Credentials.CredentialsClient(channel);
        await using AtariGoDbContext context = database.CreateContext();
        string originalHash = await context.Credentials.Where(credential => credential.UserId == 1)
            .Select(credential => credential.PasswordHash).SingleAsync();
        (string Current, string Password, string Confirmation, PasswordChangeStatus Expected)[]
            invalidCases =
        {
            ("Wrong", NewPassword, NewPassword, PasswordChangeStatus.IncorrectCurrentPassword),
            (OriginalPassword, "short", "short", PasswordChangeStatus.InvalidNewPassword),
            (OriginalPassword, "lowercase9", "lowercase9",
                PasswordChangeStatus.InvalidNewPassword),
            (OriginalPassword, new string('A', 256), "Other",
                PasswordChangeStatus.InvalidNewPassword),
            (OriginalPassword, NewPassword, "Other", PasswordChangeStatus.ConfirmationMismatch)
        };
        foreach ((string current, string password, string confirmation,
            PasswordChangeStatus expected) in invalidCases)
        {
            var request = new ChangePasswordRequest
            {
                CurrentPassword = current,
                NewPassword = password,
                Confirmation = confirmation
            };
            Assert.AreEqual(expected, (await SendAsync(client, request, "owner")).Status);
        }
        RpcException expired = await Assert.ThrowsAsync<RpcException>(
            () => SendAsync(client, CreateRequest(), "expired"));
        RpcException guest = await Assert.ThrowsAsync<RpcException>(
            () => client.ChangePasswordAsync(CreateRequest(), headers: new Metadata
            {
                { "x-guest-credential", "guest" }
            }, deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync);
        Assert.AreEqual(StatusCode.Unauthenticated, expired.StatusCode);
        Assert.AreEqual(StatusCode.Unauthenticated, guest.StatusCode);
        Assert.AreEqual(originalHash, await context.Credentials
            .Where(credential => credential.UserId == 1)
            .Select(credential => credential.PasswordHash).SingleAsync());
    }

    [TestMethod]
    public async Task ChangePassword_ConflictAndWriteFailure_PreservesConfirmedCredentialAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await SeedAsync(database);
        var interceptor = new CredentialUpdateInterceptor();
        await using WebApplication app = await StartServerAsync(database.ConnectionString,
            interceptor);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Credentials.CredentialsClient(channel);
        await using AtariGoDbContext context = database.CreateContext();
        User owner = await context.Users.AsNoTracking().SingleAsync(user => user.UserId == 1);
        string concurrentPassword = "ConcurrentSecret8";
        string concurrentHash = new PasswordHasher<User>().HashPassword(owner, concurrentPassword);
        IGameSessionRegistry games = app.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateSessionGame());
        interceptor.BeforeUpdate = () => ReplaceHashAsync(database, concurrentHash);
        ChangePasswordResponse conflict = await SendAsync(client, CreateRequest(), "owner");
        interceptor.FailUpdate = true;
        ChangePasswordRequest request = CreateRequest();
        request.CurrentPassword = concurrentPassword;
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => SendAsync(client, request, "owner"));
        Assert.AreEqual(PasswordChangeStatus.CredentialChanged, conflict.Status);
        Assert.AreEqual(StatusCode.Unavailable, failure.StatusCode);
        Assert.IsFalse(game.IsRevoked);
        Assert.IsTrue(games.IsCurrent(game));
        Assert.IsTrue(await context.Sessions.AsNoTracking().AllAsync(session =>
            session.State == "Active"));
        Assert.AreEqual(DatabaseConnectionSettings.OperationFailureMessage, failure.Status.Detail);
        Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
            failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        Credential saved = await context.Credentials.AsNoTracking().SingleAsync(
            credential => credential.UserId == 1);
        Assert.AreEqual(concurrentHash, saved.PasswordHash);
        Assert.IsNull(saved.PasswordChangedAt);
    }

    [TestMethod]
    public async Task ChangePasswordAsync_UnpairedSurrogate_PreservesCredentialAndSessionAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await SeedAsync(database);
        await using AtariGoDbContext context = database.CreateContext();
        string originalHash = await context.Credentials.Where(credential => credential.UserId == 1)
            .Select(credential => credential.PasswordHash).SingleAsync();
        using ServiceProvider revocation = CreateRevocationServices();
        var service = new CredentialsService(context, new PasswordHasher<User>(),
            TimeProvider.System, revocation.GetRequiredService<RecoverySessionRevoker>());

        foreach (int code in new[] { 0xD800, 0xDBFF, 0xDC00, 0xDFFF })
        {
            var command = new ChangePasswordCommand
            {
                CurrentPassword = "secret" + (char)code,
                NewPassword = NewPassword,
                Confirmation = NewPassword
            };

            ChangePasswordResult result = await service.ChangePasswordAsync(
                new SessionIdentity(1, "Owner"), command, CancellationToken.None);

            Assert.AreEqual(ChangePasswordResult.IncorrectCurrentPassword, result);
        }

        Credential saved = await context.Credentials.AsNoTracking()
            .SingleAsync(credential => credential.UserId == 1);
        Assert.AreEqual(originalHash, saved.PasswordHash);
        Assert.IsNull(saved.PasswordChangedAt);
        Assert.AreEqual(1, await context.Sessions.CountAsync());
        Assert.AreEqual(0, await context.AuthenticationCodes.CountAsync());
    }

    [TestMethod]
    [DataRow(" x ")]
    [DataRow(" café\U0001F512 ")]
    public async Task ChangePasswordAsync_ExistingPassword_PreservesExactVerificationAsync(
        string password)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await SeedAsync(database);
        await using AtariGoDbContext context = database.CreateContext();
        User owner = await context.Users.AsNoTracking().SingleAsync(user => user.UserId == 1);
        var hasher = new PasswordHasher<User>();
        await ReplaceHashAsync(database, hasher.HashPassword(owner, password));
        using ServiceProvider revocation = CreateRevocationServices();
        var service = new CredentialsService(context, hasher, TimeProvider.System,
            revocation.GetRequiredService<RecoverySessionRevoker>());
        var command = new ChangePasswordCommand
        {
            CurrentPassword = password,
            NewPassword = NewPassword,
            Confirmation = NewPassword
        };

        ChangePasswordResult result = await service.ChangePasswordAsync(
            new SessionIdentity(1, "Owner"), command, CancellationToken.None);

        string savedHash = await context.Credentials.Where(credential => credential.UserId == 1)
            .Select(credential => credential.PasswordHash).SingleAsync();
        Assert.AreEqual(ChangePasswordResult.Changed, result);
        Assert.AreEqual(PasswordVerificationResult.Success,
            hasher.VerifyHashedPassword(owner, savedHash, NewPassword));
    }

    private static ServiceProvider CreateRevocationServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ISessionConnectionRegistry, SessionConnectionRegistry>();
        services.AddSingleton<GameOperationGate>();
        services.AddSingleton<IGameSessionRegistry, GameSessionRegistry>();
        services.AddSingleton<RecoverySessionRevoker>();
        return services.BuildServiceProvider();
    }

    private static GameSessionDefinition CreateSessionGame()
    {
        return new GameSessionDefinition
        {
            GameId = 1, CaptureGoal = 1, TurnTimeSeconds = 30,
            Player = new GameSessionParticipant("user:1", "Owner", "Black"),
            Opponent = new GameSessionParticipant("user:2", "Other", "White")
        };
    }

    private static Task<ChangePasswordResponse> SendAsync(
        Contracts.Credentials.CredentialsClient client, ChangePasswordRequest request, string token)
    {
        return client.ChangePasswordAsync(request,
            headers: new Metadata { { "authorization", "Bearer " + token } },
            deadline: DateTime.UtcNow.AddSeconds(RequestTimeoutSeconds)).ResponseAsync;
    }

    private static ChangePasswordRequest CreateRequest()
    {
        return new ChangePasswordRequest
        {
            CurrentPassword = OriginalPassword,
            NewPassword = NewPassword,
            Confirmation = NewPassword
        };
    }

    private static async Task ReplaceHashAsync(SqlServerTestDatabase database, string hash)
    {
        await using AtariGoDbContext context = database.CreateContext();
        await context.Credentials.Where(credential => credential.UserId == 1)
            .ExecuteUpdateAsync(setters => setters.SetProperty(
                credential => credential.PasswordHash, hash));
    }

    private static async Task<WebApplication> StartServerAsync(string connectionString,
        CredentialUpdateInterceptor? interceptor = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, DynamicPort,
            endpoint => endpoint.Protocols = HttpProtocols.Http2));
        builder.Services.AddGrpc();
        builder.Services.AddDbContext<AtariGoDbContext>(options =>
            ConfigureDatabase(options, connectionString, interceptor));
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<ISessionTokenProvider, SessionTokenProvider>();
        builder.Services.AddSingleton<ISessionConnectionRegistry, SessionConnectionRegistry>();
        builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        builder.Services.AddSingleton<GameOperationGate>();
        builder.Services.AddSingleton<IGameSessionRegistry, GameSessionRegistry>();
        builder.Services.AddSingleton<RecoverySessionRevoker>();
        builder.Services.AddScoped<ICredentialsService, CredentialsService>();
        builder.Services.AddLoginVerification();
        builder.Services.AddSingleton<IEmailSender, RecordingEmailSender>();
        builder.Services.Configure<PasswordRecoveryOptions>(options =>
            options.HmacKey = new string('K', 64));
        builder.Services.AddScoped<ISessionService, SessionService>();
        WebApplication app = builder.Build();
        app.MapGrpcService<CredentialsGrpcService>();
        await app.StartAsync();
        return app;
    }

    private static void ConfigureDatabase(DbContextOptionsBuilder options, string connectionString,
        CredentialUpdateInterceptor? interceptor)
    {
        options.UseSqlServer(connectionString);
        if (interceptor is not null)
        {
            options.AddInterceptors(interceptor);
        }
    }

    private static async Task SeedAsync(SqlServerTestDatabase database)
    {
        await using AtariGoDbContext context = database.CreateContext();
        User owner = CreateUser("Owner");
        owner.Sessions.Add(new AtariGo.Server.Data.Entities.Session
        {
            SessionTokenHash = new SessionTokenProvider().Hash("owner"),
            State = "Active",
            StartedAt = DateTime.UtcNow,
            LastActivityAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddHours(1)
        });
        context.Users.Add(owner);
        context.Users.Add(CreateUser("Other"));
        await context.SaveChangesAsync();
    }

    private static User CreateUser(string name)
    {
        var user = new User
        {
            UserName = name,
            Email = name + "@example.test",
            State = "Active",
            RegistrationDate = DateTime.UtcNow
        };
        user.Credential = new Credential
        {
            PasswordHash = new PasswordHasher<User>().HashPassword(user, OriginalPassword)
        };
        return user;
    }
}
