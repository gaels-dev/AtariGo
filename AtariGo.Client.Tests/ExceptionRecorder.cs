namespace AtariGo.Client.Tests;

internal static class ExceptionRecorder
{
    public static TException Record<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException exception)
        {
            return exception;
        }

        return null!;
    }

    public static async Task<TException> RecordAsync<TException>(Func<Task> action)
        where TException : Exception
    {
        try
        {
            await action();
        }
        catch (TException exception)
        {
            return exception;
        }

        return null!;
    }
}
