using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Features.Matchmaking.Transport;

namespace AtariGo.Server.Tests.Features.Matchmaking.Support;

internal sealed class MatchmakingTestCall : ServerCallContext,
    IServerStreamWriter<MatchmakingEvent>, IAsyncDisposable
{
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    private readonly CancellationTokenSource _cancellation = new(completionTimeout);
    private Task _search = Task.CompletedTask;

    public List<MatchmakingEvent> Messages { get; } = new();

    public MatchmakingEvent.EventOneofCase StopAfter { get; set; } =
        MatchmakingEvent.EventOneofCase.SearchQueued;

    public Task StartSearchAsync(MatchmakingGrpcService service)
    {
        _search = service.SearchPublicMatch(new SearchPublicMatchRequest(), this, this);
        return _search;
    }

    public Task WriteAsync(MatchmakingEvent message)
    {
        return WriteAsync(message, CancellationToken.None);
    }

    public Task WriteAsync(MatchmakingEvent message, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Messages.Add(message);
        if (message.EventCase == StopAfter)
        {
            _cancellation.Cancel();
        }
        return Task.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        using CancellationTokenSource cancellation = _cancellation;
        await cancellation.CancelAsync();
        await _search.ContinueWith(ObserveFailure, CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default)
            .WaitAsync(completionTimeout);
    }

    private static void ObserveFailure(Task search)
    {
        _ = search.Exception;
    }

    protected override string MethodCore => "Matchmaking.Test";

    protected override string HostCore => "localhost";

    protected override string PeerCore => "test";

    protected override DateTime DeadlineCore => DateTime.MaxValue;

    protected override Metadata RequestHeadersCore { get; } = new();

    protected override CancellationToken CancellationTokenCore => _cancellation.Token;

    protected override Metadata ResponseTrailersCore { get; } = new();

    protected override Status StatusCore { get; set; }

    protected override WriteOptions? WriteOptionsCore { get; set; }

    protected override AuthContext AuthContextCore => new(null,
        new Dictionary<string, List<AuthProperty>>());

    protected override ContextPropagationToken CreatePropagationTokenCore(
        ContextPropagationOptions? options)
    {
        throw new NotSupportedException();
    }

    protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders)
    {
        return Task.CompletedTask;
    }
}
