using AtariGo.Client.Features.Games.Services;

namespace AtariGo.Client.Tests.Features.Games.Services;

internal sealed class StubGameSessionClient : IGameSessionClient
{
    public Queue<StubGameSessionStream> Streams { get; } = new();

    public int ConnectCount
    {
        get; private set;
    }

    public Exception? ConnectFailure
    {
        get; set;
    }

    public Task<IGameSessionStream> ConnectAsync(long gameId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ConnectCount++;
        if (ConnectFailure is not null)
        {
            throw ConnectFailure;
        }
        return Task.FromResult<IGameSessionStream>(Streams.Dequeue());
    }
}
