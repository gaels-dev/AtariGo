
namespace AtariGo.Server.Features.Authentication.Application;

public interface IRegistrationService
{
    Task<RegistrationStatus> RegisterAccountAsync(
        RegisterAccountCommand command,
        CancellationToken cancellationToken);
}
