namespace AtariGo.Server.Application.Reports;

public sealed record SubmitReportCommand(
    long GameId, ReportSubmissionCategory Category, string? Description);
