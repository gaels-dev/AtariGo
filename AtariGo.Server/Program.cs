using System.Data.Common;
using System.Globalization;
using System.Security.Cryptography.X509Certificates;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

using Grpc.AspNetCore.Server;
using Grpc.Core;

using AtariGo.Server.Features.Moderation.Transport;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Features.Leaderboard.Transport;
using AtariGo.Server.Features.Profiles.Transport;
using AtariGo.Contracts;
using AtariGo.GameLogic.Rules;
using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Features.Authentication.Application.Credentials;
using AtariGo.Server.Infrastructure.Email;
using AtariGo.Server.Features.Social.Application.Friends;
using AtariGo.Server.Features.Social.Application.Friendships;
using AtariGo.Server.Features.Games.Application.History;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Persistence;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Leaderboard.Application;
using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;
using AtariGo.Server.Features.Profiles.Application;
using AtariGo.Server.Features.Moderation.Application.Reports;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Features.Social.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Infrastructure.Diagnostics;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Features.Matchmaking.Transport;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Application.Invitations;
using AtariGo.Server.Features.Rooms.Transport;
using AtariGo.Server.Infrastructure.Security;
using AtariGo.Server.Features.Authentication.Transport;
using AtariGo.Server.Features.Social.Transport;
using AtariGo.Server.Features.Games.Transport;
using AtariGo.Server.Features.Sessions.Transport;

const int ConfigurationFailureExitCode = 1;
const int ConnectionProbeDelaySeconds = 10;
const int ConnectionProbeTimeoutSeconds = 5;

string logDirectory = Path.Combine(Environment.GetFolderPath(
    Environment.SpecialFolder.LocalApplicationData), "AtariGo", "logs");
await using var logWriter = new ServerLogFileWriter(logDirectory);
using var logProvider = new ServerFileLoggerProvider(logWriter);
ILogger startupLogger = logProvider.CreateLogger("AtariGo.Server");
WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Logging.AddProvider(logProvider);
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.Http2.KeepAlivePingDelay =
        TimeSpan.FromSeconds(ConnectionProbeDelaySeconds);
    options.Limits.Http2.KeepAlivePingTimeout =
        TimeSpan.FromSeconds(ConnectionProbeTimeoutSeconds);
});
X509Certificate2? lanCertificate;
try
{
    lanCertificate = LanEndpointSettings.Configure(builder);
}
catch (Exception exception)
{
    ServerFailureDiagnostics.Report(startupLogger, exception, "Configure server endpoint");
    Environment.ExitCode = ConfigurationFailureExitCode;
    return;
}

string? connectionString = builder.Configuration.GetConnectionString(
    DatabaseConnectionSettings.ConnectionName);
string? databaseFailure = GrpcFailureCodes.DatabaseUnavailable;

builder.Services.AddDbContext<AtariGoDbContext>(options =>
{
    options.UseSqlServer(connectionString);
    options.ConfigureWarnings(warnings => warnings.Ignore(CoreEventId.SaveChangesFailed,
        CoreEventId.QueryIterationFailed, RelationalEventId.CommandError,
        RelationalEventId.ConnectionError, RelationalEventId.TransactionError));
});
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddLoginVerification();
builder.Services.AddScoped<ICredentialsService, CredentialsService>();
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.AddOptions<PasswordRecoveryOptions>()
    .Bind(builder.Configuration.GetSection("PasswordRecovery"))
    .Validate(options => options.AccountRequestsPerHour > 0 && options.IpRequestsPerHour > 0
        && options.ResendSeconds >= PasswordRecoveryOptions.MinimumResendSeconds);
builder.Services.AddSingleton<RecoveryCodeProtector>();
builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<RecoveryCodeDelivery>();
builder.Services.AddScoped<PasswordResetWriter>();
builder.Services.AddSingleton<RecoverySessionRevoker>();
builder.Services.AddScoped<IPasswordRecoveryService, PasswordRecoveryService>();
builder.Services.AddScoped<IFriendService, FriendService>();
builder.Services.AddScoped<IFriendshipsService, FriendshipsService>();
builder.Services.AddSingleton<FriendMutationCoordinator>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();
builder.Services.AddSingleton<PendingRegistrationStore>();
builder.Services.AddScoped<RegistrationCodeService>();
builder.Services.AddScoped<RegistrationVerificationService>();
builder.Services.AddScoped<ILeaderboardService, LeaderboardService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IAccountSanctionService, AccountSanctionService>();
builder.Services.AddScoped<IGameHistoryService, GameHistoryService>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddScoped<IGameLifecycleService, GameLifecycleService>();
builder.Services.AddSingleton<GameRulesEngine>();
builder.Services.AddSingleton<GameReplayService>();
builder.Services.AddScoped<GamePersistenceService>();
builder.Services.AddScoped<GameActionProcessor>();
builder.Services.AddSingleton<GameOperationGate>();
builder.Services.AddSingleton<GameCoordinator>();
builder.Services.AddScoped<GameCommandService>();
builder.Services.AddHostedService(provider => new GameClockService(
    provider.GetRequiredService<GameCoordinator>(),
    provider.GetRequiredService<IGameSessionRegistry>(),
    provider.GetRequiredService<TimeProvider>(),
    provider.GetRequiredService<ILogger<GameClockService>>())
{
    IsDatabaseReady = databaseFailure is null
});
builder.Services.AddScoped<IGameSessionCatalog, GameSessionCatalog>();
builder.Services.AddSingleton<IGameSessionRegistry, GameSessionRegistry>();
builder.Services.AddSingleton<IGuestIdentityRegistry, GuestIdentityRegistry>();
builder.Services.AddSingleton<InMemoryPublicMatchmakingQueue>();
builder.Services.AddScoped<PublicMatchmakingService>();
builder.Services.AddSingleton<IRoomInvitationNotifier>(provider =>
    provider.GetRequiredService<ISessionConnectionRegistry>());
