namespace AtariGo.Server.Features.Rooms.Application;

public sealed record PrivateRoom(
    int RoomId,
    string InvitationCode,
    LobbyConfiguration Configuration)
{
    public required LobbyParticipant Host
    {
        get; init;
    }

    public LobbyParticipant? Opponent
    {
        get; init;
    }

    public int Version { get; init; } = 1;

    public long? GameId
    {
        get; init;
    }

    public bool IsClosed
    {
        get; init;
    }

    public Guid? StartAttemptId { get; init; }
    public PrivateRoomNotice Notice { get; init; }
}
