namespace AtariGo.Client.Features.Authentication.Models;

public enum PasswordRecoveryResult
{
    Unconfirmed,
    Accepted,
    Reset,
    MissingFields,
    InvalidCode,
    InvalidPassword,
    ConfirmationMismatch,
    RateLimited,
    Unavailable,
    DeliveryFailed,
    NotSaved
}
