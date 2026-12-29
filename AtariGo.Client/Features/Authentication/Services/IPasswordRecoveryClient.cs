using AtariGo.Client.Features.Authentication.Models;

namespace AtariGo.Client.Features.Authentication.Services;

public interface IPasswordRecoveryClient
{
    Task<PasswordRecoveryRequestResult> RequestAsync(string identifier,
        CancellationToken cancellationToken);

    Task<PasswordRecoveryResult> ResetAsync(PasswordRecoveryInput input,
        CancellationToken cancellationToken);
}
