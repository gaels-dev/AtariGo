using AtariGo.Client.Shared.Models;

namespace AtariGo.Client.Features.Moderation.Models;

public sealed record PlayerReportResult
{
    public PlayerReportStatus Status { get; init; }

    public ClientFailureReason Failure { get; init; }
}
