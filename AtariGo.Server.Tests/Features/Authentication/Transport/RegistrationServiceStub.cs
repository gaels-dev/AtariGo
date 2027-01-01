using AtariGo.Server.Features.Authentication.Application;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

internal sealed class RegistrationServiceStub : IRegistrationService
{
    public RegistrationStatus PreparationStatus { get; set; } = RegistrationStatus.Prepared;

    public Exception? Failure { get; set; }

    public int RegistrationCalls { get; private set; }

    public Task<RegistrationPreparation> PrepareAsync(RegisterAccountCommand command,
        CancellationToken cancellationToken)
    {
        if (Failure is not null)
        {
            return Task.FromException<RegistrationPreparation>(Failure);
        }
        return Task.FromResult(new RegistrationPreparation
        {
            Status = PreparationStatus, UserName = command.UserName,
            Email = command.Email, PasswordHash = "test-password-hash"
        });
    }

    public Task<RegistrationStatus> RegisterAccountAsync(RegistrationPreparation preparation,
        CancellationToken cancellationToken)
    {
        RegistrationCalls++;
        return Task.FromResult(RegistrationStatus.Success);
    }
}
