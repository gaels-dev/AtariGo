
namespace AtariGo.Server.Features.Authentication.Application;

public interface IRegistrationService
{
    Task<RegistrationPreparation> PrepareAsync(
        RegisterAccountCommand command,
        CancellationToken cancellationToken);

    Task<RegistrationStatus> RegisterAccountAsync(RegistrationPreparation preparedRegistration,
        CancellationToken cancellationToken);
}
