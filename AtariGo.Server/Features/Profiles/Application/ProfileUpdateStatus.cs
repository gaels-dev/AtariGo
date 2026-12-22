namespace AtariGo.Server.Features.Profiles.Application;

public enum ProfileUpdateStatus
{
    Updated,
    InvalidUserName,
    UserNameTaken,
    InvalidAvatar,
    AvatarLocked,
    AccountUnavailable
}
