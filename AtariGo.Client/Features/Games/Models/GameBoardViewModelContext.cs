using AtariGo.Client.Features.Games.Services;
using AtariGo.Client.Services.Reports;

namespace AtariGo.Client.Features.Games.Models;

public sealed record GameBoardViewModelContext(
    IGameplaySession? Session,
    bool IsGuest,
    string PlayerName)
{
    public IReportClient? ReportClient { get; init; }
}
