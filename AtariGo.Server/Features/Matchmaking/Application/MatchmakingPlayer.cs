namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed record MatchmakingPlayer
{
    public string PlayerKey { get; init; } = string.Empty;

    public int? UserId
    {
        get; init;
    }

    public string DisplayName { get; init; } = string.Empty;

    public int? AvatarId { get; init; }

    public string? GuestName
    {
        get; init;
    }

    public Guid? GuestIdentityId
    {
        get; init;
    }
}
