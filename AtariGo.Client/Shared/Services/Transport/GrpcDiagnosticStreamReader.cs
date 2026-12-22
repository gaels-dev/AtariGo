using Grpc.Core;

namespace AtariGo.Client.Shared.Services.Transport;

internal sealed class GrpcDiagnosticStreamReader<T> : IAsyncStreamReader<T>
{
    private readonly IAsyncStreamReader<T> _stream;
    private readonly GrpcCallDiagnostics _diagnostics;

    public GrpcDiagnosticStreamReader(IAsyncStreamReader<T> stream, GrpcCallDiagnostics diagnostics)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(diagnostics);
        _stream = stream;
        _diagnostics = diagnostics;
    }

    public T Current => _stream.Current;

    public Task<bool> MoveNext(CancellationToken cancellationToken)
    {
        return _diagnostics.ObserveAsync(() => _stream.MoveNext(cancellationToken),
            cancellationToken);
    }
}
