using AtariGo.Client.Services;
using AtariGo.Client.Services.Games;

namespace AtariGo.Client.Models;

public sealed record GameBoardViewModelContext(
    IGameplaySession? Session,
    bool IsGuest,
    string PlayerName)
{
    public IReportClient? ReportClient { get; init; }
}
