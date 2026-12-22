using Grpc.Core;
using Grpc.Core.Interceptors;

namespace AtariGo.Client.Shared.Services.Transport;

internal sealed class GrpcClientDiagnosticsInterceptor : Interceptor
{
    public override AsyncUnaryCall<TResponse> AsyncUnaryCall<TRequest, TResponse>(TRequest request,
        ClientInterceptorContext<TRequest, TResponse> context,
        AsyncUnaryCallContinuation<TRequest, TResponse> continuation)
    {
        GrpcCallDiagnostics diagnostics = CreateDiagnostics(context);
        AsyncUnaryCall<TResponse> call = StartCall(diagnostics,
            () => continuation(request, AddTraceId(context, diagnostics)));
        return new AsyncUnaryCall<TResponse>(diagnostics.ObserveAsync(() => call.ResponseAsync),
            call.ResponseHeadersAsync, call.GetStatus, call.GetTrailers, call.Dispose);
    }

    public override AsyncServerStreamingCall<TResponse> AsyncServerStreamingCall<TRequest,
        TResponse>(TRequest request, ClientInterceptorContext<TRequest, TResponse> context,
        AsyncServerStreamingCallContinuation<TRequest, TResponse> continuation)
    {
        GrpcCallDiagnostics diagnostics = CreateDiagnostics(context);
        AsyncServerStreamingCall<TResponse> call = StartCall(diagnostics,
            () => continuation(request, AddTraceId(context, diagnostics)));
        var reader = new GrpcDiagnosticStreamReader<TResponse>(call.ResponseStream, diagnostics);
        return new AsyncServerStreamingCall<TResponse>(reader, call.ResponseHeadersAsync,
            call.GetStatus, call.GetTrailers, call.Dispose);
    }

    public override AsyncDuplexStreamingCall<TRequest, TResponse> AsyncDuplexStreamingCall<TRequest,
        TResponse>(ClientInterceptorContext<TRequest, TResponse> context,
        AsyncDuplexStreamingCallContinuation<TRequest, TResponse> continuation)
    {
        GrpcCallDiagnostics diagnostics = CreateDiagnostics(context);
        AsyncDuplexStreamingCall<TRequest, TResponse> call = StartCall(diagnostics,
            () => continuation(AddTraceId(context, diagnostics)));
        var reader = new GrpcDiagnosticStreamReader<TResponse>(call.ResponseStream, diagnostics);
        var writer = new GrpcDiagnosticStreamWriter<TRequest>(call.RequestStream, diagnostics);
        return new AsyncDuplexStreamingCall<TRequest, TResponse>(writer, reader,
            call.ResponseHeadersAsync, call.GetStatus, call.GetTrailers, call.Dispose);
    }

    public override AsyncClientStreamingCall<TRequest, TResponse> AsyncClientStreamingCall<TRequest,
        TResponse>(ClientInterceptorContext<TRequest, TResponse> context,
        AsyncClientStreamingCallContinuation<TRequest, TResponse> continuation)
    {
        GrpcCallDiagnostics diagnostics = CreateDiagnostics(context);
        AsyncClientStreamingCall<TRequest, TResponse> call = StartCall(diagnostics,
            () => continuation(AddTraceId(context, diagnostics)));
        var writer = new GrpcDiagnosticStreamWriter<TRequest>(call.RequestStream, diagnostics);
        return new AsyncClientStreamingCall<TRequest, TResponse>(writer,
            diagnostics.ObserveAsync(() => call.ResponseAsync), call.ResponseHeadersAsync,
            call.GetStatus, call.GetTrailers, call.Dispose);
    }

    private static GrpcCallDiagnostics CreateDiagnostics<TRequest, TResponse>(
        ClientInterceptorContext<TRequest, TResponse> context)
        where TRequest : class where TResponse : class
    {
        return new GrpcCallDiagnostics(context.Method.Name, context.Options.CancellationToken);
    }

    private static ClientInterceptorContext<TRequest, TResponse> AddTraceId<TRequest, TResponse>(
        ClientInterceptorContext<TRequest, TResponse> context, GrpcCallDiagnostics diagnostics)
        where TRequest : class where TResponse : class
    {
        return new ClientInterceptorContext<TRequest, TResponse>(context.Method, context.Host,
            diagnostics.AddTraceId(context.Options));
    }

    private static TCall StartCall<TCall>(GrpcCallDiagnostics diagnostics, Func<TCall> operation)
    {
        try
        {
            return operation();
        }
        catch (Exception exception)
        {
            diagnostics.ReportFailure(exception);
            throw;
        }
    }
}
