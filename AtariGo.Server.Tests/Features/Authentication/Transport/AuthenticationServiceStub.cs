using AtariGo.Server.Features.Authentication.Application;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

internal sealed class AuthenticationServiceStub : IAuthenticationService
{
    public LoginOperationResult Result { get; set; } = new(LoginStatus.InvalidCredentials);

    public Exception? Failure { get; set; }

    public LoginCommand? LoginCommand { get; private set; }

    public LoginCodeCommand? CodeCommand { get; private set; }

    public LoginChallengeCommand? ChallengeCommand { get; private set; }

    public string ReceivedPassword { get; private set; } = string.Empty;

    public string? CancelledChallenge { get; private set; }

    public CancellationToken ReceivedCancellation { get; private set; }

    public int Calls { get; private set; }

    public Task<LoginOperationResult> LoginAsync(
        LoginCommand command, CancellationToken cancellationToken)
    {
        LoginCommand = command;
        ReceivedPassword = command.Password;
        return CompleteAsync(cancellationToken);
    }

    public Task<LoginOperationResult> VerifyAsync(
        LoginCodeCommand command, CancellationToken cancellationToken)
    {
        CodeCommand = command;
        return CompleteAsync(cancellationToken);
    }

    public Task<LoginOperationResult> ResendAsync(
        LoginChallengeCommand command, CancellationToken cancellationToken)
    {
        ChallengeCommand = command;
        return CompleteAsync(cancellationToken);
    }

    public Task CancelAsync(string token, CancellationToken cancellationToken)
    {
        Calls++;
        CancelledChallenge = token;
        ReceivedCancellation = cancellationToken;
        return Failure is null ? Task.CompletedTask : Task.FromException(Failure);
    }

    private Task<LoginOperationResult> CompleteAsync(CancellationToken cancellationToken)
    {
        Calls++;
        ReceivedCancellation = cancellationToken;
        return Failure is null ? Task.FromResult(Result)
            : Task.FromException<LoginOperationResult>(Failure);
    }
}
