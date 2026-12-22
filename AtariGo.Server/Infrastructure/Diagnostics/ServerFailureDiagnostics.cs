using AtariGo.Contracts.Diagnostics;

namespace AtariGo.Server.Infrastructure.Diagnostics;

public static class ServerFailureDiagnostics
{
    public const string PublicMessage =
        "The server cannot complete this operation. Try again later.";

    public static void Report(ILogger logger, Exception exception, string operation)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(exception);
        ArgumentException.ThrowIfNullOrWhiteSpace(operation);
        logger.LogError("Unexpected operation failure. Operation: {Operation}. Cause: {Cause} "
            + "{ExceptionTrace}", operation, DiagnosticLogFormatter.DescribeCause(exception),
            DiagnosticLogFormatter.FormatException(exception));
    }
}
