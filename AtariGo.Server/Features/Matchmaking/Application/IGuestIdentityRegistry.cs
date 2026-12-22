namespace AtariGo.Server.Features.Matchmaking.Application;

public interface IGuestIdentityRegistry
{
    IssuedGuestIdentity Create(string displayName);

    GuestIdentity? Find(string credential);

    Task<bool> RevokeAsync(string credential);
}
