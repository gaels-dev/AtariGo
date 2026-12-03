namespace AtariGo.Server.Application.Rooms;

public sealed record RoomStartReservation(
    Guid ReservationId,
    PrivateRoom Room,
    long? SavedGameId = null);
