using System.Diagnostics;

using Grpc.Core;

using AtariGo.Client.Shared.Services.Diagnostics;
using AtariGo.Contracts;
using AtariGo.Contracts.Diagnostics;

namespace AtariGo.Client.Shared.Services.Transport;

internal sealed class GrpcCallDiagnostics
{
    private readonly string _operation;
    private readonly ActivityTraceId _traceId;
    private readonly CancellationToken _cancellationToken;
    private int _hasReportedFailure;

    public GrpcCallDiagnostics(string operation, CancellationToken cancellationToken)
    {
        _operation = operation;
        _traceId = ActivityTraceId.CreateRandom();
        _cancellationToken = cancellationToken;
    }

    public CallOptions AddTraceId(CallOptions options)
    {
        var headers = new Metadata();
        if (options.Headers is not null)
        {
            foreach (Metadata.Entry entry in options.Headers)
            {
                if (entry.Key != GrpcDiagnosticHeaders.TraceId)
                {
                    headers.Add(entry);
                }
            }
        }

        headers.Add(GrpcDiagnosticHeaders.TraceId, _traceId.ToHexString());
        return options.WithHeaders(headers);
    }

    public async Task<TResult> ObserveAsync<TResult>(Func<Task<TResult>> operation,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await operation().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            ReportFailure(exception, cancellationToken);
            throw;
        }
    }

    public async Task ObserveAsync(Func<Task> operation,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await operation().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            ReportFailure(exception, cancellationToken);
            throw;
        }
    }

    public void ReportFailure(Exception exception, CancellationToken cancellationToken = default)
    {
        if (GrpcCallPolicy.IsRequestedCancellation(exception, cancellationToken)
            || !IsTechnicalFailure(exception)
            || Interlocked.Exchange(ref _hasReportedFailure, 1) != 0)
        {
            return;
        }

        ClientDiagnostics.ReportFailure(exception, _operation, _traceId);
    }

    private bool IsTechnicalFailure(Exception exception)
    {
        if (GrpcCallPolicy.IsRequestedCancellation(exception, _cancellationToken))
        {
            return false;
        }

        return exception is not RpcException rpc
            || rpc.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded
                or StatusCode.Internal or StatusCode.Unknown or StatusCode.DataLoss
            || rpc.Trailers.GetValue(GrpcFailureCodes.TrailerKey) is
                GrpcFailureCodes.ServerUnavailable
                or GrpcFailureCodes.DatabaseUnavailable or GrpcFailureCodes.DatabaseSchemaMissing;
    }
}
