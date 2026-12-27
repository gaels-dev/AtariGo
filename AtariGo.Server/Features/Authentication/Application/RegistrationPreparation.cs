namespace AtariGo.Server.Features.Authentication.Application;

public sealed record RegistrationPreparation
{
    public RegistrationStatus Status { get; init; } = RegistrationStatus.Error;

    public string UserName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string PasswordHash { get; init; } = string.Empty;
}
