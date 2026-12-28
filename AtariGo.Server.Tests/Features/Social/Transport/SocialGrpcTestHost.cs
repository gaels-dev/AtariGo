using System.Net;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using AtariGo.Server.Tests.Features.Moderation.Support;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Tests.Features.Social.Support;
using AtariGo.Server.Infrastructure.Email;
using AtariGo.Server.Features.Social.Application.Friends;
using AtariGo.Server.Features.Social.Application.Friendships;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Features.Social.Application;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Application.Invitations;
using AtariGo.Server.Features.Rooms.Transport;
using AtariGo.Server.Features.Social.Transport;
using AtariGo.Server.Features.Sessions.Transport;

namespace AtariGo.Server.Tests.Features.Social.Transport;

internal sealed class SocialGrpcTestHost : IAsyncDisposable
{
    private const int DynamicPort = 0;

    private readonly WebApplication _app;

    private SocialGrpcTestHost(WebApplication app, SocialTestDatabase database)
    {
        _app = app;
        Database = database;
    }

    public string Address => _app.Urls.Single();

    public IServiceProvider Services => _app.Services;

    public SocialTestDatabase Database
    {
        get;
    }

    public static async Task<SocialGrpcTestHost> StartAsync(
        IFriendService? friendService = null,
        IFriendshipsService? friendshipsService = null,
        IEmailSender? emailSender = null)
    {
        SocialTestDatabase database = await SocialTestDatabase.CreateAsync();
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, DynamicPort,
            endpoint => endpoint.Protocols = HttpProtocols.Http2));
        builder.Services.AddGrpc();
        builder.Services.AddScoped(_ => database.CreateContext());
        builder.Services.AddScoped<ISessionService, SocialTestSessionService>();
        builder.Services.AddScoped<IFriendService, FriendService>();
        if (friendService is not null)
        {
            builder.Services.AddSingleton(friendService);
        }
        builder.Services.AddScoped<IFriendshipsService, FriendshipsService>();
        if (friendshipsService is not null)
        {
            builder.Services.AddSingleton(friendshipsService);
        }
        builder.Services.AddSingleton<ISessionConnectionRegistry, SessionConnectionRegistry>();
        builder.Services.AddSingleton<IRoomInvitationNotifier>(provider =>
            provider.GetRequiredService<ISessionConnectionRegistry>());
        builder.Services.AddSingleton<IRoomsService, RoomsService>();
        builder.Services.AddSingleton<IAccountSanctionService,
            AllowAllAccountSanctionService>();
        builder.Services.AddScoped<IRoomInvitationsService, RoomInvitationsService>();
        builder.Services.AddOptions<SmtpOptions>();
        builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
        if (emailSender is not null)
        {
            builder.Services.AddSingleton(emailSender);
        }
        builder.Services.AddSingleton<EmailDeliveryService>();
        builder.Services.AddSingleton<RoomInvitationEmailLimiter>();
        builder.Services.AddScoped<RoomInvitationEmailDeliveryService>();
        builder.Services.AddSingleton<FriendMutationCoordinator>();
        builder.Services.AddSingleton(TimeProvider.System);
        WebApplication app = builder.Build();
        app.MapGrpcService<FriendDirectoryGrpcService>();
        app.MapGrpcService<FriendshipsGrpcService>();
        app.MapGrpcService<SessionGrpcService>();
        app.MapGrpcService<RoomsGrpcService>();
        app.MapGrpcService<RoomInvitationsGrpcService>();
        await app.StartAsync();
        return new SocialGrpcTestHost(app, database);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await Database.DisposeAsync();
    }
}
