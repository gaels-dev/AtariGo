namespace AtariGo.Server.Features.Profiles.Application;

public sealed record ProfileUpdateInput(int UserId, string UserName, int AvatarId);
