using AtariGo.Server.Features.Sessions.Application;

namespace AtariGo.Server.Features.Authentication.Application.Credentials;

public interface ICredentialsService
{
    Task<ChangePasswordResult> ChangePasswordAsync(SessionIdentity identity,
        ChangePasswordCommand command, CancellationToken cancellationToken);
}
