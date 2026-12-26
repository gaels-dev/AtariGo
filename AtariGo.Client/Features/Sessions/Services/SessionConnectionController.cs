using System.Diagnostics;

using Grpc.Core;

using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Diagnostics;

namespace AtariGo.Client.Features.Sessions.Services;

public sealed class SessionConnectionController : IDisposable
{
    private readonly ISessionClient _client;
    private readonly object _stateLock = new object();
    private ConnectionExecution? _execution;
    private long _executionVersion;
    private bool _isDisposed;
    private bool _isSessionExpired;

    public SessionConnectionController(ISessionClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        _client = client;
    }

    public void Start(SessionRealtimeCallbacks callbacks, Action<Action> dispatch)
    {
        ArgumentNullException.ThrowIfNull(callbacks);
        ArgumentNullException.ThrowIfNull(dispatch);
        ConnectionExecution execution;
        lock (_stateLock)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            if (_isSessionExpired || _execution is not null)
            {
                return;
            }
            execution = new ConnectionExecution(++_executionVersion, callbacks, dispatch);
            _execution = execution;
        }

        Task operation = RunExecutionAsync(execution);
        execution.Observation = operation.ContinueWith(
            completed => FinishExecution(execution, completed), CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    }

    public void Cancel()
    {
        RequestStop();
    }

    public Task StopAsync()
    {
        ConnectionExecution? execution = RequestStop();
        if (execution is null)
        {
            return Task.CompletedTask;
        }
        return execution.Completion.Task;
    }

    public async Task LogoutAsync(CancellationToken cancellationToken)
    {
        await StopAsync();
        cancellationToken.ThrowIfCancellationRequested();
        await _client.LogoutAsync(cancellationToken);
    }

    public void Dispose()
    {
        lock (_stateLock)
        {
            _isDisposed = true;
        }
        Cancel();
    }

    private ConnectionExecution? RequestStop()
    {
        lock (_stateLock)
        {
            _executionVersion++;
            ConnectionExecution? execution = _execution;
            if (execution is not null && !execution.IsStopping)
            {
                execution.IsStopping = true;
                if (!execution.IsCompleting)
                {
                    execution.CancellationTask = execution.Cancellation.CancelAsync();
                }
            }
            return execution;
        }
    }

    private async Task RunExecutionAsync(ConnectionExecution execution)
    {
        try
        {
            SessionRealtimeCallbacks callbacks = new SessionRealtimeCallbacks(
                serverEvent => Dispatch(execution,
                    () => execution.Callbacks.EventReceived(serverEvent)),
                reason => ReportConnectionFailure(execution, reason),
                reason => PublishSessionExpired(execution, reason));
            Task receiving = ReceiveAsync(callbacks, execution.Cancellation.Token);
            await receiving.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (receiving.IsFaulted)
            {
                ReportExecutionFailure(execution, receiving.Exception!.GetBaseException());
            }
            else if (receiving.IsCanceled && !execution.Cancellation.IsCancellationRequested)
            {
                ReportExecutionFailure(execution, new TaskCanceledException(receiving));
            }
        }
        finally
        {
            Task cancellation;
            lock (_stateLock)
            {
                execution.IsCompleting = true;
                execution.IsTerminal = true;
                cancellation = execution.CancellationTask;
            }
            await cancellation.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            if (cancellation.IsFaulted)
            {
                ClientDiagnostics.ReportFailure(cancellation.Exception!.GetBaseException(),
                    "Cancel real-time session");
            }
        }
    }

    private async Task ReceiveAsync(SessionRealtimeCallbacks callbacks,
        CancellationToken cancellationToken)
    {
        await _client.RunRealtimeAsync(callbacks, cancellationToken).ConfigureAwait(false);
    }

    private void ReportExecutionFailure(ConnectionExecution execution, Exception failure)
    {
        ClientDiagnostics.ReportFailure(failure,
            $"Run real-time session ({failure.GetType().Name})");
        lock (_stateLock)
        {
            execution.IsTerminal = true;
        }
        Dispatch(execution,
            () => execution.Callbacks.ConnectionFailed(ClientFailureReason.RequestFailed), true);
    }

    private void ReportConnectionFailure(ConnectionExecution execution, ClientFailureReason reason)
    {
        void ApplyFailure()
        {
            Trace.TraceWarning("Real-time connection failed. Reason: {0}.",
                ClientDiagnostics.GetPublicResult(reason));
            execution.Callbacks.ConnectionFailed(reason);
        }
        Dispatch(execution, ApplyFailure);
    }

    private void PublishSessionExpired(ConnectionExecution execution, ClientFailureReason reason)
    {
        lock (_stateLock)
        {
            if (_isDisposed || execution.Version != _executionVersion
                || execution.IsStopping || execution.IsTerminal)
            {
                return;
            }
            execution.IsTerminal = true;
            _isSessionExpired = true;
        }
        Dispatch(execution, () => execution.Callbacks.SessionExpired(reason), true);
    }

    private void Dispatch(ConnectionExecution execution, Action update, bool isTerminal = false)
    {
        void ApplyIfCurrent()
        {
            bool canApply;
            lock (_stateLock)
            {
                canApply = execution.Version == _executionVersion
                    && !_isDisposed && !execution.IsStopping
                    && (!execution.IsTerminal || isTerminal);
            }
            if (canApply)
            {
                ApplyUpdate(update);
            }
        }

        execution.Dispatch(ApplyIfCurrent);
    }

    private static void ApplyUpdate(Action update)
    {
        try
        {
            update();
        }
        catch (RpcException exception)
        {
            throw new InvalidOperationException("Real-time session callback failed.", exception);
        }
    }

    private void FinishExecution(ConnectionExecution execution, Task operation)
    {
        try
        {
            if (operation.IsFaulted)
            {
                ClientDiagnostics.ReportFailure(operation.Exception!.GetBaseException(),
                    "Complete real-time session supervision");
            }
        }
        finally
        {
            lock (_stateLock)
            {
                execution.Cancellation.Dispose();
                if (ReferenceEquals(_execution, execution))
                {
                    _execution = null;
                }
                execution.Completion.TrySetResult();
            }
        }
    }

    private sealed class ConnectionExecution
    {
        public ConnectionExecution(long version, SessionRealtimeCallbacks callbacks,
            Action<Action> dispatch)
        {
            Version = version;
            Callbacks = callbacks;
            Dispatch = dispatch;
        }

        public long Version { get; }

        public SessionRealtimeCallbacks Callbacks { get; }

        public Action<Action> Dispatch { get; }

        public CancellationTokenSource Cancellation { get; } = new CancellationTokenSource();

        public TaskCompletionSource Completion { get; } =
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task CancellationTask { get; set; } = Task.CompletedTask;

        public Task? Observation { get; set; }

        public bool IsStopping { get; set; }

        public bool IsCompleting { get; set; }

        public bool IsTerminal { get; set; }
    }
}
