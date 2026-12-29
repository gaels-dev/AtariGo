namespace AtariGo.Client.Features.Authentication.Models;

public readonly record struct PasswordRecoveryRequestResult(
    PasswordRecoveryResult Status, int ResendAfterSeconds);
