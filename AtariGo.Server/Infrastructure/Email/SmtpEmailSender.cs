using Microsoft.Extensions.Options;

using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

using AtariGo.Contracts.Diagnostics;

namespace AtariGo.Server.Infrastructure.Email;

public sealed class SmtpEmailSender : IEmailSender
{
    private const int MaximumPort = 65535;
    private const int SmtpTimeoutMilliseconds = 8000;
    private readonly SmtpOptions _options;
    private readonly ILogger<SmtpEmailSender> _logger;
    private readonly Func<ISmtpClient> _createClient;

    public SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger)
        : this(options, logger, CreateSmtpClient)
    {
    }

    public SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger,
        Func<ISmtpClient> createClient)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(createClient);
        _options = options.Value;
        _logger = logger;
        _createClient = createClient;
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.Host)
        && MailboxAddress.TryParse(_options.Sender, out _)
        && !string.IsNullOrWhiteSpace(_options.UserName)
        && !string.IsNullOrWhiteSpace(_options.Password)
        && _options.Port is > 0 and <= MaximumPort;

    public async Task SendAsync(EmailMessage message,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        await SendMessageAsync(message, cancellationToken);
    }

    private async Task SendMessageAsync(EmailMessage email,
        CancellationToken cancellationToken)
    {
        using var message = new MimeMessage();
        message.From.Add(new MailboxAddress("Atari Go", _options.Sender));
        message.To.Add(MailboxAddress.Parse(email.Recipient));
        message.Subject = email.Subject;
        message.Body = new TextPart("plain") { Text = email.Body };
        using ISmtpClient client = _createClient();
        SecureSocketOptions security = _options.Port == SmtpOptions.ImplicitTlsPort
            ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        string stage = "Connect to SMTP server";
        try
        {
            await client.ConnectAsync(_options.Host, _options.Port, security, cancellationToken);
            stage = "Authenticate with SMTP server";
            await client.AuthenticateAsync(_options.UserName, _options.Password, cancellationToken);
            stage = "Send SMTP message";
            await client.SendAsync(message, cancellationToken);
            stage = "Disconnect from SMTP server";
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested
            && EmailDeliveryService.IsDeliveryFailure(exception))
        {
            SmtpCommandException? smtpException = exception as SmtpCommandException;
            _logger.LogWarning("Email delivery failed with {ErrorType}. Stage: {Stage}. "
                + "SMTP status: {SmtpStatus}. {ExceptionTrace}", exception.GetType().Name,
                stage, smtpException?.StatusCode,
                DiagnosticLogFormatter.FormatException(exception));
            throw;
        }
    }

    private static ISmtpClient CreateSmtpClient()
    {
        return new SmtpClient { Timeout = SmtpTimeoutMilliseconds };
    }
}
