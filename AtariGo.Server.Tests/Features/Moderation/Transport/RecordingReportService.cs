using AtariGo.Server.Features.Moderation.Application.Reports;
using AtariGo.Server.Features.Sessions.Application;

namespace AtariGo.Server.Tests.Features.Moderation.Transport;

internal sealed class RecordingReportService : IReportService
{
    public SubmitReportCommand? LastCommand { get; private set; }

    public Task<ReportSubmissionResult> SubmitReportAsync(SessionIdentity identity,
        SubmitReportCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(command);
        LastCommand = command;
        return Task.FromResult(new ReportSubmissionResult(ReportSubmissionStatus.Accepted, 42));
    }
}
