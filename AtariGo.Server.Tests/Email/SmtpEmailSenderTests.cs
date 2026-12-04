using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MailKit.Security;
using AtariGo.Server.Application.Email;

namespace AtariGo.Server.Tests.Email;
[TestClass]
[TestCategory("Unit")]
public sealed class SmtpEmailSenderTests
{
    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect, "MatchesClientHost")]
    [DataRow(587, SecureSocketOptions.StartTls, "MatchesClientHost")]
    [DataRow(465, SecureSocketOptions.SslOnConnect, "MatchesClientPort")]
    [DataRow(587, SecureSocketOptions.StartTls, "MatchesClientPort")]
    [DataRow(465, SecureSocketOptions.SslOnConnect, "MatchesClientSecurity")]
    [DataRow(587, SecureSocketOptions.StartTls, "MatchesClientSecurity")]
    [DataRow(465, SecureSocketOptions.SslOnConnect, "MatchesClientUserName")]
    [DataRow(587, SecureSocketOptions.StartTls, "MatchesClientUserName")]
    [DataRow(465, SecureSocketOptions.SslOnConnect, "MatchesClientSender")]
    [DataRow(587, SecureSocketOptions.StartTls, "MatchesClientSender")]
    [DataRow(465, SecureSocketOptions.SslOnConnect, "MatchesClientRecipient")]
    [DataRow(587, SecureSocketOptions.StartTls, "MatchesClientRecipient")]
    [DataRow(465, SecureSocketOptions.SslOnConnect, "MatchesClientSubject")]
    [DataRow(587, SecureSocketOptions.StartTls, "MatchesClientSubject")]
    [DataRow(465, SecureSocketOptions.SslOnConnect, "MatchesClientBodyReplaceLineEndingsN")]
    [DataRow(587, SecureSocketOptions.StartTls, "MatchesClientBodyReplaceLineEndingsN")]
    [DataRow(465, SecureSocketOptions.SslOnConnect, "MatchesClientConnectToken")]
    [DataRow(587, SecureSocketOptions.StartTls, "MatchesClientConnectToken")]
    [DataRow(465, SecureSocketOptions.SslOnConnect, "MatchesClientAuthenticationToken")]
    [DataRow(587, SecureSocketOptions.StartTls, "MatchesClientAuthenticationToken")]
    [DataRow(465, SecureSocketOptions.SslOnConnect, "MatchesClientSendToken")]
    [DataRow(587, SecureSocketOptions.StartTls, "MatchesClientSendToken")]
    public async Task SendAsync_GenericMessage_MatchesExpectedValuesAsync(
        int port,
        SecureSocketOptions security,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(
            Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance,
            () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);
        observations["MatchesClientHost"] = ((object? )(options.Host), (object? )(client.Host));
        observations["MatchesClientPort"] = ((object? )(port), (object? )(client.Port));
        observations["MatchesClientSecurity"] = ((object? )(security), (object? )(client.Security));
        observations["MatchesClientUserName"] = (
            (object? )(options.UserName),
            (object? )(client.UserName));
        observations["MatchesClientSender"] = (
            (object? )(options.Sender),
            (object? )(client.Sender));
        observations["MatchesClientRecipient"] = (
            (object? )(message.Recipient),
            (object? )(client.Recipient));
        observations["MatchesClientSubject"] = (
            (object? )(message.Subject),
            (object? )(client.Subject));
        observations["MatchesClientBodyReplaceLineEndingsN"] = (
            (object? )(message.Body.ReplaceLineEndings("\n")),
            (object? )(client.Body.ReplaceLineEndings("\n")));
        observations["MatchesClientConnectToken"] = (
            (object? )(cancellation.Token),
            (object? )(client.ConnectToken));
        observations["MatchesClientAuthenticationToken"] = (
            (object? )(cancellation.Token),
            (object? )(client.AuthenticationToken));
        observations["MatchesClientSendToken"] = (
            (object? )(cancellation.Token),
            (object? )(client.SendToken));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(465, SecureSocketOptions.SslOnConnect, "AcceptsClientIsDisconnected")]
    [DataRow(587, SecureSocketOptions.StartTls, "AcceptsClientIsDisconnected")]
    [DataRow(465, SecureSocketOptions.SslOnConnect, "AcceptsClientIsDisposed")]
    [DataRow(587, SecureSocketOptions.StartTls, "AcceptsClientIsDisposed")]
    public async Task SendAsync_GenericMessage_AcceptsExpectedConditionsAsync(
        int port,
        SecureSocketOptions security,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        SmtpOptions options = CreateOptions(port);
        var sender = new SmtpEmailSender(
            Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance,
            () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Subject = "Custom subject ä",
            Body = "Custom message unrelated to password recovery.\nCódigo: 01234567"
        };
        await sender.SendAsync(message, cancellation.Token);
        {
            _ = message.Body.ReplaceLineEndings("\n");
            _ = client.Body.ReplaceLineEndings("\n");
        }

        observations["AcceptsClientIsDisconnected"] = client.IsDisconnected;
        observations["AcceptsClientIsDisposed"] = client.IsDisposed;
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task SendAsync_FailedSend_ThrowsAsyncSendAsyncMessageCancellationTokenNoneAsync()
    {
        using var client = new RecordingSmtpClient
        {
            ShouldFailSend = true
        };
        var sender = new SmtpEmailSender(
            Options.Create(CreateOptions(465)),
            NullLogger<SmtpEmailSender>.Instance,
            () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Body = "Private code"
        };
        await Assert.ThrowsAsync<IOException>(
            () => sender.SendAsync(message, CancellationToken.None));
    }


    [TestMethod]
    public async Task SendAsync_FailedSend_RejectsClientIsDisconnectedAsync()
    {
        using var client = new RecordingSmtpClient
        {
            ShouldFailSend = true
        };
        var sender = new SmtpEmailSender(
            Options.Create(CreateOptions(465)),
            NullLogger<SmtpEmailSender>.Instance,
            () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Body = "Private code"
        };
        await ExceptionRecorder.RecordAsync<IOException>(
            () => sender.SendAsync(message, CancellationToken.None));
        Assert.IsFalse(client.IsDisconnected);
    }


    [TestMethod]
    public async Task SendAsync_FailedSend_AcceptsClientIsDisposedAsync()
    {
        using var client = new RecordingSmtpClient
        {
            ShouldFailSend = true
        };
        var sender = new SmtpEmailSender(
            Options.Create(CreateOptions(465)),
            NullLogger<SmtpEmailSender>.Instance,
            () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test",
            Body = "Private code"
        };
        await ExceptionRecorder.RecordAsync<IOException>(
            () => sender.SendAsync(message, CancellationToken.None));
        Assert.IsTrue(client.IsDisposed);
    }


    [TestMethod]
    public async Task SendAsync_CancelledRequest_ThrowsAsyncSendAsyncMessageCancellationTokenAsync()
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var sender = new SmtpEmailSender(
            Options.Create(CreateOptions(465)),
            NullLogger<SmtpEmailSender>.Instance,
            () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test"
        };
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => sender.SendAsync(message, cancellation.Token));
    }


    [TestMethod]
    public async Task SendAsync_CancelledRequest_MatchesClientSubjectAsync()
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var sender = new SmtpEmailSender(
            Options.Create(CreateOptions(465)),
            NullLogger<SmtpEmailSender>.Instance,
            () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test"
        };
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => sender.SendAsync(message, cancellation.Token));
        Assert.AreEqual(string.Empty, client.Subject);
    }


    [TestMethod]
    public async Task SendAsync_CancelledRequest_AcceptsClientIsDisposedAsync()
    {
        using var client = new RecordingSmtpClient();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var sender = new SmtpEmailSender(
            Options.Create(CreateOptions(465)),
            NullLogger<SmtpEmailSender>.Instance,
            () => client);
        var message = new EmailMessage
        {
            Recipient = "player@example.test"
        };
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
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