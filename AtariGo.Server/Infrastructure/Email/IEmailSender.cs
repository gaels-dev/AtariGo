namespace AtariGo.Server.Infrastructure.Email;

public interface IEmailSender
{
    bool IsConfigured
    {
        get;
    }

    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
