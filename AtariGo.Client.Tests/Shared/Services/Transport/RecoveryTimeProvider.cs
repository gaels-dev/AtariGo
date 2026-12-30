namespace AtariGo.Client.Tests.Shared.Services.Transport;

internal sealed class RecoveryTimeProvider : TimeProvider
{
    private RecoveryTimer? _timer;

    public TaskCompletionSource RecoveryStarted { get; } =
        new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    public int ScheduledTimers { get; private set; }

    public void Advance(TimeSpan elapsed)
    {
        _timer?.Advance(elapsed);
    }

    public override ITimer CreateTimer(
        TimerCallback callback,
        object? state,
        TimeSpan dueTime,
        TimeSpan period)
    {
        ArgumentNullException.ThrowIfNull(callback);
        _timer = new RecoveryTimer(callback, state);
        _timer.Change(dueTime, period);
        ScheduledTimers++;
        RecoveryStarted.TrySetResult();
        return _timer;
    }

    private sealed class RecoveryTimer : ITimer
    {
        private readonly TimerCallback _callback;
        private readonly object? _state;
        private readonly object _sync = new object();
        private TimeSpan _remaining;
        private bool _isDisposed;

        public RecoveryTimer(TimerCallback callback, object? state)
        {
            _callback = callback;
            _state = state;
        }

        public void Advance(TimeSpan elapsed)
        {
            bool fire = false;
            lock (_sync)
            {
                if (!_isDisposed && _remaining != Timeout.InfiniteTimeSpan)
                {
                    _remaining -= elapsed;
                    if (_remaining <= TimeSpan.Zero)
                    {
                        _remaining = Timeout.InfiniteTimeSpan;
                        fire = true;
                    }
                }
            }
            if (fire)
            {
                _callback(_state);
            }
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            lock (_sync)
            {
                if (_isDisposed)
                {
                    return false;
                }
                _remaining = dueTime;
                return true;
            }
        }

        public void Dispose()
        {
            lock (_sync)
            {
                _isDisposed = true;
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
