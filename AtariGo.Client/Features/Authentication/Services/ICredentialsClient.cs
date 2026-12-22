using AtariGo.Client.Features.Authentication.Models;

namespace AtariGo.Client.Features.Authentication.Services;

public interface ICredentialsClient
{
    Task<PasswordChangeResult> ChangePasswordAsync(PasswordChangeInput input,
        CancellationToken cancellationToken);
}
