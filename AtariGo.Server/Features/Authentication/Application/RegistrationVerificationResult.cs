namespace AtariGo.Server.Features.Authentication.Application;

public sealed record RegistrationVerificationResult(RegistrationStatus Status)
{
    public string Token { get; init; } = string.Empty;

    public DateTime? ExpiresAt { get; init; }
}
