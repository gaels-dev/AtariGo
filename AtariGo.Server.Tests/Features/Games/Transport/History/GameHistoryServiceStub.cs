using AtariGo.Server.Features.Games.Application.History;
using AtariGo.Server.Features.Sessions.Application;

namespace AtariGo.Server.Tests.Features.Games.Transport.History;

internal sealed class GameHistoryServiceStub : IGameHistoryService
{
    public IReadOnlyList<GameHistoryEntry> Entries { get; init; } = Array.Empty<GameHistoryEntry>();

    public Exception? Failure { get; init; }

    public SessionIdentity? LastIdentity { get; private set; }

    public Task<IReadOnlyList<GameHistoryEntry>> ListGamesByPlayerAsync(
        SessionIdentity identity, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(identity);
        LastIdentity = identity;
        return Failure is null ? Task.FromResult(Entries)
            : Task.FromException<IReadOnlyList<GameHistoryEntry>>(Failure);
    }
}
