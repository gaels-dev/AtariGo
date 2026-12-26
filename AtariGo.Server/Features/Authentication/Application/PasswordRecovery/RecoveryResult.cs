namespace AtariGo.Server.Features.Authentication.Application.PasswordRecovery;

public enum RecoveryResult
{
    Accepted,
    Reset,
    InvalidCode,
    InvalidPassword,
    ConfirmationMismatch,
    RateLimited,
    Unavailable,
    DeliveryFailed,
    NotSaved
}
