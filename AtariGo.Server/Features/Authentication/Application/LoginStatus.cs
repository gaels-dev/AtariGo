namespace AtariGo.Server.Features.Authentication.Application;

public enum LoginStatus
{
    Success,
    AccountRestricted,
    InvalidCredentials,
    ChallengeRequired,
    InvalidCode,
    CodeExpired,
    InvalidChallenge,
    TemporarilyLocked,
    DeliveryFailed,
    RateLimited,
    Unavailable,
    AlreadySignedIn
}
