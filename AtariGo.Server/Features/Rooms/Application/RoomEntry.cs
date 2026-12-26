namespace AtariGo.Server.Features.Rooms.Application;

internal sealed class RoomEntry
{
    public RoomEntry(PrivateRoom snapshot, DateTimeOffset expiresAt)
    {
        Snapshot = snapshot;
        ExpiresAt = expiresAt;
    }

    public PrivateRoom Snapshot
    {
        get; private set;
    }

    public Guid? StartReservationId
    {
        get; set;
    }

    public long? SavedStartGameId
    {
        get; set;
    }

    public Guid? CompletedStartReservationId
    {
        get; set;
    }

    public DateTimeOffset? StartRecoveryDeadline { get; set; }
    public PrivateRoomNotice PendingDeparture { get; set; }
    public RoomStartConfirmation? StartConfirmation { get; set; }

    public bool IsStarting => StartReservationId is not null || SavedStartGameId is not null;

    public DateTimeOffset ExpiresAt
    {
        get;
    }

    public TaskCompletionSource<PrivateRoom> Changed
    {
        get; private set;
    } =
        CreateSignal();

    public void Publish(PrivateRoom snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        TaskCompletionSource<PrivateRoom> previousSignal = Changed;
        Snapshot = snapshot;
        Changed = CreateSignal();
        previousSignal.SetResult(snapshot);
    }

    private static TaskCompletionSource<PrivateRoom> CreateSignal()
    {
        return new TaskCompletionSource<PrivateRoom>(
            TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
