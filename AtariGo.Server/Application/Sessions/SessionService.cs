using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Application.PasswordRecovery;
using AtariGo.Server.Concurrency;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Security;

namespace AtariGo.Server.Application.Sessions;

public sealed class SessionService : ISessionService
{
    private static readonly TimeSpan sessionIdleLifetime =
        TimeSpan.FromHours(1);

    private readonly AtariGoDbContext _dbContext;
    private readonly ISessionTokenProvider _tokenProvider;
    private readonly ISessionConnectionRegistry _connectionRegistry;
    private readonly TimeProvider _timeProvider;
    private readonly RecoverySessionRevoker _revoker;

    public SessionService(
        AtariGoDbContext dbContext,
        ISessionTokenProvider tokenProvider,
        ISessionConnectionRegistry connectionRegistry,
        TimeProvider timeProvider,
        RecoverySessionRevoker revoker)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(tokenProvider);
        ArgumentNullException.ThrowIfNull(connectionRegistry);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(revoker);

        _dbContext = dbContext;
        _tokenProvider = tokenProvider;
        _connectionRegistry = connectionRegistry;
        _timeProvider = timeProvider;
        _revoker = revoker;
    }

    public async Task<SessionIdentity?> ValidateSessionAsync(
        string sessionToken,
        CancellationToken cancellationToken)
    {
        Session? session = await ActiveSessions(sessionToken)
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        if (session is null || !IsSessionValid(session, _timeProvider.GetUtcNow().UtcDateTime))
        {
            return null;
        }

        return new SessionIdentity(session.UserId, session.User.UserName);
    }

    public async Task<SessionConnectionInfo?> OpenConnectionAsync(
        string sessionToken,
        CancellationToken cancellationToken)
    {
        Session? session = await FindActiveSessionAsync(
            sessionToken,
            cancellationToken);
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        if (session is null || !IsSessionValid(session, now))
        {
            return null;
        }

        ExtendSession(session, now);
        await _dbContext.SaveChangesAsync(cancellationToken);
        IReadOnlyList<FriendPresenceEntry> friends =
            await FindFriendsAsync(session.UserId, cancellationToken);

        return new SessionConnectionInfo(session.SessionId, session.UserId, session.User.UserName)
        {
            Friends = friends
        };
    }

    public async Task CloseConnectionAsync(
        long sessionId,
        CancellationToken cancellationToken)
    {
        Session? session = await _dbContext.Sessions
            .SingleOrDefaultAsync(
                candidate => candidate.SessionId == sessionId
                    && candidate.State == DatabaseValues.SessionStates.Active,
                cancellationToken);
        if (session is null)
        {
            return;
        }

        ExtendSession(session, _timeProvider.GetUtcNow().UtcDateTime);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task LogoutAsync(
        string sessionToken,
        CancellationToken cancellationToken)
    {
        Session? session = await FindSessionByTokenAsync(
            sessionToken,
            cancellationToken);
        if (session is null)
        {
            return;
        }

        using AsyncOperationLease access = await _connectionRegistry.EnterAccessAsync(
            session.UserId, cancellationToken);
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        int updated = await _dbContext.Sessions.Where(candidate => candidate.SessionId
            == session.SessionId && candidate.State == DatabaseValues.SessionStates.Active)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(candidate => candidate.State, DatabaseValues.SessionStates.Revoked)
                .SetProperty(candidate => candidate.LastActivityAt, now), cancellationToken);
        if (updated == 0)
        {
            return;
        }
        await _revoker.DisconnectAsync(session.UserId, new[] { session.SessionId });
    }

    private Task<Session?> FindActiveSessionAsync(
        string sessionToken,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return Task.FromResult<Session?>(null);
        }

        return ActiveSessions(sessionToken).SingleOrDefaultAsync(cancellationToken);
    }

    private IQueryable<Session> ActiveSessions(string sessionToken)
    {
        string tokenHash = _tokenProvider.Hash(sessionToken);
        return _dbContext.Sessions
            .Include(candidate => candidate.User)
            .Where(candidate => candidate.SessionTokenHash == tokenHash
                && candidate.State == DatabaseValues.SessionStates.Active);
    }

    private Task<Session?> FindSessionByTokenAsync(
        string sessionToken,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return Task.FromResult<Session?>(null);
        }

        string tokenHash = _tokenProvider.Hash(sessionToken);
        return _dbContext.Sessions.SingleOrDefaultAsync(
            candidate => candidate.SessionTokenHash == tokenHash,
            cancellationToken);
    }

    private bool IsSessionValid(Session session, DateTime now)
    {
        bool isWithinIdleLifetime = session.ExpiresAt > now
            || _connectionRegistry.IsSessionConnected(session.SessionId);
        return isWithinIdleLifetime
            && session.User.State == DatabaseValues.AccountStates.Active;
    }

    private void ExtendSession(Session session, DateTime now)
    {
        session.LastActivityAt = now;
        session.ExpiresAt = now.Add(sessionIdleLifetime);
    }

    private async Task<IReadOnlyList<FriendPresenceEntry>> FindFriendsAsync(
        int userId,
        CancellationToken cancellationToken)
    {
        List<int> friendIds = await FindFriendIdsAsync(
            userId,
            cancellationToken);
        return await _dbContext.Users
            .AsNoTracking()
            .Where(friend => friendIds.Contains(friend.UserId)
                && friend.State == DatabaseValues.AccountStates.Active)
            .OrderBy(friend => friend.UserName)
            .Select(friend => new FriendPresenceEntry(
                friend.UserId,
                friend.UserName,
                false))
            .ToListAsync(cancellationToken);
    }

    private Task<List<int>> FindFriendIdsAsync(
        int userId,
        CancellationToken cancellationToken)
    {
        return _dbContext.Friendships
            .AsNoTracking()
            .Where(friendship => friendship.UserId == userId
                || friendship.FriendUserId == userId)
            .Select(friendship => friendship.UserId == userId
                ? friendship.FriendUserId
                : friendship.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
