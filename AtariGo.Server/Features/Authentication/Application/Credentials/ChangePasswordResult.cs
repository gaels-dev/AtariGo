namespace AtariGo.Server.Features.Authentication.Application.Credentials;

public enum ChangePasswordResult
{
    Changed,
    IncorrectCurrentPassword,
    InvalidNewPassword,
    ConfirmationMismatch,
    CredentialChanged,
    AccountUnavailable
}
