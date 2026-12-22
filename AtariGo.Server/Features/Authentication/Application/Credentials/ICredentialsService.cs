using AtariGo.Server.Application.Sessions;

namespace AtariGo.Server.Features.Authentication.Application.Credentials;

public interface ICredentialsService
{
    Task<ChangePasswordResult> ChangePasswordAsync(SessionIdentity identity,
        ChangePasswordCommand command, CancellationToken cancellationToken);
}
