using AtariGo.Client.Services.Games;
using AtariGo.Client.Services.Reports;

namespace AtariGo.Client.Models;

public sealed record GameBoardViewModelContext(
    IGameplaySession? Session,
    bool IsGuest,
    string PlayerName)
{
    public IReportClient? ReportClient { get; init; }
}
