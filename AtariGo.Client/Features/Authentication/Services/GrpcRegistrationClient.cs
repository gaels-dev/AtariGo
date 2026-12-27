using System.Globalization;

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
                    PasswordConfirmation = registrationDraft.PasswordConfirmation,
                    CultureName = CultureInfo.CurrentUICulture.Name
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

        public async Task<RegisterAccountResponse> ConfirmAsync(string token, string code,
            CancellationToken cancellationToken)
        {
            var confirmation = new ConfirmRegistrationRequest
            {
                RegistrationToken = token,
                Code = code
            };
            try
            {
                return await GrpcCallPolicy.ExecuteAsync(() => _client.ConfirmRegistrationAsync(
                    confirmation, GrpcCallPolicy.CreateOptions(cancellationToken)).ResponseAsync);
            }
            finally
            {
                confirmation.Code = string.Empty;
                confirmation.RegistrationToken = string.Empty;
            }
        }

        public async Task<RegisterAccountResponse> ResendAsync(string token,
            CancellationToken cancellationToken)
        {
            var challenge = new RegistrationChallengeRequest
            {
                RegistrationToken = token,
                CultureName = CultureInfo.CurrentUICulture.Name
            };
            try
            {
                return await GrpcCallPolicy.ExecuteAsync(() => _client.ResendRegistrationCodeAsync(
                    challenge, GrpcCallPolicy.CreateOptions(cancellationToken)).ResponseAsync);
            }
            finally
            {
                challenge.RegistrationToken = string.Empty;
            }
        }

        public async Task CancelAsync(string token, CancellationToken cancellationToken)
        {
            var challenge = new RegistrationChallengeRequest { RegistrationToken = token };
            try
            {
                await GrpcCallPolicy.ExecuteAsync(() => _client.CancelRegistrationAsync(
                    challenge, GrpcCallPolicy.CreateOptions(cancellationToken)).ResponseAsync);
            }
            finally
            {
                challenge.RegistrationToken = string.Empty;
            }
        }
    }
}
