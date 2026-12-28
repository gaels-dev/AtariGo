using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Tests.Features.Rooms.Support;

internal sealed class TestGameLifecycleService : IGameLifecycleService
{
    public const long SavedGameId = 42;

    private readonly IRoomsService _rooms;

    public RoomOperationStatus? StartFailure { get; set; }

    public TestGameLifecycleService(IRoomsService rooms)
    {
        _rooms = rooms;
    }

    public async Task<RoomOperationResult> StartGameAsync(
        RoomStartRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (StartFailure.HasValue)
        {
            return new RoomOperationResult(StartFailure.Value);
        }
        RoomStartReservationResult result = _rooms.ReserveStart(request);
        if (result.Reservation is null)
        {
            return new RoomOperationResult(result.Status, result.Room);
        }

        try
        {
            bool ready = await _rooms.WaitForStartConfirmationAsync(result.Reservation,
                cancellationToken);
            return ready ? _rooms.CompleteStart(result.Reservation, SavedGameId)
                : new RoomOperationResult(RoomOperationStatus.StartInterrupted);
        }
        finally
        {
            _rooms.CancelStart(result.Reservation);
        }
    }

    public Task<long> StartPublicGameAsync(
        PublicMatchStartRequest request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(SavedGameId);
    }

}
