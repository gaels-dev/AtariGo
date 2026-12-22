using AtariGo.Client.Features.Moderation.Models;

namespace AtariGo.Client.Features.Moderation.Services;

public interface IReportClient
{
    Task<PlayerReportResult> SubmitReportAsync(
        PlayerReportDraft draft, CancellationToken cancellationToken);
}
