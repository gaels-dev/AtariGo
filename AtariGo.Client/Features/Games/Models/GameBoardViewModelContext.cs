using AtariGo.Client.Features.Games.Services;
using AtariGo.Client.Features.Moderation.Services;

namespace AtariGo.Client.Features.Games.Models;

public sealed record GameBoardViewModelContext(
    IGameplaySession? Session,
    bool IsGuest,
    string PlayerName)
{
    public IReportClient? ReportClient { get; init; }
}
