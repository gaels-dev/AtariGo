using AtariGo.Server.Infrastructure.Concurrency;
using AtariGo.Server.Features.Rooms.Application.Invitations;

namespace AtariGo.Server.Features.Sessions.Application;

public interface ISessionConnectionRegistry : IRoomInvitationNotifier
{
    event Action<int>? PlayerDisconnected;

    Task<AsyncOperationLease> EnterAccessAsync(int userId, CancellationToken cancellationToken);

    SessionConnectionLease? Register(SessionConnectionInfo connectionInfo);

    IReadOnlyList<FriendPresenceEntry> CreatePresenceSnapshot(
        SessionConnectionInfo connectionInfo);

    bool IsSessionConnected(long sessionId);

    void AddFriendship(SessionIdentity firstUser, SessionIdentity secondUser);

    void RemoveFriendship(int firstUserId, int secondUserId);

    void UpdateUserName(int userId, string userName);

    bool Remove(SessionConnectionLease connection);

    void DisconnectSession(long sessionId, bool passwordChanged = false);
}
