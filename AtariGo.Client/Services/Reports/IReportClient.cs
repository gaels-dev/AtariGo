using AtariGo.Client.Models;

namespace AtariGo.Client.Services.Reports;

public interface IReportClient
{
    Task<PlayerReportResult> SubmitReportAsync(
        PlayerReportDraft draft, CancellationToken cancellationToken);
}
