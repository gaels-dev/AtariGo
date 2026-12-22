namespace AtariGo.Client.Features.Moderation.Models;

public sealed record PlayerReportDraft(
    long GameId, PlayerReportCategory Category, string? Description);
