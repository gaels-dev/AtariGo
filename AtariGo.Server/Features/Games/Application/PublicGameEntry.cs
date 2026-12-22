using AtariGo.Server.Features.Games.Application.Sessions;

namespace AtariGo.Server.Features.Games.Application;

public sealed class PublicGameEntry
{
    private readonly TaskCompletionSource<PublicGameEntryResult> _completion = new(
        TaskCreationOptions.RunContinuationsAsynchronously);
    private int _isCancelled;
    private GameSessionConnection? _blackConnection;
    private GameSessionConnection? _whiteConnection;

    public PublicGameEntry(DateTime startsAtUtc, DateTime expiresAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(expiresAtUtc, startsAtUtc);
        StartsAtUtc = startsAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public DateTime StartsAtUtc { get; }

    public DateTime ExpiresAtUtc { get; }

    public bool IsCancelled => Volatile.Read(ref _isCancelled) != 0;

    public Task<PublicGameEntryResult> Completion => _completion.Task;

    public void Cancel()
    {
        Interlocked.Exchange(ref _isCancelled, 1);
    }

    public void Complete(PublicGameEntryResult result)
    {
        if (_completion.TrySetResult(result))
        {
            _blackConnection = null;
            _whiteConnection = null;
        }
    }

    internal void Confirm(GameSessionConnection connection, DateTime now)
    {
        if (IsCancelled || now < StartsAtUtc || now >= ExpiresAtUtc)
        {
            return;
        }
        if (connection.StoneColor == GameSessionRules.BlackStoneColor)
        {
            _blackConnection = connection;
        }
        else
        {
            _whiteConnection = connection;
        }
    }

    internal GameConnectionPresence GetConfirmedPlayers(Func<GameSessionConnection, bool> isCurrent)
    {
        return new GameConnectionPresence(
            _blackConnection is not null && isCurrent(_blackConnection),
            _whiteConnection is not null && isCurrent(_whiteConnection));
    }
}
