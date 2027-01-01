using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using AtariGo.Contracts;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Features.Authentication.Application.Credentials;
using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;
using AtariGo.Server.Features.Authentication.Transport;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Infrastructure.Email;
using AtariGo.Server.Infrastructure.Security;
using AtariGo.Server.Tests.Features.Authentication.Transport.PasswordRecovery;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

internal sealed class AuthenticationTransportTestContext : IAsyncDisposable
{
    public const string OriginalPassword = "OriginalSecret8";
    public const string NewPassword = " NewSecret9 ";
    private const int TestKeyLength = 64;
    private const int RequestLimit = 100;
    private static readonly TimeSpan sessionLifetime = TimeSpan.FromHours(1);
    private readonly ServiceProvider _services;

    private AuthenticationTransportTestContext(SqlServerTestDatabase database,
        IInterceptor? interceptor)
    {
        Database = database;
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddDbContext<AtariGoDbContext>(options =>
        {
            options.UseSqlServer(Database.ConnectionString);
            if (interceptor is not null)
            {
                options.AddInterceptors(interceptor);
            }
        });
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IEmailSender>(Email);
        services.Configure<PasswordRecoveryOptions>(options =>
        {
            options.HmacKey = new string('K', TestKeyLength);
            options.IpRequestsPerHour = RequestLimit;
        });
        RegisterServices(services);
        _services = services.BuildServiceProvider();
    }

    public SqlServerTestDatabase Database { get; }

    public ManualTimeProvider Clock { get; } = new ManualTimeProvider();

    public RecordingEmailSender Email { get; } = new RecordingEmailSender();

    public static async Task<AuthenticationTransportTestContext> CreateAsync(
        IInterceptor? interceptor = null)
    {
        var context = new AuthenticationTransportTestContext(
            await SqlServerTestDatabase.CreateAsync(), interceptor);
        try
        {
            await context.SeedAsync();
            return context;
        }
        catch
        {
            await context.DisposeAsync();
            throw;
        }
    }

    public async Task<TResponse> CallAsync<TService, TResponse>(
        Func<TService, AuthenticationTestCallContext, Task<TResponse>> operation,
        string? sessionToken = null) where TService : notnull
    {
        await using AsyncServiceScope scope = _services.CreateAsyncScope();
        var call = new AuthenticationTestCallContext();
        if (sessionToken is not null)
        {
            call.RequestHeaders.Add("authorization", "Bearer " + sessionToken);
        }
        return await operation(scope.ServiceProvider.GetRequiredService<TService>(), call);
    }

    public Task<LoginResponse> LoginAsync(string password = OriginalPassword)
    {
        return CallAsync<AuthenticationGrpcService, LoginResponse>((service, call) =>
            service.Login(new LoginRequest
            {
                Identifier = "Owner", Password = password, CultureName = "es-MX"
            }, call));
    }

    public Task<LoginResponse> VerifyAsync(string token, string code)
    {
        return CallAsync<AuthenticationGrpcService, LoginResponse>((service, call) =>
            service.VerifyLoginCode(new VerifyLoginCodeRequest
            {
                ChallengeToken = token, Code = code
            }, call));
    }

    public Task<PasswordRecoveryResponse> RequestRecoveryAsync()
    {
        return CallAsync<PasswordRecoveryGrpcService, PasswordRecoveryResponse>((service, call) =>
            service.RequestPasswordRecovery(new PasswordRecoveryRequest
            {
                Identifier = "Owner"
            }, call));
    }

    public Task<PasswordRecoveryResponse> ResetAsync(string code)
    {
        return CallAsync<PasswordRecoveryGrpcService, PasswordRecoveryResponse>((service, call) =>
            service.ResetPassword(new ResetPasswordRequest
            {
                Identifier = "Owner", Code = code,
                NewPassword = NewPassword, Confirmation = NewPassword
            }, call));
    }

    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await Database.DisposeAsync();
    }

    private static void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<RegistrationValidator>();
        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddSingleton<PendingRegistrationStore>();
        services.AddScoped<RegistrationCodeService>();
        services.AddScoped<RegistrationVerificationService>();
        services.AddSingleton<RecoveryCodeProtector>();
        services.AddSingleton<RecoverySessionRevoker>();
        services.AddScoped<RecoveryCodeDelivery>();
        services.AddScoped<PasswordResetWriter>();
        services.AddScoped<IPasswordRecoveryService, PasswordRecoveryService>();
        services.AddScoped<ICredentialsService, CredentialsService>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddLoginVerification();
        services.AddSingleton<ISessionTokenProvider, SessionTokenProvider>();
        services.AddSingleton<ISessionConnectionRegistry, SessionConnectionRegistry>();
        services.AddSingleton<GameOperationGate>();
        services.AddSingleton<IGameSessionRegistry, GameSessionRegistry>();
        services.AddScoped<AuthenticationGrpcService>();
        services.AddScoped<RegistrationGrpcService>();
        services.AddScoped<PasswordRecoveryGrpcService>();
        services.AddScoped<CredentialsGrpcService>();
    }

    private async Task SeedAsync()
    {
        await using AtariGoDbContext context = Database.CreateContext();
        DateTime now = Clock.GetUtcNow().UtcDateTime;
        foreach (string name in new[] { "Owner", "Other" })
        {
            var user = new User
            {
                UserName = name, Email = name + "@example.test",
                State = DatabaseValues.AccountStates.Active, RegistrationDate = now
            };
            user.Credential = new Credential
            {
                PasswordHash = new PasswordHasher<User>().HashPassword(user, OriginalPassword)
            };
            user.Sessions.Add(new AtariGo.Server.Data.Entities.Session
            {
                SessionTokenHash = new SessionTokenProvider().Hash(name),
                State = DatabaseValues.SessionStates.Active,
                StartedAt = now, LastActivityAt = now, ExpiresAt = now.Add(sessionLifetime)
            });
            context.Users.Add(user);
        }
        await context.SaveChangesAsync();
    }
}
