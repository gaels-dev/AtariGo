namespace AtariGo.Server.Features.Moderation.Application.Sanctions;

public sealed record AccountSuspension(string Category, DateTime EndsAtUtc);
