namespace AtariGo.Server.Features.Moderation.Application.Reports;

public sealed record SubmitReportCommand(
    long GameId, ReportSubmissionCategory Category, string? Description);
