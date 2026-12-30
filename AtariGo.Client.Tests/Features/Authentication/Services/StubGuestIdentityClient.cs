using AtariGo.Client.Features.Matchmaking.Services;

namespace AtariGo.Client.Tests.Features.Authentication.Services;

public sealed class StubGuestIdentityClient : IGuestIdentityClient
{
    public Task<string> Response { get; set; } = Task.FromResult("guest-credential");

    public Task RevocationResponse { get; init; } = Task.CompletedTask;

    public CancellationToken RequestToken { get; private set; }

    public string? DisplayName { get; private set; }

    public string? RevokedCredential { get; private set; }

    public int Calls { get; private set; }

    public int RevocationCalls { get; private set; }

    public Task<string> CreateAsync(string displayName, CancellationToken cancellationToken)
    {
        RequestToken = cancellationToken;
        DisplayName = displayName;
        Calls++;
        return Response;
    }

    public Task RevokeAsync(string guestCredential, CancellationToken cancellationToken)
    {
        RevocationCalls++;
        RevokedCredential = guestCredential;
        return RevocationResponse;
    }
}