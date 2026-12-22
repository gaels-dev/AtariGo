using Grpc.Core;

using AtariGo.Contracts;

namespace AtariGo.Server.Tests.Features.Sessions.Transport;

internal sealed class SessionTestCall : ServerCallContext,
    IAsyncStreamReader<SessionClientEvent>, IServerStreamWriter<SessionServerEvent>
{
    private readonly string _method;
    private readonly CancellationTokenSource _cancellation;
    private bool _connected;

    public SessionTestCall(string method, CancellationTokenSource cancellation)
    {
        _method = method;
        _cancellation = cancellation;
    }

    public SessionClientEvent Current { get; } = new SessionClientEvent
    {
        ClientConnected = new ClientConnected()
    };

    public SessionServerEvent? WrittenEvent { get; private set; }

    protected override string MethodCore => _method;
    protected override string HostCore => "localhost";
    protected override string PeerCore => "test";
    protected override DateTime DeadlineCore => DateTime.MaxValue;
    protected override Metadata RequestHeadersCore { get; } = new Metadata
    {
        { "authorization", "Bearer host" }
    };

    protected override CancellationToken CancellationTokenCore => _cancellation.Token;
    protected override Metadata ResponseTrailersCore { get; } = new Metadata();
    protected override Status StatusCore { get; set; }
    protected override WriteOptions? WriteOptionsCore { get; set; }
    protected override AuthContext AuthContextCore => new AuthContext(null,
        new Dictionary<string, List<AuthProperty>>());

    public Task<bool> MoveNext(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        bool hasEvent = !_connected;
        _connected = true;
        return Task.FromResult(hasEvent);
    }

    public Task WriteAsync(SessionServerEvent message)
    {
        return WriteAsync(message, CancellationToken.None);
    }

    public Task WriteAsync(SessionServerEvent message, CancellationToken cancellationToken)
    {
        WrittenEvent = message;
        _cancellation.Cancel();
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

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
