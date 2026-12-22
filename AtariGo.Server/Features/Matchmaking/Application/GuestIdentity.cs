namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed record GuestIdentity(
    Guid GuestId,
    string DisplayName,
    DateTimeOffset ExpiresAt);
