using AtariGo.Server.Features.Moderation.Application.Reports;
using AtariGo.Server.Features.Sessions.Application;

namespace AtariGo.Server.Tests.Features.Moderation.Transport;

internal sealed class FailingReportService : IReportService
{
    public Exception Failure { get; set; } = new InvalidOperationException();

    public Task<ReportSubmissionResult> SubmitReportAsync(SessionIdentity identity,
        SubmitReportCommand command, CancellationToken cancellationToken)
    {
        return Task.FromException<ReportSubmissionResult>(Failure);
    }
}
