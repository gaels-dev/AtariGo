using Grpc.Core;

using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Authentication.Services
{
    public sealed class GrpcRegistrationClient : IRegistrationClient
    {
        private readonly Registration.RegistrationClient _client;

        public GrpcRegistrationClient()
            : this(GrpcClientConnection.Shared.CallInvoker)
        {
        }

        public GrpcRegistrationClient(CallInvoker callInvoker)
        {
            ArgumentNullException.ThrowIfNull(callInvoker);
            _client = new Registration.RegistrationClient(callInvoker);
        }

        public async Task<RegisterAccountResponse> RegisterAccountAsync(
            RegistrationDraft registrationDraft,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(registrationDraft);

            var request = new RegisterAccountRequest
                {
                    UserName = registrationDraft.UserName,
                    Email = registrationDraft.Email,
                    Password = registrationDraft.Password,
                    PasswordConfirmation = registrationDraft.PasswordConfirmation
                };
            try
            {
                return await GrpcCallPolicy.ExecuteAsync(() => _client.RegisterAccountAsync(
                    request, GrpcCallPolicy.CreateOptions(cancellationToken)).ResponseAsync);
            }
            finally
            {
                request.Password = string.Empty;
                request.PasswordConfirmation = string.Empty;
            }
        }
    }
}
