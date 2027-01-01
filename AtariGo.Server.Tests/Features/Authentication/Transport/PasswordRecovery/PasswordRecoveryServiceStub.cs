using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;

namespace AtariGo.Server.Tests.Features.Authentication.Transport.PasswordRecovery;

internal sealed class PasswordRecoveryServiceStub : IPasswordRecoveryService
{
    public RecoveryResult RequestResult { get; set; } = RecoveryResult.Accepted;

    public RecoveryResult ResetResult { get; set; } = RecoveryResult.Reset;

    public Exception? Failure { get; set; }

    public RecoveryRequestCommand? Request { get; private set; }

    public PasswordResetCommand? Reset { get; private set; }

    public Task<RecoveryResult> RequestAsync(RecoveryRequestCommand command,
        CancellationToken cancellationToken)
    {
        Request = command;
        return CompleteAsync(RequestResult);
    }

    public Task<RecoveryResult> ResetAsync(PasswordResetCommand command,
        CancellationToken cancellationToken)
    {
        Reset = command;
        return CompleteAsync(ResetResult);
    }

    private Task<RecoveryResult> CompleteAsync(RecoveryResult result)
    {
        return Failure is null ? Task.FromResult(result)
            : Task.FromException<RecoveryResult>(Failure);
    }
}
