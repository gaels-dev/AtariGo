using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Authentication.Services
{
    public sealed class StubRegistrationClient : IRegistrationClient
    {
        private readonly Func<CancellationToken, Task<RegisterAccountResponse>> _register;

        public StubRegistrationClient(
            Func<CancellationToken, Task<RegisterAccountResponse>> register)
        {
            ArgumentNullException.ThrowIfNull(register);
            _register = register;
        }

        public RegistrationDraft? LastDraft { get; private set; }

        public int Calls { get; private set; }

        public Func<CancellationToken, Task<RegisterAccountResponse>> Confirm { get; set; } =
            _ => Task.FromResult(new RegisterAccountResponse
            {
                Result = RegistrationResult.Success
            });

        public int ConfirmationCalls { get; private set; }

        public string? CancelledToken { get; private set; }

        public Task<RegisterAccountResponse> ConfirmAsync(string token, string code,
            CancellationToken cancellationToken)
        {
            ConfirmationCalls++;
            return Confirm(cancellationToken);
        }

        public Task<RegisterAccountResponse> ResendAsync(string token,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new RegisterAccountResponse
            {
                Result = RegistrationResult.VerificationRequired
            });
        }

        public Task CancelAsync(string token, CancellationToken cancellationToken)
        {
            CancelledToken = token;
            return Task.CompletedTask;
        }

        public Task<RegisterAccountResponse> RegisterAccountAsync(
            RegistrationDraft registrationDraft,
            CancellationToken cancellationToken = default)
        {
            LastDraft = registrationDraft;
            Calls++;
            return _register(cancellationToken);
        }
    }
}
