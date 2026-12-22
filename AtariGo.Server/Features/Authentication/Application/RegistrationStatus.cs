namespace AtariGo.Server.Features.Authentication.Application;

public enum RegistrationStatus
{
    Success,
    UsernameTaken,
    EmailTaken,
    Error,
    ReservedUserName
}
