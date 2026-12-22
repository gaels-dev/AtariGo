namespace AtariGo.Server.Features.Rooms.Application;

public sealed record RoomStartRequest(int RoomId, int ExpectedVersion, int UserId)
{
    public bool RequirePlayerConfirmation { get; init; }
}
