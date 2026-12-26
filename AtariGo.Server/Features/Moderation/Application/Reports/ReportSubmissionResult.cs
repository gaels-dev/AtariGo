namespace AtariGo.Server.Features.Moderation.Application.Reports;

public sealed record ReportSubmissionResult(ReportSubmissionStatus Status, long ReportId = 0);
