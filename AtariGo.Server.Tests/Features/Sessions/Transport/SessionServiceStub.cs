using AtariGo.Server.Features.Sessions.Application;

namespace AtariGo.Server.Tests.Features.Sessions.Transport;

internal sealed class SessionServiceStub : ISessionService
{
    public const long SessionId = 10;
    private const int UserId = 1;
    private const string UserName = "Host";

    private readonly Exception? _operationFailure;

    public SessionServiceStub(Exception? operationFailure = null)
    {
        _operationFailure = operationFailure;
    }

    public long? ClosedSessionId { get; private set; }

    public Task<SessionIdentity?> ValidateSessionAsync(
        string sessionToken, CancellationToken cancellationToken)
    {
        return Task.FromResult<SessionIdentity?>(new SessionIdentity(UserId, UserName));
    }

    public Task<SessionConnectionInfo?> OpenConnectionAsync(
        string sessionToken, CancellationToken cancellationToken)
    {
        return _operationFailure is null
            ? Task.FromResult<SessionConnectionInfo?>(new SessionConnectionInfo(
                SessionId, UserId, UserName))
            : Task.FromException<SessionConnectionInfo?>(_operationFailure);
    }

    public Task CloseConnectionAsync(long sessionId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ClosedSessionId = sessionId;
        return Task.CompletedTask;
    }

    public Task LogoutAsync(string sessionToken, CancellationToken cancellationToken)
    {
        return _operationFailure is null
            ? Task.CompletedTask
            : Task.FromException(_operationFailure);
    }
}
