namespace AtariGo.Server.Application.Authentication;

public enum RegistrationStatus
{
    Success,
    UsernameTaken,
    EmailTaken,
    Error,
    ReservedUserName
}
