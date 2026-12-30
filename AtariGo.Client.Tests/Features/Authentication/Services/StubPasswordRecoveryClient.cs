using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;

namespace AtariGo.Client.Tests.Features.Authentication.Services;

public sealed class StubPasswordRecoveryClient : IPasswordRecoveryClient
{
    private const int DefaultRetryAfterSeconds = 30;

    public Task<PasswordRecoveryResult> Response { get; set; } =
        Task.FromResult(PasswordRecoveryResult.Reset);

    public CancellationToken RequestToken { get; private set; }

    public int ResetCalls { get; private set; }

    public int RequestCalls { get; private set; }

    public Task<PasswordRecoveryRequestResult> RequestAsync(
        string identifier,
        CancellationToken cancellationToken)
    {
        RequestCalls++;
        return Task.FromResult(new PasswordRecoveryRequestResult(
            PasswordRecoveryResult.Accepted,
            DefaultRetryAfterSeconds));
    }

    public Task<PasswordRecoveryResult> ResetAsync(
        PasswordRecoveryInput input,
        CancellationToken cancellationToken)
    {
        RequestToken = cancellationToken;
        ResetCalls++;
        return Response;
    }
}