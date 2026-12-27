using Microsoft.EntityFrameworkCore;

using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Features.Authentication.Application.PasswordRecovery;

public sealed class RecoverySessionRevoker
{
    private readonly ISessionConnectionRegistry _sessions;
    private readonly IGameSessionRegistry _games;
    private readonly TimeProvider _timeProvider;

    public RecoverySessionRevoker(ISessionConnectionRegistry sessions, IGameSessionRegistry games,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(sessions);
        ArgumentNullException.ThrowIfNull(games);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _sessions = sessions;
        _games = games;
        _timeProvider = timeProvider;
    }

    public async Task<List<long>> RevokeSessionsAsync(AtariGoDbContext context, int userId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        IQueryable<Session> sessions = context.Sessions.Where(session => session.UserId == userId
            && session.State == DatabaseValues.SessionStates.Active);
        List<long> ids = await sessions.Select(session => session.SessionId)
            .ToListAsync(cancellationToken);
        await sessions.ExecuteUpdateAsync(setters => setters
            .SetProperty(session => session.State, DatabaseValues.SessionStates.Revoked)
            .SetProperty(session => session.LastActivityAt, now), cancellationToken);
        return ids;
    }

    public async Task DisconnectAsync(int userId, IReadOnlyList<long> sessionIds,
        bool passwordChanged = false)
    {
        ArgumentNullException.ThrowIfNull(sessionIds);
        foreach (long sessionId in sessionIds)
        {
            _sessions.DisconnectSession(sessionId, passwordChanged);
        }
        await _games.DisconnectUserAsync(userId);
    }
}
