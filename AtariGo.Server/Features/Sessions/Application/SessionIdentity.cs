namespace AtariGo.Server.Features.Sessions.Application;

public sealed record SessionIdentity(int UserId, string UserName)
{
    public int? AvatarId { get; init; }
}
