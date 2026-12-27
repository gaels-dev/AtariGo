namespace AtariGo.Client.Shared.Services.Diagnostics;

public sealed class UnhandledFailureHandler
{
    private int _isHandlingFailure;

    public void Handle(Exception exception, Action showNotice, Action shutdown)
    {
        ArgumentNullException.ThrowIfNull(exception);
        ArgumentNullException.ThrowIfNull(showNotice);
        ArgumentNullException.ThrowIfNull(shutdown);
        if (Interlocked.Exchange(ref _isHandlingFailure, 1) != 0)
        {
            return;
        }

        try
        {
            ClientDiagnostics.ReportUnexpectedFailure(exception);
            showNotice();
        }
        finally
        {
            shutdown();
        }
    }
}
