using Grpc.Core;

using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Sessions.Services;

public sealed class GrpcSessionClient : ISessionClient
{
    private static readonly TimeSpan initialReconnectDelay =
        TimeSpan.FromSeconds(1);
    private static readonly TimeSpan maximumReconnectDelay =
        TimeSpan.FromSeconds(5);
    private const int ReconnectDelayMultiplier = 2;

    private readonly string _sessionToken;
    private readonly Session.SessionClient _client;

    public GrpcSessionClient(string sessionToken)
        : this(sessionToken, GrpcClientConnection.Shared.CallInvoker)
    {
    }

    public GrpcSessionClient(string sessionToken, CallInvoker callInvoker)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionToken);
        ArgumentNullException.ThrowIfNull(callInvoker);

        _sessionToken = sessionToken;
        _client = new Session.SessionClient(callInvoker);
    }

    public async Task RunRealtimeAsync(
        SessionRealtimeCallbacks callbacks,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(callbacks);
        TimeSpan reconnectDelay = initialReconnectDelay;

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                bool shouldReconnect = await ConnectAndReceiveAsync(
                    callbacks,
                    cancellationToken).ConfigureAwait(false);
                if (!shouldReconnect)
                {
                    return;
                }

                await Task.Delay(reconnectDelay, cancellationToken).ConfigureAwait(false);
                reconnectDelay = GetNextReconnectDelay(reconnectDelay);
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            System.Diagnostics.Trace.TraceInformation("Real-time session stopped by its owner.");
        }
    }

    public async Task LogoutAsync(
        CancellationToken cancellationToken = default)
    {
        await GrpcCallPolicy.ExecuteAsync(() => _client.LogoutAsync(
            new LogoutRequest(),
            GrpcCallPolicy.CreateOptions(
                cancellationToken,
                GrpcCallPolicy.CreateHeaders(_sessionToken))).ResponseAsync);
    }

    private async Task<bool> ConnectAndReceiveAsync(
        SessionRealtimeCallbacks callbacks,
        CancellationToken cancellationToken)
    {
        try
        {
            await ReceiveConnectionEventsAsync(callbacks, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (RpcException exception)
        {
            return HandleConnectionFailure(exception, callbacks);
        }
    }

    private async Task ReceiveConnectionEventsAsync(
        SessionRealtimeCallbacks callbacks,
        CancellationToken cancellationToken)
    {
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> call =
            _client.Connect(CreateRealtimeCallOptions(cancellationToken));
        await call.RequestStream.WriteAsync(new SessionClientEvent
        {
            ClientConnected = new ClientConnected()
        }, cancellationToken).ConfigureAwait(false);

        while (await call.ResponseStream.MoveNext(cancellationToken).ConfigureAwait(false))
        {
            callbacks.EventReceived(call.ResponseStream.Current);
        }
    }

    private bool HandleConnectionFailure(
        RpcException exception,
        SessionRealtimeCallbacks callbacks)
    {
        if (exception.StatusCode == StatusCode.Unauthenticated)
        {
            callbacks.SessionExpired(GrpcClientFailures.GetReason(exception));
            return false;
        }

        callbacks.ConnectionFailed(GrpcClientFailures.GetReason(exception));
        return true;
    }

    private CallOptions CreateRealtimeCallOptions(
        CancellationToken cancellationToken)
    {
        return new CallOptions(
            headers: GrpcCallPolicy.CreateHeaders(_sessionToken),
            cancellationToken: cancellationToken);
    }

    private static TimeSpan GetNextReconnectDelay(TimeSpan currentDelay)
    {
        TimeSpan nextDelay = TimeSpan.FromTicks(
            currentDelay.Ticks * ReconnectDelayMultiplier);
        return nextDelay <= maximumReconnectDelay
            ? nextDelay
            : maximumReconnectDelay;
    }
}
