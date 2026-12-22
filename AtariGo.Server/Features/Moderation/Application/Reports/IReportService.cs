using AtariGo.Server.Features.Sessions.Application;

namespace AtariGo.Server.Features.Moderation.Application.Reports;

public interface IReportService
{
    Task<ReportSubmissionResult> SubmitReportAsync(
        SessionIdentity identity,
        SubmitReportCommand command,
        CancellationToken cancellationToken);
}
