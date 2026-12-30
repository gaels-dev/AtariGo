namespace AtariGo.Server.Tests.Support;

internal static class TestExceptionCapture
{
    public static async Task<TException?> CaptureAsync<TException>(Func<Task> operation)
        where TException : Exception
    {
        ArgumentNullException.ThrowIfNull(operation);
        try
        {
            await operation();
            return null;
        }
        catch (TException exception)
        {
            return exception;
        }
    }

    public static TException? Capture<TException>(Action operation)
        where TException : Exception
    {
        ArgumentNullException.ThrowIfNull(operation);
        try
        {
            operation();
            return null;
        }
        catch (TException exception)
        {
            return exception;
        }
    }
}
