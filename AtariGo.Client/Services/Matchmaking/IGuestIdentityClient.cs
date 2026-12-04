
namespace AtariGo.Client.Services.Matchmaking;

public interface IGuestIdentityClient
{
    Task<string> CreateAsync(
        string displayName,
        CancellationToken cancellationToken);

    Task RevokeAsync(
        string guestCredential,
        CancellationToken cancellationToken);
}
