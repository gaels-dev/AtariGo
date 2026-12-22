namespace AtariGo.Server.Features.Rooms.Application;

internal sealed class RoomStartConfirmation
{
    private readonly TaskCompletionSource _ready =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public RoomStartConfirmation(DateTimeOffset deadline)
    {
        Deadline = deadline;
    }

    public DateTimeOffset Deadline { get; }
    public bool HostConfirmed { get; private set; }
    public bool OpponentConfirmed { get; private set; }
    public bool IsReady => HostConfirmed && OpponentConfirmed;
    public Task Ready => _ready.Task;

    public void Confirm(bool isHost)
    {
        if (isHost)
        {
            HostConfirmed = true;
        }
        else
        {
            OpponentConfirmed = true;
        }

        if (IsReady)
        {
            _ready.TrySetResult();
        }
    }

    public void Interrupt()
    {
        _ready.TrySetResult();
    }
}
