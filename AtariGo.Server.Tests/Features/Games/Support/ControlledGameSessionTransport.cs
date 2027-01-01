using System.Threading.Channels;

using Grpc.Core;

using AtariGo.Contracts;

namespace AtariGo.Server.Tests.Features.Games.Support;

internal sealed class ControlledGameSessionTransport : IAsyncStreamReader<GameSessionClientEvent>,
    IServerStreamWriter<GameSessionServerEvent>
{
    private readonly Channel<GameSessionClientEvent> _requests =
        Channel.CreateUnbounded<GameSessionClientEvent>();
    private readonly Channel<GameSessionServerEvent> _responses =
        Channel.CreateUnbounded<GameSessionServerEvent>();

    public GameSessionClientEvent Current { get; private set; } = new GameSessionClientEvent();

    public WriteOptions? WriteOptions { get; set; }

    public ValueTask SendAsync(GameSessionClientEvent clientEvent, CancellationToken token)
    {
        return _requests.Writer.WriteAsync(clientEvent, token);
    }

    public async Task<GameSessionServerEvent> ReadAsync(
        Func<GameSessionServerEvent, bool> predicate, CancellationToken token)
    {
        while (await _responses.Reader.WaitToReadAsync(token))
        {
            if (_responses.Reader.TryRead(out GameSessionServerEvent? serverEvent)
                && predicate(serverEvent))
            {
                return serverEvent;
            }
        }
        throw new InvalidOperationException("The stream ended before the requested event arrived.");
    }

    public void CompleteResponses()
    {
        _responses.Writer.TryComplete();
    }

    public void CompleteRequests()
    {
        _requests.Writer.TryComplete();
    }

    public async Task<bool> MoveNext(CancellationToken cancellationToken)
    {
        while (await _requests.Reader.WaitToReadAsync(cancellationToken))
        {
            if (_requests.Reader.TryRead(out GameSessionClientEvent? clientEvent))
            {
                Current = clientEvent;
                return true;
            }
        }
        return false;
    }

    public Task WriteAsync(GameSessionServerEvent message)
    {
        return WriteAsync(message, CancellationToken.None);
    }

    public Task WriteAsync(GameSessionServerEvent message, CancellationToken cancellationToken)
    {
        return _responses.Writer.WriteAsync(message, cancellationToken).AsTask();
    }
}
