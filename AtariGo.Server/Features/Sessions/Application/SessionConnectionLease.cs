using System.Threading.Channels;

using AtariGo.Contracts;

namespace AtariGo.Server.Features.Sessions.Application;

public sealed class SessionConnectionLease : IDisposable
{
    private readonly CancellationTokenSource _connectionCancellation =
        new CancellationTokenSource();

    internal SessionConnectionLease(SessionConnectionInfo connectionInfo)
    {
        ConnectionInfo = connectionInfo;
        OutboundEvents = Channel.CreateBounded<SessionServerEvent>(
            new BoundedChannelOptions(SessionConnectionRegistry.MaximumQueuedEvents)
            {
                SingleReader = true,
                SingleWriter = false,
                FullMode = BoundedChannelFullMode.Wait
            });
    }

    public SessionConnectionInfo ConnectionInfo
    {
        get; internal set;
    }

    public Channel<SessionServerEvent> OutboundEvents
    {
        get;
    }

    public CancellationToken CancellationToken =>
        _connectionCancellation.Token;

    public bool IsRevoked { get; private set; }

    public bool WasPasswordChanged { get; private set; }

    internal void Revoke(bool passwordChanged = false)
    {
        WasPasswordChanged = passwordChanged;
        IsRevoked = true;
        Stop();
    }

    public void Dispose()
    {
        _connectionCancellation.Dispose();
    }

    internal void Stop()
    {
        OutboundEvents.Writer.TryComplete();
        _connectionCancellation.Cancel();
    }
}
