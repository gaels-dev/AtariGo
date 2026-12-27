using AtariGo.Contracts.Validation;
using AtariGo.Server.Infrastructure.Concurrency;
using AtariGo.Server.Infrastructure.Email;
using AtariGo.Server.Infrastructure.Security;

namespace AtariGo.Server.Features.Authentication.Application;

public sealed class RegistrationVerificationService
{
    private const int MaximumAttempts = 3;
    private static readonly TimeSpan pendingLifetime = TimeSpan.FromMinutes(30);
    private readonly IRegistrationService _accounts;
    private readonly PendingRegistrationStore _pending;
    private readonly RegistrationCodeService _registrationCodes;
    private readonly ISessionTokenProvider _tokens;
    private readonly TimeProvider _timeProvider;

    public RegistrationVerificationService(IRegistrationService accounts,
        PendingRegistrationStore pending, RegistrationCodeService registrationCodes,
        ISessionTokenProvider tokens, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(accounts);
        ArgumentNullException.ThrowIfNull(pending);
        ArgumentNullException.ThrowIfNull(registrationCodes);
        ArgumentNullException.ThrowIfNull(tokens);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _accounts = accounts;
        _pending = pending;
        _registrationCodes = registrationCodes;
        _tokens = tokens;
        _timeProvider = timeProvider;
    }

    public async Task<RegistrationVerificationResult> BeginAsync(RegisterAccountCommand command,
        CancellationToken cancellationToken)
    {
        RegistrationPreparation preparation = await _accounts.PrepareAsync(command,
            cancellationToken);
        if (preparation.Status != RegistrationStatus.Prepared)
        {
            return new RegistrationVerificationResult(preparation.Status);
        }
        if (!_registrationCodes.IsConfigured)
        {
            return new RegistrationVerificationResult(RegistrationStatus.Unavailable);
        }
        if (!_pending.TryReserveEmail(preparation.Email))
        {
            return new RegistrationVerificationResult(RegistrationStatus.RateLimited);
        }
        IssuedSessionToken token = _tokens.Create();
        using AsyncOperationLease lease = await _pending.EnterAsync(token.Hash, cancellationToken);
        var pending = new PendingRegistration
        {
            TokenHash = token.Hash,
            Account = preparation,
            CultureName = command.CultureName,
            ValidUntil = _timeProvider.GetUtcNow().UtcDateTime.Add(pendingLifetime)
        };
        if (!_pending.TryAdd(pending))
        {
            return new RegistrationVerificationResult(RegistrationStatus.Unavailable);
        }
        return (await DeliverAsync(pending, cancellationToken)) with { Token = token.Value };
    }

    public async Task<RegistrationVerificationResult> ConfirmAsync(string registrationToken,
        string verificationCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(registrationToken))
        {
            return new RegistrationVerificationResult(RegistrationStatus.InvalidChallenge);
        }
        string hash = _tokens.Hash(registrationToken);
        using AsyncOperationLease lease = await _pending.EnterAsync(hash, cancellationToken);
        PendingRegistration? pending = _pending.Find(hash);
        RegistrationStatus? rejection = GetRejection(pending);
        if (rejection.HasValue)
        {
            return new RegistrationVerificationResult(rejection.Value);
        }
        if (!_registrationCodes.Matches(pending!, verificationCode))
        {
            return RejectCode(pending!);
        }
        RegistrationStatus saved = await _accounts.RegisterAccountAsync(pending!.Account!,
            cancellationToken);
        _pending.Publish(pending with
        {
            Status = saved,
            Account = null,
            CodeHash = string.Empty,
            ValidUntil = _timeProvider.GetUtcNow().UtcDateTime.Add(VerificationCodeRules.Lifetime)
        });
        return new RegistrationVerificationResult(saved);
    }

    public async Task<RegistrationVerificationResult> ResendAsync(string token, string cultureName,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return new RegistrationVerificationResult(RegistrationStatus.InvalidChallenge);
        }
        string hash = _tokens.Hash(token);
        using AsyncOperationLease lease = await _pending.EnterAsync(hash, cancellationToken);
        PendingRegistration? pending = _pending.Find(hash);
        if (pending?.Account is null)
        {
            return new RegistrationVerificationResult(
                pending?.Status ?? RegistrationStatus.InvalidChallenge);
        }
        if (_timeProvider.GetUtcNow().UtcDateTime.Add(VerificationCodeRules.Lifetime)
            > pending.ValidUntil)
        {
            return new RegistrationVerificationResult(RegistrationStatus.InvalidChallenge);
        }
        if (!_pending.TryReserveEmail(pending.Account.Email))
        {
            return new RegistrationVerificationResult(RegistrationStatus.RateLimited);
        }
        return await DeliverAsync(pending with { CultureName = cultureName }, cancellationToken);
    }

    public async Task CancelAsync(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return;
        }
        string hash = _tokens.Hash(token);
        using AsyncOperationLease lease = await _pending.EnterAsync(hash, cancellationToken);
        if (_pending.Find(hash)?.Status != RegistrationStatus.Success)
        {
            _pending.Remove(hash);
        }
    }

    private async Task<RegistrationVerificationResult> DeliverAsync(PendingRegistration pending,
        CancellationToken cancellationToken)
    {
        (PendingRegistration renewed, EmailMessage message) = _registrationCodes.Prepare(pending);
        _pending.Publish(renewed);
        bool sent = await _registrationCodes.SendAsync(message, cancellationToken);
        RegistrationStatus status = RegistrationStatus.DeliveryFailed;
        if (sent)
        {
            status = RegistrationStatus.VerificationRequired;
        }
        _pending.Publish(renewed with { Status = status });
        return new RegistrationVerificationResult(status) { ExpiresAt = renewed.ExpiresAt };
    }

    private RegistrationStatus? GetRejection(PendingRegistration? pending)
    {
        if (pending is null)
        {
            return RegistrationStatus.InvalidChallenge;
        }
        if (pending.Account is null || pending.Status == RegistrationStatus.DeliveryFailed)
        {
            return pending.Status;
        }
        if (pending.ExpiresAt <= _timeProvider.GetUtcNow().UtcDateTime)
        {
            return RegistrationStatus.CodeExpired;
        }
        return null;
    }

    private RegistrationVerificationResult RejectCode(PendingRegistration pending)
    {
        PendingRegistration rejected = pending with { Attempts = pending.Attempts + 1 };
        RegistrationStatus status = RegistrationStatus.InvalidCode;
        if (rejected.Attempts >= MaximumAttempts)
        {
            status = RegistrationStatus.InvalidChallenge;
            rejected = rejected with { Account = null, CodeHash = string.Empty, Status = status };
        }
        _pending.Publish(rejected);
        return new RegistrationVerificationResult(status);
    }
}
