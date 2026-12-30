using AtariGo.Server.Features.Authentication.Application.Email;
using AtariGo.Server.Infrastructure.Email;

namespace AtariGo.Server.Tests.Features.Authentication.Application.Email;

[TestClass]
[TestCategory("Unit")]
public sealed class AuthenticationEmailContentTests
{

    [TestMethod]
    [DataRow("es-MX", "Tu código", "Verificación")]
    [DataRow("de-DE", "Dein Anmeldecode", "Anmeldebestätigung")]
    [DataRow("en-US", "Your login code", "Login verification")]
    [DataRow("unknown", "Your login code", "Login verification")]
    public void CreateMessage_LoginCulture_ReturnsOwnerExampleTestMessageRecipient(
        string culture,
        string body,
        string subject)
    {
        EmailMessage message = AuthenticationEmailContent.Login.CreateMessage(
            "owner@example.test",
            "012345",
            culture);

        Assert.AreEqual("owner@example.test", message.Recipient);
    }

    [TestMethod]
    [DataRow("es-MX", "Tu código", "Verificación")]
    [DataRow("de-DE", "Dein Anmeldecode", "Anmeldebestätigung")]
    [DataRow("en-US", "Your login code", "Login verification")]
    [DataRow("unknown", "Your login code", "Login verification")]
    public void CreateMessage_LoginCulture_IncludesSubjectInMessageSubject(
        string culture,
        string body,
        string subject)
    {
        EmailMessage message = AuthenticationEmailContent.Login.CreateMessage(
            "owner@example.test",
            "012345",
            culture);

        Assert.Contains(subject, message.Subject);
    }

    [TestMethod]
    [DataRow("es-MX", "Tu código", "Verificación")]
    [DataRow("de-DE", "Dein Anmeldecode", "Anmeldebestätigung")]
    [DataRow("en-US", "Your login code", "Login verification")]
    [DataRow("unknown", "Your login code", "Login verification")]
    public void CreateMessage_LoginCulture_IncludesBodyInMessageBody(
        string culture,
        string body,
        string subject)
    {
        EmailMessage message = AuthenticationEmailContent.Login.CreateMessage(
            "owner@example.test",
            "012345",
            culture);

        Assert.Contains(body, message.Body);
    }

    [TestMethod]
    [DataRow("es-MX", "Tu código", "Verificación")]
    [DataRow("de-DE", "Dein Anmeldecode", "Anmeldebestätigung")]
    [DataRow("en-US", "Your login code", "Login verification")]
    [DataRow("unknown", "Your login code", "Login verification")]
    public void CreateMessage_LoginCulture_IncludesInMessageBody(
        string culture,
        string body,
        string subject)
    {
        EmailMessage message = AuthenticationEmailContent.Login.CreateMessage(
            "owner@example.test",
            "012345",
            culture);

        Assert.Contains("012345", message.Body);
    }

    [TestMethod]
    [DataRow("es-MX", "Tu código", "Verificación")]
    [DataRow("de-DE", "Dein Anmeldecode", "Anmeldebestätigung")]
    [DataRow("en-US", "Your login code", "Login verification")]
    [DataRow("unknown", "Your login code", "Login verification")]
    public void CreateMessage_LoginCulture_RejectsMessageBodyContains(
        string culture,
        string body,
        string subject)
    {
        EmailMessage message = AuthenticationEmailContent.Login.CreateMessage(
            "owner@example.test",
            "012345",
            culture);

        Assert.IsFalse(message.Body.Contains("{0}", StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("es-MX", "Tu código", "Recuperación")]
    [DataRow("de-DE", "Dein Wiederherstellungscode", "Passwortwiederherstellung")]
    [DataRow("en-US", "Your recovery code", "Password recovery")]
    [DataRow("unknown", "Your recovery code", "Password recovery")]
    public void CreateMessage_RecoveryCulture_ReturnsOwnerExampleTestMessageRecipient(
        string culture,
        string body,
        string subject)
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            culture);

        Assert.AreEqual("owner@example.test", message.Recipient);
    }

    [TestMethod]
    [DataRow("es-MX", "Tu código", "Recuperación")]
    [DataRow("de-DE", "Dein Wiederherstellungscode", "Passwortwiederherstellung")]
    [DataRow("en-US", "Your recovery code", "Password recovery")]
    [DataRow("unknown", "Your recovery code", "Password recovery")]
    public void CreateMessage_RecoveryCulture_IncludesSubjectInMessageSubject(
        string culture,
        string body,
        string subject)
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            culture);

        Assert.Contains(subject, message.Subject);
    }

    [TestMethod]
    [DataRow("es-MX", "Tu código", "Recuperación")]
    [DataRow("de-DE", "Dein Wiederherstellungscode", "Passwortwiederherstellung")]
    [DataRow("en-US", "Your recovery code", "Password recovery")]
    [DataRow("unknown", "Your recovery code", "Password recovery")]
    public void CreateMessage_RecoveryCulture_IncludesBodyInMessageBody(
        string culture,
        string body,
        string subject)
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            culture);

        Assert.Contains(body, message.Body);
    }

    [TestMethod]
    [DataRow("es-MX", "Tu código", "Recuperación")]
    [DataRow("de-DE", "Dein Wiederherstellungscode", "Passwortwiederherstellung")]
    [DataRow("en-US", "Your recovery code", "Password recovery")]
    [DataRow("unknown", "Your recovery code", "Password recovery")]
    public void CreateMessage_RecoveryCulture_IncludesInMessageBody(
        string culture,
        string body,
        string subject)
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            culture);

        Assert.Contains("012345", message.Body);
    }

    [TestMethod]
    [DataRow("es-MX", "Tu código", "Recuperación")]
    [DataRow("de-DE", "Dein Wiederherstellungscode", "Passwortwiederherstellung")]
    [DataRow("en-US", "Your recovery code", "Password recovery")]
    [DataRow("unknown", "Your recovery code", "Password recovery")]
    public void CreateMessage_RecoveryCulture_RejectsMessageBodyContains(
        string culture,
        string body,
        string subject)
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            culture);

        Assert.IsFalse(message.Body.Contains("{0}", StringComparison.Ordinal));
    }

    [TestMethod]
    public void CreateMessage_ExcessiveCulture_ReturnsOwnerExampleTestMessageRecipient()
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            new string ('x', 100_000));

        Assert.AreEqual("owner@example.test", message.Recipient);
    }

    [TestMethod]
    public void CreateMessage_ExcessiveCulture_IncludesPasswordRecoveryInMessageSubject()
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            new string ('x', 100_000));

        Assert.Contains("Password recovery", message.Subject);
    }

    [TestMethod]
    public void CreateMessage_ExcessiveCulture_IncludesYourRecoveryCodeInMessageBody()
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            new string ('x', 100_000));

        Assert.Contains("Your recovery code", message.Body);
    }

    [TestMethod]
    public void CreateMessage_ExcessiveCulture_IncludesInMessageBody()
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            new string ('x', 100_000));

        Assert.Contains("012345", message.Body);
    }

    [TestMethod]
    public void CreateMessage_ExcessiveCulture_RejectsMessageBodyContains()
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            new string ('x', 100_000));

        Assert.IsFalse(message.Body.Contains("{0}", StringComparison.Ordinal));
    }
}
