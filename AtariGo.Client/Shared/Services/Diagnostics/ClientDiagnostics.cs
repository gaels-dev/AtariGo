using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;

using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Transport;

namespace AtariGo.Client.Shared.Services.Diagnostics;

public sealed class ClientDiagnostics : IDisposable
{
    private static readonly ConditionalWeakTable<Exception, object> reportedFailures = new();
    private static readonly object reportedMarker = new();
    private readonly ClientFileTraceListener _listener;

    private ClientDiagnostics(ClientFileTraceListener listener)
    {
        _listener = listener;
    }

    public static ClientDiagnostics? TryStart()
    {
        try
        {
            string directory = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData), "AtariGo", "logs");
            Directory.CreateDirectory(directory);
            string fileName
                = $"client-{DateTime.UtcNow:yyyyMMdd-HHmmssfff}-{Environment.ProcessId}.log";
            var listener = new ClientFileTraceListener(Path.Combine(directory, fileName));
            Trace.Listeners.Add(listener);
            Trace.TraceInformation("Client diagnostics started.");
            return new ClientDiagnostics(listener);
        }
        catch (IOException exception)
        {
            Debug.WriteLine($"Client diagnostics unavailable: {exception.GetType().Name}.");
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.WriteLine($"Client diagnostics unavailable: {exception.GetType().Name}.");
        }

        return null;
    }

    public static void ReportFailure(Exception exception, string operation,
        ActivityTraceId? traceId = null)
    {
        ArgumentNullException.ThrowIfNull(exception);
        ArgumentException.ThrowIfNullOrWhiteSpace(operation);
        if (!reportedFailures.TryAdd(exception.GetBaseException(), reportedMarker))
        {
            return;
        }

        ClientFailureReason reason = GrpcClientFailures.GetReason(exception);
        string result = GetPublicResult(reason);
        string message = $"Operation: {operation}{Environment.NewLine}  Result: {result}";
        if (traceId is ActivityTraceId id)
        {
            message += $"{Environment.NewLine}  TraceId: {id.ToHexString()}";
        }
        if (reason == ClientFailureReason.RequestFailed
            && !GrpcClientFailures.IsTransportFailure(exception))
        {
            var details = new StringBuilder(message);
            AppendExceptionChain(details, exception);
            message = details.ToString();
        }
        Trace.TraceError(message);
    }

    public static void ReportUnexpectedFailure(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        var details = new StringBuilder("Operation: Execute user interface operation");
        details.AppendLine().Append("  Result: RequestFailed");
        AppendExceptionChain(details, exception);
        Trace.TraceError(details.ToString());
    }

    private static void AppendExceptionChain(StringBuilder details, Exception exception)
    {
        Exception? currentException = exception;
        while (currentException is not null)
        {
            AppendExceptionDetails(details, currentException);
            currentException = currentException.InnerException;
        }
    }

    private static void AppendExceptionDetails(StringBuilder details, Exception exception)
    {
        details.AppendLine().Append("  Exception type: ").Append(exception.GetType().FullName);
        details.AppendLine().Append("  Stack trace:");
        var stackTrace = new StackTrace(exception, fNeedFileInfo: false);
        foreach (StackFrame frame in stackTrace.GetFrames())
        {
            MethodBase? method = frame.GetMethod();
            if (method is not null)
            {
                details.AppendLine().Append("    at ").Append(method.DeclaringType?.FullName)
                    .Append('.').Append(method.Name);
            }
        }
    }

    internal static string GetPublicResult(ClientFailureReason reason)
    {
        return reason switch
        {
            ClientFailureReason.Unavailable => "ConnectionUnavailable",
            ClientFailureReason.DatabaseUnavailable or ClientFailureReason.DatabaseSchemaMissing
                or ClientFailureReason.ServerUnavailable
                => nameof(ClientFailureReason.ServerUnavailable),
            _ => reason.ToString()
        };
    }

    public void Dispose()
    {
        Trace.Listeners.Remove(_listener);
        _listener.Dispose();
    }
}
