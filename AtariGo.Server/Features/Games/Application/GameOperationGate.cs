using AtariGo.Server.Infrastructure.Concurrency;

namespace AtariGo.Server.Features.Games.Application;

public sealed class GameOperationGate : AsyncOperationGate
{
    private const int GateCount = 128;

    public GameOperationGate() : base(GateCount)
    {
    }

    public Task<AsyncOperationLease> EnterAsync(long gameId, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gameId);
        return AcquireAsync(unchecked((int)gameId), cancellationToken);
    }
}
