namespace AtariGo.Server.Features.Profiles.Application;

public sealed record UserProfileSnapshot(
    string UserName,
    string Email)
{
    public required int Wins
    {
        get; init;
    }

    public required int AvatarId
    {
        get; init;
    }
}
