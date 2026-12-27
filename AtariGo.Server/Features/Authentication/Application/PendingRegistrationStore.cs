using AtariGo.Server.Infrastructure.Concurrency;

namespace AtariGo.Server.Features.Authentication.Application;

public sealed class PendingRegistrationStore : IDisposable
{
    private const int GateCount = 128;
    private const int MaximumEntries = 10000;
    private const int MaximumEmailRequests = 5;
    private static readonly TimeSpan resendDelay = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan requestWindow = TimeSpan.FromHours(1);
    private static readonly TimeSpan cleanupInterval = TimeSpan.FromMinutes(1);
    private readonly object _sync = new object();
    private readonly Dictionary<string, PendingRegistration> _pending = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Queue<DateTime>> _emails =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly AsyncOperationGate _operations = new AsyncOperationGate(GateCount);
    private readonly TimeProvider _timeProvider;
    private readonly ITimer _cleanupTimer;
    private bool _isDisposed;

    public PendingRegistrationStore(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _timeProvider = timeProvider;
        _cleanupTimer = timeProvider.CreateTimer(CleanExpired, null, cleanupInterval,
            cleanupInterval);
    }

    public bool TryReserveEmail(string email)
    {
        lock (_sync)
        {
            DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
            if (_isDisposed)
            {
                return false;
            }
            RemoveExpired(now);
            _emails.TryGetValue(email, out Queue<DateTime>? history);
            if (history is null)
            {
                if (_emails.Count >= MaximumEntries)
                {
                    return false;
                }
                history = new Queue<DateTime>();
                _emails.Add(email, history);
            }
            if (history.Count >= MaximumEmailRequests
                || history.Count > 0 && history.Last().Add(resendDelay) > now)
            {
                return false;
            }
            history.Enqueue(now);
            return true;
        }
    }

    public bool TryAdd(PendingRegistration pending)
    {
        lock (_sync)
        {
            if (_isDisposed)
            {
                return false;
            }
            RemoveExpired(_timeProvider.GetUtcNow().UtcDateTime);
            return _pending.Count < MaximumEntries
                && _pending.TryAdd(pending.TokenHash, pending);
        }
    }

    public PendingRegistration? Find(string tokenHash)
    {
        lock (_sync)
        {
            if (_isDisposed)
            {
                return null;
            }
            RemoveExpired(_timeProvider.GetUtcNow().UtcDateTime);
            return _pending.GetValueOrDefault(tokenHash);
        }
    }

    public void Publish(PendingRegistration pending)
    {
        lock (_sync)
        {
            if (_pending.ContainsKey(pending.TokenHash))
            {
                _pending[pending.TokenHash] = pending;
            }
        }
    }

    public void Remove(string tokenHash)
    {
        lock (_sync)
        {
            _pending.Remove(tokenHash);
        }
    }

    public Task<AsyncOperationLease> EnterAsync(string tokenHash,
        CancellationToken cancellationToken)
    {
        return _operations.AcquireAsync(StringComparer.Ordinal.GetHashCode(tokenHash),
            cancellationToken);
    }

    public void Dispose()
    {
        lock (_sync)
        {
            _isDisposed = true;
            _pending.Clear();
            _emails.Clear();
        }
        _cleanupTimer.Dispose();
        _operations.Dispose();
    }

    private void CleanExpired(object? state)
    {
        lock (_sync)
        {
            if (!_isDisposed)
            {
                RemoveExpired(_timeProvider.GetUtcNow().UtcDateTime);
            }
        }
    }

    private void RemoveExpired(DateTime now)
    {
        foreach (string tokenHash in _pending.Keys.ToArray())
        {
            if (_pending[tokenHash].ValidUntil <= now)
            {
                _pending.Remove(tokenHash);
            }
        }
        foreach (string email in _emails.Keys.ToArray())
        {
            Queue<DateTime> history = _emails[email];
            while (history.TryPeek(out DateTime issued) && issued <= now.Subtract(requestWindow))
            {
                history.Dequeue();
            }
            if (history.Count == 0)
            {
                _emails.Remove(email);
            }
        }
    }
}
