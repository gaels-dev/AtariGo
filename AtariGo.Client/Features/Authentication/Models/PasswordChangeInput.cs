using AtariGo.Contracts.Validation;

namespace AtariGo.Client.Features.Authentication.Models;

public sealed class PasswordChangeInput
{
    public string CurrentPassword { get; set; } = string.Empty;

    public string NewPassword { get; set; } = string.Empty;

    public string Confirmation { get; set; } = string.Empty;

    public PasswordChangeResult? Validate()
    {
        if (string.IsNullOrEmpty(CurrentPassword) || string.IsNullOrEmpty(NewPassword)
            || string.IsNullOrEmpty(Confirmation))
        {
            return PasswordChangeResult.MissingFields;
        }
        if (!PasswordPolicy.HasValidUnicode(CurrentPassword))
        {
            return PasswordChangeResult.IncorrectCurrentPassword;
        }
        if (!PasswordPolicy.IsValid(NewPassword))
        {
            return PasswordChangeResult.InvalidNewPassword;
        }
        if (!string.Equals(NewPassword, Confirmation, StringComparison.Ordinal))
        {
            return PasswordChangeResult.ConfirmationMismatch;
        }
        return null;
    }

    public void Clear()
    {
        CurrentPassword = string.Empty;
        NewPassword = string.Empty;
        Confirmation = string.Empty;
    }
}