builder.Services.AddSingleton<IRoomsService, RoomsService>();
builder.Services.AddScoped<IRoomInvitationsService, RoomInvitationsService>();
builder.Services.AddSingleton<RoomInvitationEmailLimiter>();
builder.Services.AddScoped<RoomInvitationEmailDeliveryService>();
builder.Services.AddHostedService<RoomStateExpiryService>();
builder.Services.AddSingleton<ISessionConnectionRegistry, SessionConnectionRegistry>();
builder.Services.AddSingleton<RegistrationValidator>();
builder.Services.AddSingleton<ISessionTokenProvider, SessionTokenProvider>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services.AddGrpc(options =>
{
    options.EnableDetailedErrors = false;
    options.Interceptors.Add<GrpcServerErrorInterceptor>();
});

await using WebApplication? app = TryBuildApplication(builder, startupLogger);
if (app is null)
{
    lanCertificate?.Dispose();
    Environment.ExitCode = ConfigurationFailureExitCode;
    return;
}
if (lanCertificate is not null)
{
    app.Lifetime.ApplicationStopped.Register(lanCertificate.Dispose);
}

if (!DatabaseConnectionSettings.Validate(app.Configuration, app.Logger))
{
    lanCertificate?.Dispose();
    Environment.ExitCode = ConfigurationFailureExitCode;
    return;
}

using (IServiceScope scope = app.Services.CreateScope())
{
    databaseFailure = await DatabaseConnectionSettings.CheckDatabaseAsync(
        scope.ServiceProvider.GetRequiredService<AtariGoDbContext>(), CancellationToken.None,
        app.Logger);
    if (databaseFailure is null)
    {
        try
        {
            await scope.ServiceProvider.GetRequiredService<GamePersistenceService>()
                .CloseInterruptedGamesAsync(CancellationToken.None);
        }
        catch (Exception exception) when (exception is DbException or DbUpdateException)
        {
            databaseFailure = DatabaseConnectionSettings.ReportStartupFailure(exception,
                app.Logger, "recovering interrupted games");
        }
    }
}
app.UseRouting();
app.Use(async (HttpContext context, RequestDelegate next) =>
{
    if (databaseFailure is not null
        && context.GetEndpoint()?.Metadata.GetMetadata<GrpcMethodMetadata>() is not null)
    {
        context.Response.ContentType = "application/grpc";
        context.Response.Headers["grpc-status"] = ((int)StatusCode.FailedPrecondition)
            .ToString(CultureInfo.InvariantCulture);
        context.Response.Headers["grpc-message"] = Uri.EscapeDataString(
            DatabaseConnectionSettings.OperationFailureMessage);
        context.Response.Headers[GrpcFailureCodes.TrailerKey] = GrpcFailureCodes.ServerUnavailable;
        return;
    }
    await next(context);
});

app.MapGrpcService<AuthenticationGrpcService>();
app.MapGrpcService<CredentialsGrpcService>();
app.MapGrpcService<PasswordRecoveryGrpcService>();
app.MapGrpcService<FriendDirectoryGrpcService>();
app.MapGrpcService<FriendshipsGrpcService>();
app.MapGrpcService<RegistrationGrpcService>();
app.MapGrpcService<LeaderboardGrpcService>();
app.MapGrpcService<ProfileGrpcService>();
app.MapGrpcService<ReportsGrpcService>();
app.MapGrpcService<GameHistoryGrpcService>();
app.MapGrpcService<SessionGrpcService>();
app.MapGrpcService<RoomsGrpcService>();
app.MapGrpcService<RoomInvitationsGrpcService>();
app.MapGrpcService<GameLifecycleGrpcService>();
app.MapGrpcService<GameSessionGrpcService>();
app.MapGrpcService<MatchmakingGrpcService>();
app.MapGet("/", () =>
    "Communication with gRPC endpoints must be made through a gRPC client.");

try
{
    await app.RunAsync();
}
catch (Exception exception)
{
    ServerFailureDiagnostics.Report(startupLogger, exception, "Run server host");
    Environment.ExitCode = ConfigurationFailureExitCode;
}

static WebApplication? TryBuildApplication(WebApplicationBuilder builder, ILogger startupLogger)
{
    try
    {
        return builder.Build();
    }
    catch (Exception exception)
    {
        ServerFailureDiagnostics.Report(startupLogger, exception, "Build server host");
        return null;
    }
}
