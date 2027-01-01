using System.Net;

using Microsoft.AspNetCore.Http;

using Grpc.Core;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

internal sealed class AuthenticationTestCallContext : ServerCallContext
{
    private readonly CancellationToken _cancellationToken;

    public AuthenticationTestCallContext(CancellationToken cancellationToken = default)
    {
        _cancellationToken = cancellationToken;
        HttpContext.Connection.RemoteIpAddress = IPAddress.Loopback;
        UserState["__HttpContext"] = HttpContext;
    }

    public DefaultHttpContext HttpContext { get; } = new DefaultHttpContext();

    protected override string MethodCore => "Authentication.Test";

    protected override string HostCore => "localhost";

    protected override string PeerCore => "test";

    protected override DateTime DeadlineCore => DateTime.MaxValue;

    protected override Metadata RequestHeadersCore { get; } = new Metadata();

    protected override CancellationToken CancellationTokenCore => _cancellationToken;

    protected override Metadata ResponseTrailersCore { get; } = new Metadata();

    protected override Status StatusCore { get; set; }

    protected override WriteOptions? WriteOptionsCore { get; set; }

    protected override AuthContext AuthContextCore => new AuthContext(null,
        new Dictionary<string, List<AuthProperty>>());

    protected override ContextPropagationToken CreatePropagationTokenCore(
        ContextPropagationOptions? options)
    {
        throw new NotSupportedException();
    }

    protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders)
    {
        return Task.CompletedTask;
    }
}
