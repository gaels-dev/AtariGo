namespace AtariGo.Server.Features.Authentication.Application;

public sealed record PendingRegistration
{
    public string TokenHash { get; init; } = string.Empty;

    public RegistrationPreparation? Account { get; init; }

    public string CodeHash { get; init; } = string.Empty;

    public string CultureName { get; init; } = string.Empty;

    public DateTime ExpiresAt { get; init; }

    public DateTime ValidUntil { get; init; }

    public int Attempts { get; init; }

    public RegistrationStatus Status { get; init; } = RegistrationStatus.DeliveryFailed;
}
