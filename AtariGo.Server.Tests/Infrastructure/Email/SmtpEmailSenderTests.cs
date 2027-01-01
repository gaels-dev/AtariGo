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

    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect)]
    [DataRow(587, SecureSocketOptions.StartTls)]
    public async Task SendAsync_GenericMessage_PreservesExpectedHostAsync(int port,
        SecureSocketOptions security)
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);

        Assert.AreEqual(options.Host, client.Host);
        message.Body.ReplaceLineEndings("\n");
        client.Body.ReplaceLineEndings("\n");
    }

    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect)]
    [DataRow(587, SecureSocketOptions.StartTls)]
    public async Task SendAsync_GenericMessage_PreservesExpectedPortAsync(int port,
        SecureSocketOptions security)
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);

        Assert.AreEqual(port, client.Port);
        message.Body.ReplaceLineEndings("\n");
        client.Body.ReplaceLineEndings("\n");
    }

    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect)]
    [DataRow(587, SecureSocketOptions.StartTls)]
    public async Task SendAsync_GenericMessage_PreservesExpectedSecurityAsync(int port,
        SecureSocketOptions security)
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);

        Assert.AreEqual(security, client.Security);
        message.Body.ReplaceLineEndings("\n");
        client.Body.ReplaceLineEndings("\n");
    }

    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect)]
    [DataRow(587, SecureSocketOptions.StartTls)]
    public async Task SendAsync_GenericMessage_PreservesExpectedUserNameAsync(int port,
        SecureSocketOptions security)
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);

        Assert.AreEqual(options.UserName, client.UserName);
        message.Body.ReplaceLineEndings("\n");
        client.Body.ReplaceLineEndings("\n");
    }

    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect)]
    [DataRow(587, SecureSocketOptions.StartTls)]
    public async Task SendAsync_GenericMessage_PreservesExpectedSenderAsync(int port,
        SecureSocketOptions security)
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);

        Assert.AreEqual(options.Sender, client.Sender);
        message.Body.ReplaceLineEndings("\n");
        client.Body.ReplaceLineEndings("\n");
    }

    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect)]
    [DataRow(587, SecureSocketOptions.StartTls)]
    public async Task SendAsync_GenericMessage_PreservesExpectedRecipientAsync(int port,
        SecureSocketOptions security)
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);

        Assert.AreEqual(message.Recipient, client.Recipient);
        message.Body.ReplaceLineEndings("\n");
        client.Body.ReplaceLineEndings("\n");
    }

    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect)]
    [DataRow(587, SecureSocketOptions.StartTls)]
    public async Task SendAsync_GenericMessage_PreservesExpectedSubjectAsync(int port,
        SecureSocketOptions security)
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);

        Assert.AreEqual(message.Subject, client.Subject);
        message.Body.ReplaceLineEndings("\n");
        client.Body.ReplaceLineEndings("\n");
    }

    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect)]
    [DataRow(587, SecureSocketOptions.StartTls)]
    public async Task SendAsync_GenericMessage_PreservesExpectedReplaceLineEndingsAsync(
        int port, SecureSocketOptions security)
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);

        Assert.AreEqual(message.Body.ReplaceLineEndings("\n"),
            client.Body.ReplaceLineEndings("\n"));
    }

    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect)]
    [DataRow(587, SecureSocketOptions.StartTls)]
    public async Task SendAsync_GenericMessage_PreservesExpectedConnectTokenAsync(
        int port, SecureSocketOptions security)
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);
        message.Body.ReplaceLineEndings("\n");
        client.Body.ReplaceLineEndings("\n");

        Assert.AreEqual(cancellation.Token, client.ConnectToken);
    }

    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect)]
    [DataRow(587, SecureSocketOptions.StartTls)]
    public async Task SendAsync_GenericMessage_PreservesExpectedAuthenticationTokenAsync(
        int port, SecureSocketOptions security)
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);
        message.Body.ReplaceLineEndings("\n");
        client.Body.ReplaceLineEndings("\n");

        Assert.AreEqual(cancellation.Token, client.AuthenticationToken);
    }

    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect)]
    [DataRow(587, SecureSocketOptions.StartTls)]
    public async Task SendAsync_GenericMessage_PreservesExpectedSendTokenAsync(int port,
        SecureSocketOptions security)
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);
        message.Body.ReplaceLineEndings("\n");
        client.Body.ReplaceLineEndings("\n");

        Assert.AreEqual(cancellation.Token, client.SendToken);
    }

    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect)]
    [DataRow(587, SecureSocketOptions.StartTls)]
    public async Task SendAsync_GenericMessage_ConfirmsIsDisconnectedAsync(int port,
        SecureSocketOptions security)
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);
        message.Body.ReplaceLineEndings("\n");
        client.Body.ReplaceLineEndings("\n");

        Assert.IsTrue(client.IsDisconnected);
    }

    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect)]
    [DataRow(587, SecureSocketOptions.StartTls)]
    public async Task SendAsync_GenericMessage_ConfirmsIsDisposedAsync(int port,
        SecureSocketOptions security)
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);
        message.Body.ReplaceLineEndings("\n");
        client.Body.ReplaceLineEndings("\n");

        Assert.IsTrue(client.IsDisposed);
    }

    [TestMethod]
    public async Task SendAsync_FailedSend_ThrowsIOExceptionAsync()
    {
        using var client = new RecordingSmtpClient
        {
            ShouldFailSend = true
        };
        var sender = new SmtpEmailSender(Options.Create(CreateOptions(465)),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Body = "Private code"
        };

        await Assert.ThrowsAsync<IOException>(() => sender.SendAsync(message,
            CancellationToken.None));
    }

    [TestMethod]
    public async Task SendAsync_FailedSend_RejectsIsDisconnectedAsync()
    {
        using var client = new RecordingSmtpClient
        {
            ShouldFailSend = true
        };
        var sender = new SmtpEmailSender(Options.Create(CreateOptions(465)),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Body = "Private code"
        };
        await TestExceptionCapture.CaptureAsync<IOException>(() => sender.SendAsync(
            message, CancellationToken.None));

        Assert.IsFalse(client.IsDisconnected);
    }

    [TestMethod]
    public async Task SendAsync_FailedSend_ConfirmsIsDisposedAsync()
    {
        using var client = new RecordingSmtpClient
        {
            ShouldFailSend = true
        };
        var sender = new SmtpEmailSender(Options.Create(CreateOptions(465)),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Body = "Private code"
        };
        await TestExceptionCapture.CaptureAsync<IOException>(() => sender.SendAsync(
            message, CancellationToken.None));

        Assert.IsTrue(client.IsDisposed);
    }

    [TestMethod]
    public async Task SendAsync_CancelledRequest_ThrowsOperationCanceledExceptionAsync()
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var sender = new SmtpEmailSender(Options.Create(CreateOptions(465)),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test"
        };

        await Assert.ThrowsAsync<OperationCanceledException>(() => sender.SendAsync(
            message, cancellation.Token));
    }

    [TestMethod]
    public async Task SendAsync_CancelledRequest_LeavesSubjectEmptyAsync()
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var sender = new SmtpEmailSender(Options.Create(CreateOptions(465)),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test"
        };
        await TestExceptionCapture.CaptureAsync<OperationCanceledException>(
            () => sender.SendAsync(message, cancellation.Token));

        Assert.AreEqual(string.Empty, client.Subject);
    }

    [TestMethod]
    public async Task SendAsync_CancelledRequest_ConfirmsIsDisposedAsync()
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var sender = new SmtpEmailSender(Options.Create(CreateOptions(465)),
            NullLogger<SmtpEmailSender>.Instance, () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test"
        };
        await TestExceptionCapture.CaptureAsync<OperationCanceledException>(
            () => sender.SendAsync(message, cancellation.Token));

        Assert.IsTrue(client.IsDisposed);
    }

    [TestMethod]
    public void IsConfigured_DefaultDependencyInjection_ResolvesConfiguredSenderWithoutFactory()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Options.Create(CreateOptions(465)));
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        using ServiceProvider provider = services.BuildServiceProvider();
        IEmailSender sender = provider.GetRequiredService<IEmailSender>();
        Assert.IsTrue(sender.IsConfigured);
    }

    private static SmtpOptions CreateOptions(int port)
    {
        return new SmtpOptions
        {
            Host = "smtp.example.test",
            Port = port,
            Sender = "sender@example.test",
            UserName = "smtp-user",
            Password = "Test application password"
        };
    }
}
