using Grpc.Core;

namespace AtariGo.Client.Shared.Services.Transport;

internal sealed class GrpcDiagnosticStreamWriter<T> : IClientStreamWriter<T>
{
    private readonly IClientStreamWriter<T> _stream;
    private readonly GrpcCallDiagnostics _diagnostics;

    public GrpcDiagnosticStreamWriter(IClientStreamWriter<T> stream,
        GrpcCallDiagnostics diagnostics)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(diagnostics);
        _stream = stream;
        _diagnostics = diagnostics;
    }

    public WriteOptions? WriteOptions
    {
        get => _stream.WriteOptions;
        set => _stream.WriteOptions = value;
    }

    public Task WriteAsync(T message)
    {
        return _diagnostics.ObserveAsync(() => _stream.WriteAsync(message));
    }

    public Task WriteAsync(T message, CancellationToken cancellationToken)
    {
        return _diagnostics.ObserveAsync(() => _stream.WriteAsync(message, cancellationToken),
            cancellationToken);
    }

    public Task CompleteAsync()
    {
        return _diagnostics.ObserveAsync(_stream.CompleteAsync);
    }
}
