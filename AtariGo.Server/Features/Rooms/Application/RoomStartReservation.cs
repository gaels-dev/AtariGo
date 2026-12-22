namespace AtariGo.Server.Features.Rooms.Application;

public sealed record RoomStartReservation(
    Guid ReservationId,
    PrivateRoom Room,
    long? SavedGameId = null)
{
    internal RoomStartConfirmation? Confirmation { get; init; }
}
