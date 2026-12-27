namespace AtariGo.Server.Features.Authentication.Application;

public enum RegistrationStatus
{
    Success,
    UsernameTaken,
    EmailTaken,
    Error,
    ReservedUserName,
    VerificationRequired,
    InvalidCode,
    CodeExpired,
    InvalidChallenge,
    RateLimited,
    DeliveryFailed,
    Unavailable,
    Prepared
}
