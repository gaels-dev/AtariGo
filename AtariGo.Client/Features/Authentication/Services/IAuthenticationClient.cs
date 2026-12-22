using AtariGo.Client.Features.Authentication.Models;

namespace AtariGo.Client.Features.Authentication.Services;

public interface IAuthenticationClient
{
    Task<LoginAttemptResult> LoginAsync(string identifier, string password,
        CancellationToken cancellationToken = default);

    Task<LoginAttemptResult> VerifyLoginCodeAsync(string token, string code,
        CancellationToken cancellationToken);

    Task<LoginAttemptResult> ResendLoginCodeAsync(string token,
        CancellationToken cancellationToken);

    Task CancelLoginAsync(string token, CancellationToken cancellationToken);
}
