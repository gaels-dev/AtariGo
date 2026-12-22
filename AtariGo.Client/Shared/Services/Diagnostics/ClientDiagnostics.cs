using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;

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

        string result = GetPublicResult(GrpcClientFailures.GetReason(exception));
        string message = $"Operation: {operation}{Environment.NewLine}  Result: {result}";
        if (traceId is ActivityTraceId id)
        {
            message += $"{Environment.NewLine}  TraceId: {id.ToHexString()}";
        }
        Trace.TraceError(message);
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
