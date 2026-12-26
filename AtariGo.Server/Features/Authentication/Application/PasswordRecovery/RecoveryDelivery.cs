using AtariGo.Server.Infrastructure.Email;

namespace AtariGo.Server.Features.Authentication.Application.PasswordRecovery;

public sealed class RecoveryDelivery
{
    public long CodeId
    {
        get; init;
    }

    public EmailMessage Message { get; init; } = new EmailMessage();
}
