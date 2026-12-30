using System.Collections.Concurrent;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

using AtariGo.Client.Features.Games.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.Services;

internal sealed class StubGameSessionStream : IGameSessionStream
{
    private const string SimulatedLostConfirmation = "Simulated lost confirmation.";

    private readonly Channel<GameSessionServerEvent> _events =
        Channel.CreateUnbounded<GameSessionServerEvent>();

    public ConcurrentQueue<GameSessionClientEvent> Sent { get; } =
        new ConcurrentQueue<GameSessionClientEvent>();

    public bool FailSend { get; set; }

    public Exception? SendFailure { get; set; }

    public TaskCompletionSource? CompleteGate { get; set; }

    public bool IsCompleting { get; private set; }

    public bool WasCancelledBeforeCompletion { get; private set; }

    public bool KeepResponseOpen { get; set; }

    public TaskCompletionSource? SendCompletion { get; set; }

    public bool IsDisposed { get; private set; }

    public CancellationToken ReadCancellation { get; private set; }

    public void Publish(GameSessionServerEvent serverEvent)
    {
        _events.Writer.TryWrite(serverEvent);
    }

    public void Fail(Exception exception)
    {
        _events.Writer.TryComplete(exception);
    }

    public void FinishResponse()
    {
        _events.Writer.TryComplete();
    }

    public async Task CompleteAsync(CancellationToken cancellationToken)
    {
        IsCompleting = true;
        WasCancelledBeforeCompletion = ReadCancellation.IsCancellationRequested;
        if (CompleteGate is not null)
        {
            await CompleteGate.Task.WaitAsync(cancellationToken);
        }
        if (!KeepResponseOpen)
        {
            _events.Writer.TryComplete();
        }
    }

    public async IAsyncEnumerable<GameSessionServerEvent> ReadEventsAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ReadCancellation = cancellationToken;
        await foreach (GameSessionServerEvent serverEvent in _events.Reader.ReadAllAsync(
            cancellationToken))
        {
            yield return serverEvent;
        }
    }

    public Task SendChatMessageAsync(string text, CancellationToken cancellationToken)
    {
        return SendEventAsync(
            new GameSessionClientEvent
            {
                SendChatMessage = new SendChatMessage { Text = text }
            },
            cancellationToken);
    }

    public async Task SendEventAsync(
        GameSessionClientEvent clientEvent,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Sent.Enqueue(clientEvent.Clone());
        if (SendFailure is not null)
        {
            throw SendFailure;
        }
        if (FailSend)
        {
            throw new IOException(SimulatedLostConfirmation);
        }
        if (SendCompletion is not null)
        {
            await SendCompletion.Task.WaitAsync(cancellationToken);
        }
    }

    public ValueTask DisposeAsync()
    {
        IsDisposed = true;
        _events.Writer.TryComplete();
        return ValueTask.CompletedTask;
    }
}