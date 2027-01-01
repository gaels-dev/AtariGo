using AtariGo.Server.Features.Authentication.Application.Credentials;
using AtariGo.Server.Features.Sessions.Application;

namespace AtariGo.Server.Tests.Features.Authentication.Transport.Credentials;

internal sealed class CredentialsServiceStub : ICredentialsService
{
    public ChangePasswordResult Result { get; set; } = ChangePasswordResult.Changed;

    public Exception? Failure { get; set; }

    public ChangePasswordCommand? Command { get; private set; }

    public SessionIdentity? Identity { get; private set; }

    public CancellationToken ReceivedCancellation { get; private set; }

    public int Calls { get; private set; }

    public Task<ChangePasswordResult> ChangePasswordAsync(SessionIdentity identity,
        ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        Calls++;
        Identity = identity;
        Command = command;
        ReceivedCancellation = cancellationToken;
        return Failure is null ? Task.FromResult(Result)
            : Task.FromException<ChangePasswordResult>(Failure);
    }
}
