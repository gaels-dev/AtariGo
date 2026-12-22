namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed record IssuedGuestIdentity(
    string Credential,
    GuestIdentity Identity);
