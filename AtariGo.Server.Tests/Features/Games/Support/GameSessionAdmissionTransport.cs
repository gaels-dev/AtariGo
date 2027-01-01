using Grpc.Core;

using AtariGo.Contracts;

namespace AtariGo.Server.Tests.Features.Games.Support;

internal sealed class GameSessionAdmissionTransport : IAsyncStreamReader<GameSessionClientEvent>,
    IServerStreamWriter<GameSessionServerEvent>
{
    private readonly bool _hasEvent;
    private bool _read;

    public GameSessionAdmissionTransport(GameSessionClientEvent? firstEvent)
    {
        Current = firstEvent ?? new GameSessionClientEvent();
        _hasEvent = firstEvent is not null;
    }

    public GameSessionClientEvent Current { get; }

    public WriteOptions? WriteOptions { get; set; }

    public Exception? ReadFailure { get; set; }

    public Action? BeforeReadFailure { get; set; }

    public Task<bool> MoveNext(CancellationToken cancellationToken)
    {
        if (ReadFailure is not null)
        {
            BeforeReadFailure?.Invoke();
            throw ReadFailure;
        }
        cancellationToken.ThrowIfCancellationRequested();
        if (_read)
        {
            throw new InvalidOperationException("The rejected stream cannot read another event.");
        }
        _read = true;
        return Task.FromResult(_hasEvent);
    }

    public Task WriteAsync(GameSessionServerEvent message)
    {
        throw new InvalidOperationException("The rejected stream cannot publish game events.");
    }
}
