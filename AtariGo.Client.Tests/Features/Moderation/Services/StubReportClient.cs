using AtariGo.Client.Features.Moderation.Models;
using AtariGo.Client.Features.Moderation.Services;

namespace AtariGo.Client.Tests.Features.Moderation.Services;

internal sealed class StubReportClient : IReportClient
{
    public PlayerReportStatus ResponseStatus { get; set; } = PlayerReportStatus.Accepted;

    public PlayerReportDraft? ReceivedDraft
    {
        get; private set;
    }

    public int Calls
    {
        get; private set;
    }

    public Task<PlayerReportResult> SubmitReportAsync(PlayerReportDraft draft,
        CancellationToken cancellationToken)
    {
        Calls++;
        ReceivedDraft = draft;
        return Task.FromResult(new PlayerReportResult { Status = ResponseStatus });
    }
}
