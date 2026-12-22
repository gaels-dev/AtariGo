using System.Diagnostics;
using System.Globalization;
using System.Text;

using AtariGo.Contracts.Diagnostics;

namespace AtariGo.Server.Infrastructure.Diagnostics;

public sealed class ServerFileLoggerProvider : ILoggerProvider
{
    private readonly ServerLogFileWriter _writer;

    public ServerFileLoggerProvider(ServerLogFileWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        _writer = writer;
    }

    public ILogger CreateLogger(string categoryName)
    {
        return new ServerFileLogger(categoryName, _writer);
    }

    public void Dispose()
    {
    }

    private sealed class ServerFileLogger : ILogger
    {
        private const string MessageTemplateField = "{OriginalFormat}";
        private const string ExceptionTraceField = "ExceptionTrace";
        private readonly string _category;
        private readonly ServerLogFileWriter _writer;

        public ServerFileLogger(string category, ServerLogFileWriter writer)
        {
            _category = category;
            _writer = writer;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel >= LogLevel.Information && logLevel < LogLevel.None;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            string timestamp = DiagnosticLogFormatter.FormatTimestamp(DateTimeOffset.UtcNow);
            var entry = new StringBuilder();
            entry.AppendLine($"{timestamp} [{logLevel}] {_category}");
            if (Activity.Current is { IdFormat: ActivityIdFormat.W3C } activity)
            {
                entry.AppendLine($"  TraceId: {activity.TraceId}");
            }
            if (eventId.Id != 0)
            {
                entry.AppendLine($"  Event: {eventId.Id} ({eventId.Name})");
            }
            if (_category.StartsWith("AtariGo.Server", StringComparison.Ordinal)
                && state is IEnumerable<KeyValuePair<string, object?>> fields)
            {
                AppendApplicationFields(entry, fields);
            }
            if (exception is not null)
            {
                entry.AppendLine(DiagnosticLogFormatter.FormatException(exception));
            }
            _writer.Enqueue(entry.ToString());
        }

        private static void AppendApplicationFields(StringBuilder entry,
            IEnumerable<KeyValuePair<string, object?>> fields)
        {
            var context = new StringBuilder();
            var trace = new StringBuilder();
            string? message = null;
            foreach ((string name, object? value) in fields)
            {
                if (name == MessageTemplateField && value is string template)
                {
                    message = template;
                }
                else if (name == ExceptionTraceField && value is string exceptionTrace)
                {
                    trace.AppendLine(exceptionTrace);
                }
                else if (IsSafeField(name, value))
                {
                    string? formatted = Convert.ToString(value, CultureInfo.InvariantCulture);
                    context.AppendLine($"  {name}: {formatted}");
                }
            }

            if (message is not null && GetEventSummary(message) is { Length: > 0 } summary)
            {
                entry.Append("  Event: ").AppendLine(summary);
            }

            entry.Append(context).Append(trace);
        }

        private static string GetEventSummary(string message)
        {
            int placeholder = message.IndexOf('{');
            int sentenceEnd = message.IndexOf(". ", StringComparison.Ordinal);
            int summaryEnd = placeholder < 0 ? message.Length : placeholder;
            if (sentenceEnd >= 0 && sentenceEnd < summaryEnd)
            {
                summaryEnd = sentenceEnd + 1;
            }

            return message[..summaryEnd].TrimEnd(' ', ':');
        }

        private static bool IsSafeField(string name, object? value)
        {
            return name switch
            {
                "Operation" or "Stage" or "Cause" or "Table" or "ObjectName" or "ErrorType"
                    or "FailureCode" or "Status" or "SqlProcedure" or "SqlServer" =>
                    value is string or Enum,
                "SqlNumber" or "SqlState" or "SqlSeverity" or "SqlLine" or "DatabaseError"
                    or "GameId" or "RoomId" or "SmtpStatus" => value is int or long or byte or Enum,
                _ => false
            };
        }
    }
}
