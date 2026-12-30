using AtariGo.Client.Features.Sessions.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Sessions.Services;

internal sealed class ControlledSessionConnectionClient : ISessionClient
{
    public SessionRealtimeCallbacks Callbacks { get; private set; } = null!;

    public CancellationToken ConnectionToken
    {
        get; private set;
    }

    public TaskCompletionSource Completion
    {
        get; private set;
    } =
        new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    public SessionServerEvent? FinalEvent
    {
        get; set;
    }

    public int StartCalls
    {
        get; private set;
    }

    public int LogoutCalls
    {
        get; private set;
    }

    public async Task RunRealtimeAsync(SessionRealtimeCallbacks callbacks,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(callbacks);
        Callbacks = callbacks;
        ConnectionToken = cancellationToken;
        StartCalls++;
        await Completion.Task;
        if (FinalEvent is not null)
        {
            callbacks.EventReceived(FinalEvent);
        }
    }

    public Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        LogoutCalls++;
        return Task.CompletedTask;
    }

    public void PrepareNextExecution()
    {
        Completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
