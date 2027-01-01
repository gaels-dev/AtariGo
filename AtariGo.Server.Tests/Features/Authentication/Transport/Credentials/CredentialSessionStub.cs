using AtariGo.Server.Features.Sessions.Application;

namespace AtariGo.Server.Tests.Features.Authentication.Transport.Credentials;

internal sealed class CredentialSessionStub : ISessionService
{
    public const string ValidToken = "owner";
    public const int OwnerId = 1;

    public string? ReceivedToken { get; private set; }

    public Task<SessionIdentity?> ValidateSessionAsync(
        string sessionToken, CancellationToken cancellationToken)
    {
        ReceivedToken = sessionToken;
        SessionIdentity? identity = sessionToken == ValidToken
            ? new SessionIdentity(OwnerId, "Owner") : null;
        return Task.FromResult(identity);
    }

    public Task<SessionConnectionInfo?> OpenConnectionAsync(
        string sessionToken, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    public Task CloseConnectionAsync(long sessionId, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    public Task LogoutAsync(string sessionToken, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }
}
