using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Infrastructure.Concurrency;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;
using AtariGo.Server.Infrastructure.Security;

namespace AtariGo.Server.Features.Sessions.Application;

public sealed class SessionService : ISessionService
{
    private static readonly TimeSpan sessionIdleLifetime =
        TimeSpan.FromHours(1);

    private readonly AtariGoDbContext _dbContext;
    private readonly ILogger<SessionService> _logger;
    private readonly ISessionConnectionRegistry _connectionRegistry;
    private readonly TimeProvider _timeProvider;
    private readonly RecoverySessionRevoker _revoker;

    public SessionService(
        AtariGoDbContext dbContext,
        ILogger<SessionService> logger,
        ISessionConnectionRegistry connectionRegistry,
        TimeProvider timeProvider,
        RecoverySessionRevoker revoker)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(connectionRegistry);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(revoker);

        _dbContext = dbContext;
        _logger = logger;
        _connectionRegistry = connectionRegistry;
        _timeProvider = timeProvider;
        _revoker = revoker;
    }

    public async Task<SessionIdentity?> ValidateSessionAsync(
        string sessionToken,
        CancellationToken cancellationToken)
    {
        Session? session = await SessionsByToken(sessionToken)
            .Include(candidate => candidate.User.Profile)
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        if (RejectSession(session, nameof(ValidateSessionAsync),
            _timeProvider.GetUtcNow().UtcDateTime))
        {
            return null;
        }

        return new SessionIdentity(session!.UserId, session.User.UserName)
        {
            AvatarId = session.User.Profile?.AvatarId ?? DatabaseValues.AvatarIds.Default
        };
    }

    public async Task<SessionConnectionInfo?> OpenConnectionAsync(
        string sessionToken,
        CancellationToken cancellationToken)
    {
        Session? session = await FindSessionForConnectionAsync(
            sessionToken,
            cancellationToken);
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        if (RejectSession(session, nameof(OpenConnectionAsync), now))
        {
            return null;
        }

        ExtendSession(session!, now);
        await _dbContext.SaveChangesAsync(cancellationToken);
        IReadOnlyList<FriendPresenceEntry> friends =
            await FindFriendsAsync(session!.UserId, cancellationToken);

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

    private Task<Session?> FindSessionForConnectionAsync(
        string sessionToken,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return Task.FromResult<Session?>(null);
        }

        return SessionsByToken(sessionToken).SingleOrDefaultAsync(cancellationToken);
    }

    private IQueryable<Session> SessionsByToken(string sessionToken)
    {
        string tokenHash = SessionTokenProvider.ComputeHash(sessionToken);
        return _dbContext.Sessions
            .Include(candidate => candidate.User)
            .Where(candidate => candidate.SessionTokenHash == tokenHash);
    }

    private Task<Session?> FindSessionByTokenAsync(
        string sessionToken,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return Task.FromResult<Session?>(null);
        }

        string tokenHash = SessionTokenProvider.ComputeHash(sessionToken);
        return _dbContext.Sessions.SingleOrDefaultAsync(
            candidate => candidate.SessionTokenHash == tokenHash,
            cancellationToken);
    }

    private bool RejectSession(Session? session, string operation, DateTime now)
    {
        string? reason = GetRejectionReason(session, now);
        if (reason is null)
        {
            return false;
        }
        DateTime? expiration = session is null ? null
            : DateTime.SpecifyKind(session.ExpiresAt, DateTimeKind.Utc);
        _logger.LogWarning("Session access rejected. Operation: {Operation}. Reason: {Reason} "
            + "SessionId: {SessionId}; UserId: {UserId}; ExpiresAtUtc: {ExpiresAtUtc:O}.",
            operation, reason, session?.SessionId, session?.UserId, expiration);
        return true;
    }

    private string? GetRejectionReason(Session? session, DateTime now)
    {
        if (session is null)
        {
            return "The credential does not match a stored session.";
        }
        if (session.State == DatabaseValues.SessionStates.Revoked)
        {
            return "The session was revoked.";
        }
        if (session.State == DatabaseValues.SessionStates.Expired)
        {
            return "The session is marked as expired.";
        }
        if (session.State != DatabaseValues.SessionStates.Active)
        {
            return "The session has an unsupported state.";
        }
        if (session.User.State != DatabaseValues.AccountStates.Active)
        {
            return "The account is inactive.";
        }
        if (session.ExpiresAt <= now && !_connectionRegistry.IsSessionConnected(session.SessionId))
        {
            return "The session expired and has no active presence connection.";
        }
        return null;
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
