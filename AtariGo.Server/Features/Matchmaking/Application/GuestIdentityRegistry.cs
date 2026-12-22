using System.Security.Cryptography;
using System.Text;

using AtariGo.Contracts.Validation;
using AtariGo.Server.Features.Games.Application.Sessions;

namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed class GuestIdentityRegistry : IGuestIdentityRegistry
{
    private const int CredentialByteLength = 32;
    private static readonly TimeSpan identityLifetime = TimeSpan.FromHours(1);

    private readonly object _sync = new object();
    private readonly Dictionary<string, GuestIdentity> _identities =
        new Dictionary<string, GuestIdentity>(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;
    private readonly IGameSessionRegistry _games;
    private readonly ILogger<GuestIdentityRegistry> _logger;

    public GuestIdentityRegistry(TimeProvider timeProvider, IGameSessionRegistry games,
        ILogger<GuestIdentityRegistry> logger)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(games);
        ArgumentNullException.ThrowIfNull(logger);
        _timeProvider = timeProvider;
        _games = games;
        _logger = logger;
    }

    public IssuedGuestIdentity Create(string displayName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        if (displayName.Length > UserNameRules.MaximumGuestDisplayNameLength)
        {
            throw new ArgumentOutOfRangeException(nameof(displayName));
        }

        GuestIdentity identity = new GuestIdentity(
            Guid.NewGuid(),
            displayName,
            _timeProvider.GetUtcNow().Add(identityLifetime));
        string credential = CreateCredential(identity);
        return new IssuedGuestIdentity(credential, identity);
    }

    public GuestIdentity? Find(string credential)
    {
        if (string.IsNullOrWhiteSpace(credential))
        {
            ReportRejection(null, "The guest credential is empty.");
            return null;
        }

        string credentialHash = Hash(credential);
        GuestIdentity? identity;
        string reason;
        lock (_sync)
        {
            if (!_identities.TryGetValue(credentialHash, out identity))
            {
                reason = "The credential does not match a stored guest identity.";
            }
            else if (identity.ExpiresAt <= _timeProvider.GetUtcNow())
            {
                _identities.Remove(credentialHash);
                reason = "The guest identity expired.";
            }
            else
            {
                GuestIdentity renewedIdentity = identity with
                {
                    ExpiresAt = _timeProvider.GetUtcNow().Add(identityLifetime)
                };
                _identities[credentialHash] = renewedIdentity;
                return renewedIdentity;
            }
        }
        ReportRejection(identity, reason);
        return null;
    }

    public async Task<bool> RevokeAsync(string credential)
    {
        if (string.IsNullOrWhiteSpace(credential))
        {
            return false;
        }

        GuestIdentity? identity;
        lock (_sync)
        {
            _identities.Remove(Hash(credential), out identity);
        }
        if (identity is null)
        {
            return false;
        }
        _logger.LogInformation("Guest identity revoked. Operation: {Operation}. "
            + "GuestId: {GuestId}.", nameof(RevokeAsync), identity.GuestId);
        await _games.DisconnectGuestAsync(identity.GuestId);
        return true;
    }

    private void ReportRejection(GuestIdentity? identity, string reason)
    {
        _logger.LogWarning("Guest access rejected. Operation: {Operation}. Reason: {Reason} "
            + "GuestId: {GuestId}; ExpiresAtUtc: {ExpiresAtUtc:O}.", nameof(Find), reason,
            identity?.GuestId, identity?.ExpiresAt.ToUniversalTime());
    }

    private string CreateCredential(GuestIdentity identity)
    {
        string credential;
        string credentialHash;
        do
        {
            credential = Convert.ToBase64String(
                RandomNumberGenerator.GetBytes(CredentialByteLength));
            credentialHash = Hash(credential);
        }
        while (!TryAddIdentity(credentialHash, identity));

        return credential;
    }

    private bool TryAddIdentity(string credentialHash, GuestIdentity identity)
    {
        lock (_sync)
        {
            RemoveExpiredIdentities(_timeProvider.GetUtcNow());
            if (_identities.ContainsKey(credentialHash))
            {
                return false;
            }

            _identities.Add(credentialHash, identity);
            return true;
        }
    }

    private void RemoveExpiredIdentities(DateTimeOffset currentTime)
    {
        List<string> expiredCredentials = new List<string>();
        foreach (KeyValuePair<string, GuestIdentity> entry in _identities)
        {
            if (entry.Value.ExpiresAt <= currentTime)
            {
                expiredCredentials.Add(entry.Key);
            }
        }

        foreach (string credentialHash in expiredCredentials)
        {
            _identities.Remove(credentialHash);
        }
    }

    private static string Hash(string credential)
    {
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(credential)));
    }
}
