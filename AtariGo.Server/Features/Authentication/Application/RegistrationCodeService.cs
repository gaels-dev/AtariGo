using AtariGo.Contracts.Validation;
using AtariGo.Server.Features.Authentication.Application.Email;
using AtariGo.Server.Infrastructure.Email;
using AtariGo.Server.Infrastructure.Security;

namespace AtariGo.Server.Features.Authentication.Application;

public sealed class RegistrationCodeService
{
    private const string Purpose = "Registration";
    private readonly EmailDeliveryService _email;
    private readonly AuthenticationCodeProtector _protector;
    private readonly TimeProvider _timeProvider;

    public RegistrationCodeService(EmailDeliveryService email,
        AuthenticationCodeProtector protector,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(protector);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _email = email;
        _protector = protector;
        _timeProvider = timeProvider;
    }

    public bool IsConfigured => _email.IsConfigured && _protector.IsConfigured;

    public (PendingRegistration Pending, EmailMessage Message) Prepare(PendingRegistration pending)
    {
        ArgumentNullException.ThrowIfNull(pending.Account);
        string code = AuthenticationCodeProtector.CreateCode();
        var scope = new AuthenticationCodeScope(Purpose, pending.TokenHash);
        PendingRegistration renewed = pending with
        {
            CodeHash = _protector.Protect(scope, code),
            ExpiresAt = _timeProvider.GetUtcNow().UtcDateTime.Add(VerificationCodeRules.Lifetime),
            Status = RegistrationStatus.DeliveryFailed
        };
        EmailMessage message = AuthenticationEmailContent.Registration.CreateMessage(
            pending.Account.Email, code, pending.CultureName);
        return (renewed, message);
    }

    public bool Matches(PendingRegistration pending, string code)
    {
        var scope = new AuthenticationCodeScope(Purpose, pending.TokenHash);
        return _protector.Matches(scope, code, pending.CodeHash);
    }

    public Task<bool> SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        return _email.TrySendAsync(message, cancellationToken);
    }
}
