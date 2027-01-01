using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using MailKit.Security;

using AtariGo.Server.Infrastructure.Email;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Infrastructure.Email;

[TestClass]
[TestCategory("Unit")]
public sealed class SmtpEmailSenderTests
{
    private const int StartTlsPort = 587;

    [TestMethod]
    [DataRow(SmtpOptions.ImplicitTlsPort, SecureSocketOptions.SslOnConnect)]
    [DataRow(StartTlsPort, SecureSocketOptions.StartTls)]
    public async Task SendAsync_ConfiguredPort_SelectsTlsModeAsync(int port,
        SecureSocketOptions expected)
    {
        using var client = new RecordingSmtpClient();
        SmtpEmailSender sender = CreateSender(client, port);

        await sender.SendAsync(CreateMessage(), CancellationToken.None);

        Assert.AreEqual(expected, client.Security);
    }

    [TestMethod]
    public async Task SendAsync_ConfiguredAccount_ForwardsUserNameAsync()
    {
        using var client = new RecordingSmtpClient();
        SmtpOptions options = CreateOptions();
        var sender = new SmtpEmailSender(Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance, () => client);

        await sender.SendAsync(CreateMessage(), CancellationToken.None);

        Assert.AreEqual(options.UserName, client.UserName);
    }

    [TestMethod]
    public async Task SendAsync_Message_ForwardsRecipientAsync()
    {
        using var client = new RecordingSmtpClient();
        SmtpEmailSender sender = CreateSender(client);
        EmailMessage message = CreateMessage();

        await sender.SendAsync(message, CancellationToken.None);

        Assert.AreEqual(message.Recipient, client.Recipient);
    }

    [TestMethod]
    public async Task SendAsync_Message_PreservesBodyAsync()
    {
        using var client = new RecordingSmtpClient();
        SmtpEmailSender sender = CreateSender(client);
        EmailMessage message = CreateMessage();

        await sender.SendAsync(message, CancellationToken.None);

        Assert.AreEqual(message.Body.ReplaceLineEndings("\n"),
            client.Body.ReplaceLineEndings("\n"));
    }

    [TestMethod]
    public async Task SendAsync_Success_DisconnectsClientAsync()
    {
        using var client = new RecordingSmtpClient();
        SmtpEmailSender sender = CreateSender(client);

        await sender.SendAsync(CreateMessage(), CancellationToken.None);

        Assert.IsTrue(client.IsDisconnected);
    }

    [TestMethod]
    public async Task SendAsync_DeliveryFailure_PropagatesExceptionAsync()
    {
        using var client = new RecordingSmtpClient { ShouldFailSend = true };
        SmtpEmailSender sender = CreateSender(client);

        await Assert.ThrowsAsync<IOException>(() => sender.SendAsync(CreateMessage(),
            CancellationToken.None));
    }

    [TestMethod]
    public async Task SendAsync_DeliveryFailure_DisposesClientAsync()
    {
        using var client = new RecordingSmtpClient { ShouldFailSend = true };
        SmtpEmailSender sender = CreateSender(client);

        await TestExceptionCapture.CaptureAsync<IOException>(() => sender.SendAsync(CreateMessage(),
            CancellationToken.None));

        Assert.IsTrue(client.IsDisposed);
    }

    [TestMethod]
    public async Task SendAsync_CancelledRequest_PropagatesCancellationAsync()
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        SmtpEmailSender sender = CreateSender(client);

        await Assert.ThrowsAsync<OperationCanceledException>(() => sender.SendAsync(CreateMessage(),
            cancellation.Token));
    }

    [TestMethod]
    public void IsConfigured_DependencyInjection_ResolvesConfiguredSender()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Options.Create(CreateOptions()));
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        using ServiceProvider provider = services.BuildServiceProvider();

        IEmailSender sender = provider.GetRequiredService<IEmailSender>();

        Assert.IsTrue(sender.IsConfigured);
    }

    private static SmtpEmailSender CreateSender(RecordingSmtpClient client,
        int port = SmtpOptions.ImplicitTlsPort)
    {
        return new SmtpEmailSender(Options.Create(CreateOptions(port)),
            NullLogger<SmtpEmailSender>.Instance, () => client);
    }

    private static EmailMessage CreateMessage()
    {
        return new EmailMessage
        {
            Recipient = "player@example.test", Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 012345"
        };
    }

    private static SmtpOptions CreateOptions(int port = SmtpOptions.ImplicitTlsPort)
    {
        return new SmtpOptions
        {
            Host = "smtp.example.test", Port = port, Sender = "sender@example.test",
            UserName = "smtp-user", Password = "Test application password"
        };
    }
}
