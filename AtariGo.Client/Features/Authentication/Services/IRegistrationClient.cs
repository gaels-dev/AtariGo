using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Authentication.Services;

public interface IRegistrationClient
{
    Task<RegisterAccountResponse> RegisterAccountAsync(
        RegistrationDraft registrationDraft,
        CancellationToken cancellationToken = default);

    Task<RegisterAccountResponse> ConfirmAsync(string token, string code,
        CancellationToken cancellationToken);

    Task<RegisterAccountResponse> ResendAsync(string token, CancellationToken cancellationToken);

    Task CancelAsync(string token, CancellationToken cancellationToken);
}
