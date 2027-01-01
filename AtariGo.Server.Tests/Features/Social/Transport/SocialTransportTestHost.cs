using System.Net;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using AtariGo.Server.Features.Social.Application.Friends;
using AtariGo.Server.Features.Social.Application.Friendships;
using AtariGo.Server.Features.Social.Transport;

namespace AtariGo.Server.Tests.Features.Social.Transport;

internal sealed class SocialTransportTestHost : IAsyncDisposable
{
    private const int DynamicPort = 0;
    private readonly WebApplication _application;

    private SocialTransportTestHost(WebApplication application)
    {
        _application = application;
    }

    public string Address => _application.Urls.Single();

    public static async Task<SocialTransportTestHost> StartAsync(
        IFriendService? friendService = null, IFriendshipsService? friendshipsService = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, DynamicPort,
            endpoint => endpoint.Protocols = HttpProtocols.Http2));
        builder.Services.AddGrpc();
        if (friendService is not null)
        {
            builder.Services.AddSingleton(friendService);
        }
        if (friendshipsService is not null)
        {
            builder.Services.AddSingleton(friendshipsService);
        }
        WebApplication application = builder.Build();
        if (friendService is not null)
        {
            application.MapGrpcService<FriendDirectoryGrpcService>();
        }
        if (friendshipsService is not null)
        {
            application.MapGrpcService<FriendshipsGrpcService>();
        }
        try
        {
            await application.StartAsync();
            return new SocialTransportTestHost(application);
        }
        catch
        {
            await application.DisposeAsync();
            throw;
        }
    }

    public ValueTask DisposeAsync()
    {
        return _application.DisposeAsync();
    }
}
