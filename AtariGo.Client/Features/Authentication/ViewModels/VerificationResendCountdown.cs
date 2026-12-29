using System.Globalization;
using System.Windows.Threading;

using AtariGo.Client.Features.Authentication.Services;

namespace AtariGo.Client.Features.Authentication.ViewModels;

internal sealed class VerificationResendCountdown : IDisposable
{
    private static readonly TimeSpan refreshInterval = TimeSpan.FromMilliseconds(250);

    private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = refreshInterval };
    private DateTimeOffset _retryAt;
    private int _remainingSeconds;

    public VerificationResendCountdown()
    {
        _timer.Tick += OnTick;
    }

    public event Action? Changed;

    public bool IsWaiting => _retryAt > DateTimeOffset.UtcNow;

    public string GetLabel(string requestLabel)
    {
        if (_remainingSeconds == 0)
        {
            return requestLabel;
        }
        return string.Format(CultureInfo.CurrentCulture,
            AuthenticationMessages.GetText("Verification_Btn_RetryIn"), _remainingSeconds);
    }

    public void StartUntil(DateTimeOffset retryAt)
    {
        _retryAt = retryAt;
        Refresh();
        if (IsWaiting)
        {
            _timer.Start();
        }
    }

    public void Stop()
    {
        _retryAt = default;
        Refresh();
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= OnTick;
        Changed = null;
    }

    private void OnTick(object? sender, EventArgs eventArgs)
    {
        Refresh();
    }

    private void Refresh()
    {
        double seconds = Math.Ceiling((_retryAt - DateTimeOffset.UtcNow).TotalSeconds);
        int remainingSeconds = (int)Math.Clamp(seconds, 0, int.MaxValue);
        if (remainingSeconds == 0)
        {
            _timer.Stop();
        }
        if (_remainingSeconds != remainingSeconds)
        {
            _remainingSeconds = remainingSeconds;
            Changed?.Invoke();
        }
    }
}
