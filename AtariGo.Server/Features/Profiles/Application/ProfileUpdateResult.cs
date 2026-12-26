namespace AtariGo.Server.Features.Profiles.Application;

public sealed record ProfileUpdateResult(
    ProfileUpdateStatus Status,
    UserProfileSnapshot? Profile = null);
