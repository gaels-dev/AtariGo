using System.Diagnostics;
using System.Globalization;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Authentication;
using System.Text;

namespace AtariGo.Contracts.Diagnostics;

public static class DiagnosticLogFormatter
{
    private const int DisplayOffsetHours = -6;
    private const int MaximumExceptionDepth = 12;
    private static readonly TimeSpan displayOffset = TimeSpan.FromHours(DisplayOffsetHours);

    public static string FormatTimestamp(DateTimeOffset instant)
    {
        return instant.ToOffset(displayOffset)
            .ToString("yyyy-MM-dd HH:mm:ss.fff zzz", CultureInfo.InvariantCulture);
    }

    public static string FormatException(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        var result = new StringBuilder();
        AppendException(result, exception, MaximumExceptionDepth);
        return result.ToString().TrimEnd();
    }

    public static string DescribeCause(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception.GetBaseException() switch
        {
            SocketException socket => $"Network socket error ({socket.SocketErrorCode}).",
            AuthenticationException => "Transport authentication failed.",
            UnauthorizedAccessException => "Access to a required resource was denied.",
            TimeoutException => "The operation exceeded its time limit.",
            IOException => "An input or output operation failed.",
            _ => "Review the exception type and stack trace."
        };
    }

    private static void AppendException(StringBuilder result, Exception exception, int depth)
    {
        if (depth == 0)
        {
            result.AppendLine("  Additional inner exceptions omitted.");
            return;
        }

        result.Append("  Exception: ").AppendLine(exception.GetType().FullName);
        var trace = new StackTrace(exception, true);
        StackFrame[] frames = trace.GetFrames();
        result.AppendLine(frames.Length == 0 ? "  Stack trace: unavailable" : "  Stack trace:");
        foreach (StackFrame frame in frames)
        {
            AppendFrame(result, frame);
        }

        if (exception is AggregateException aggregate)
        {
            foreach (Exception inner in aggregate.InnerExceptions)
            {
                AppendException(result, inner, depth - 1);
            }
        }
        else if (exception.InnerException is Exception inner)
        {
            AppendException(result, inner, depth - 1);
        }
    }

    private static void AppendFrame(StringBuilder result, StackFrame frame)
    {
        MethodBase? method = frame.GetMethod();
        if (method is null)
        {
            return;
        }

        result.Append("    at ").Append(FormatMethodName(method));
        string? file = Path.GetFileName(frame.GetFileName());
        int line = frame.GetFileLineNumber();
        if (!string.IsNullOrEmpty(file) && line > 0)
        {
            result.Append(" (").Append(file).Append(':').Append(line).Append(')');
        }
        result.AppendLine();
    }

    private static string FormatMethodName(MethodBase method)
    {
        Type? declaringType = method.DeclaringType;
        if (method.Name == nameof(IAsyncStateMachine.MoveNext)
            && declaringType?.DeclaringType is Type owner
            && typeof(IAsyncStateMachine).IsAssignableFrom(declaringType))
        {
            string stateMachineName = declaringType.Name;
            int methodNameEnd = stateMachineName.IndexOf('>');
            if (stateMachineName.StartsWith('<') && methodNameEnd > 1)
            {
                return $"{owner.FullName}.{stateMachineName[1..methodNameEnd]}";
            }
        }

        return $"{declaringType?.FullName}.{method.Name}";
    }
}
