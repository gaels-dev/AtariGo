namespace AtariGo.Client.Features.Authentication.Models;

public enum PasswordChangeResult
{
    Unconfirmed,
    Changed,
    MissingFields,
    IncorrectCurrentPassword,
    InvalidNewPassword,
    ConfirmationMismatch,
    CredentialChanged,
    SessionExpired,
    AccountUnavailable
}
