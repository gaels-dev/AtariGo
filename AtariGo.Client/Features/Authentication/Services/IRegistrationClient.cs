using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Authentication.Services;

public interface IRegistrationClient
{
    Task<RegisterAccountResponse> RegisterAccountAsync(
        RegistrationDraft registrationDraft,
        CancellationToken cancellationToken = default);
}
