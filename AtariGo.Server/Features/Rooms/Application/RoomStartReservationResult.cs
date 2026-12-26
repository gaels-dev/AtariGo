namespace AtariGo.Server.Features.Rooms.Application;

public sealed record RoomStartReservationResult(
    RoomOperationStatus Status,
    PrivateRoom? Room = null,
    RoomStartReservation? Reservation = null);
