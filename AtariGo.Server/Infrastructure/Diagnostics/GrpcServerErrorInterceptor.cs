using System.Diagnostics;

using Grpc.Core;
using Grpc.Core.Interceptors;

using AtariGo.Contracts;
using AtariGo.Contracts.Diagnostics;

namespace AtariGo.Server.Infrastructure.Diagnostics;

public sealed class GrpcServerErrorInterceptor : Interceptor
{
    private const int TraceIdLength = 32;
    private readonly ILogger<GrpcServerErrorInterceptor> _logger;

    public GrpcServerErrorInterceptor(ILogger<GrpcServerErrorInterceptor> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    public override Task<TResponse> UnaryServerHandler<TRequest, TResponse>(TRequest request,
        ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
    {
        return ExecuteAsync(context, () => continuation(request, context));
    }

    public override Task<TResponse> ClientStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream, ServerCallContext context,
        ClientStreamingServerMethod<TRequest, TResponse> continuation)
    {
        return ExecuteAsync(context, () => continuation(requestStream, context));
    }

    public override Task ServerStreamingServerHandler<TRequest, TResponse>(TRequest request,
        IServerStreamWriter<TResponse> responseStream, ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation)
    {
        return ExecuteStreamAsync(context, () => continuation(request, responseStream, context));
    }

    public override Task DuplexStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream, IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context, DuplexStreamingServerMethod<TRequest, TResponse> continuation)
    {
        return ExecuteStreamAsync(context,
            () => continuation(requestStream, responseStream, context));
    }

    private Task ExecuteStreamAsync(ServerCallContext context, Func<Task> operation)
    {
        return ExecuteAsync<object?>(context, async () =>
        {
            await operation();
            return null;
        });
    }

    private async Task<TResult> ExecuteAsync<TResult>(ServerCallContext context,
        Func<Task<TResult>> operation)
    {
        using Activity? activity = StartActivity(context);
        try
        {
            return await operation();
        }
        catch (Exception exception) when (exception is not RpcException
            && !(exception is OperationCanceledException
                && context.CancellationToken.IsCancellationRequested))
        {
            ServerFailureDiagnostics.Report(_logger, exception, context.Method);
            throw new RpcException(new Status(StatusCode.Internal,
                ServerFailureDiagnostics.PublicMessage), new Metadata
                {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable }
                });
        }
    }

    private static Activity? StartActivity(ServerCallContext context)
    {
        string? trace = context.RequestHeaders.GetValue(GrpcDiagnosticHeaders.TraceId);
        if (trace is null || trace.Length != TraceIdLength || trace.All(digit => digit == '0')
            || !trace.All(digit => digit is >= '0' and <= '9' or >= 'a' and <= 'f'))
        {
            return null;
        }

        ActivityTraceId traceId = ActivityTraceId.CreateFromString(trace.AsSpan());
        return new Activity(context.Method).SetIdFormat(ActivityIdFormat.W3C)
            .SetParentId(traceId, ActivitySpanId.CreateRandom(), ActivityTraceFlags.None).Start();
    }
}
