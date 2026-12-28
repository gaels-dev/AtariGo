using System.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using AtariGo.Contracts.Validation;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Features.Moderation.Application.Reports;

public sealed class ReportService : IReportService
{
    private const int WindowDays = 30;
    private const int ReportsPerSanction = 3;
    private const int SanctionDurationHours = 24;

    private readonly AtariGoDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public ReportService(AtariGoDbContext dbContext, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<ReportSubmissionResult> SubmitReportAsync(
        SessionIdentity identity,
        SubmitReportCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(command);
        if (!DescriptionRules.IsValid(command.Description))
        {
            return new ReportSubmissionResult(ReportSubmissionStatus.DescriptionTooLong);
        }
        if (!IsValidCommand(command))
        {
            return new ReportSubmissionResult(ReportSubmissionStatus.InvalidRequest);
        }

        await using IDbContextTransaction transaction = await _dbContext.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        ReportSubmissionResult result = await StoreReportAsync(
            identity, command, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<ReportSubmissionResult> StoreReportAsync(
        SessionIdentity identity, SubmitReportCommand command,
        CancellationToken cancellationToken)
    {
        List<int?> participants = await _dbContext.GamePlayers.AsNoTracking()
            .Where(player => player.GameId == command.GameId)
            .Select(player => player.UserId)
            .ToListAsync(cancellationToken);
        ReportSubmissionStatus? targetFailure = GetTargetFailure(participants, identity.UserId);
        if (targetFailure.HasValue)
        {
            return new ReportSubmissionResult(targetFailure.Value);
        }

        int opponentId = participants.Single(userId => userId != identity.UserId)!.Value;
        Report? previous = await _dbContext.Reports.AsNoTracking()
            .FirstOrDefaultAsync(report => report.ReporterId == identity.UserId
                && report.GameId == command.GameId, cancellationToken);
        if (previous is not null)
        {
            return new ReportSubmissionResult(
                ReportSubmissionStatus.AlreadyReported, previous.ReportId);
        }

        Report report = CreateReport(identity, opponentId, command);
        if (command.Category == ReportSubmissionCategory.Chat
            && await IsChatMutedAsync(opponentId, report.CreatedAt, cancellationToken))
        {
            return new ReportSubmissionResult(ReportSubmissionStatus.ChatMuted);
        }

        List<int> pendingReporterIds = await FindPendingReporterIdsAsync(report,
            cancellationToken);
        _dbContext.Reports.Add(report);
        if (!pendingReporterIds.Contains(identity.UserId)
            && pendingReporterIds.Count + 1 >= ReportsPerSanction)
        {
            Sanction sanction = await CreateSanctionAsync(report, cancellationToken);
            _dbContext.Sanctions.Add(sanction);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return new ReportSubmissionResult(ReportSubmissionStatus.Accepted, report.ReportId);
    }

    private static bool IsValidCommand(SubmitReportCommand command)
    {
        bool validCategory = command.Category is ReportSubmissionCategory.Chat
            or ReportSubmissionCategory.Inactivity
            or ReportSubmissionCategory.Manipulation;
        return command.GameId > 0 && validCategory;
    }

    private static ReportSubmissionStatus? GetTargetFailure(
        List<int?> participants, int reporterId)
    {
        if (!participants.Contains(reporterId))
        {
            return ReportSubmissionStatus.NotParticipant;
        }
        if (participants.Count != 2)
        {
            return ReportSubmissionStatus.InvalidRequest;
        }
        return participants.Any(userId => !userId.HasValue)
            ? ReportSubmissionStatus.OpponentIsGuest : null;
    }

    private Task<bool> IsChatMutedAsync(int opponentId, DateTime now,
        CancellationToken cancellationToken)
    {
        return _dbContext.Sanctions.AsNoTracking().AnyAsync(sanction =>
            sanction.UserId == opponentId
            && sanction.SanctionType == DatabaseValues.SanctionTypes.ChatMute
            && sanction.RevokedAt == null && sanction.StartedAt <= now
            && sanction.EndsAt > now, cancellationToken);
    }

    private async Task<List<int>> FindPendingReporterIdsAsync(Report current,
        CancellationToken cancellationToken)
    {
        long lastTriggeringReportId = await _dbContext.Sanctions.AsNoTracking()
            .Where(sanction => sanction.UserId == current.ReportedUserId
                && sanction.TriggeringReport.Category == current.Category)
            .MaxAsync(sanction => (long?)sanction.TriggeringReportId, cancellationToken) ?? 0;
        DateTime windowStart = current.CreatedAt.AddDays(-WindowDays);
        return await _dbContext.Reports.AsNoTracking()
            .Where(report => report.ReportedUserId == current.ReportedUserId
                && report.Category == current.Category && report.ReportId > lastTriggeringReportId
                && report.CreatedAt >= windowStart
                && report.CreatedAt <= current.CreatedAt)
            .Select(report => report.ReporterId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    private Report CreateReport(SessionIdentity identity, int opponentId,
        SubmitReportCommand command)
    {
        return new Report
        {
            ReporterId = identity.UserId,
            ReportedUserId = opponentId,
            GameId = command.GameId,
            Category = MapCategory(command.Category),
            Description = string.IsNullOrWhiteSpace(command.Description)
                ? null : command.Description.Trim(),
            CreatedAt = DateTime.UnixEpoch.AddSeconds(
                _timeProvider.GetUtcNow().ToUnixTimeSeconds())
        };
    }

    private static string MapCategory(ReportSubmissionCategory category)
    {
        return category switch
        {
            ReportSubmissionCategory.Chat => DatabaseValues.ReportCategories.Chat,
            ReportSubmissionCategory.Inactivity => DatabaseValues.ReportCategories.Inactivity,
            ReportSubmissionCategory.Manipulation => DatabaseValues.ReportCategories.Manipulation,
            _ => throw new ArgumentOutOfRangeException(nameof(category))
        };
    }

    private async Task<Sanction> CreateSanctionAsync(Report report,
        CancellationToken cancellationToken)
    {
        DateTime now = report.CreatedAt;
        string type = DatabaseValues.SanctionTypes.TemporarySuspension;
        if (report.Category == DatabaseValues.ReportCategories.Chat)
        {
            type = DatabaseValues.SanctionTypes.ChatMute;
        }
        DateTime proposedEnd = now.AddHours(SanctionDurationHours);
        DateTime? activeEnd = await _dbContext.Sanctions.AsNoTracking()
            .Where(sanction => sanction.UserId == report.ReportedUserId
                && sanction.SanctionType == type && sanction.RevokedAt == null
                && sanction.StartedAt <= now && sanction.EndsAt > now)
            .MaxAsync(sanction => (DateTime?)sanction.EndsAt, cancellationToken);
        DateTime endsAt = proposedEnd;
        if (activeEnd.HasValue && activeEnd.Value > proposedEnd)
        {
            endsAt = activeEnd.Value;
        }
        return new Sanction
        {
            UserId = report.ReportedUserId,
            TriggeringReport = report,
            SanctionType = type,
            Threshold = ReportsPerSanction,
            StartedAt = now,
            EndsAt = endsAt
        };
    }
}
