using AtariGo.Server.Features.Authentication.Application.Email;
using AtariGo.Server.Infrastructure.Email;

namespace AtariGo.Server.Tests.Features.Authentication.Application.Email;

[TestClass]
[TestCategory("Unit")]
public sealed class AuthenticationEmailContentTests
{
    [TestMethod]
    [DataRow("es-MX", "Tu código")]
    [DataRow("de-DE", "Dein Anmeldecode")]
    [DataRow("en-US", "Your login code")]
    public void CreateMessage_LoginCulture_LocalizesBody(string culture, string expected)
    {
        EmailMessage message = AuthenticationEmailContent.Login.CreateMessage(
            "owner@example.test", "012345", culture);

        Assert.Contains(expected, message.Body);
    }

    [TestMethod]
    [DataRow("es-MX", "Tu código")]
    [DataRow("de-DE", "Dein Wiederherstellungscode")]
    [DataRow("en-US", "Your recovery code")]
    public void CreateMessage_RecoveryCulture_LocalizesBody(string culture, string expected)
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test", "012345", culture);

        Assert.Contains(expected, message.Body);
    }

    [TestMethod]
    [DataRow("es-MX", "código")]
    [DataRow("de-DE", "Code")]
    [DataRow("en-US", "code")]
    public void CreateMessage_RegistrationCulture_LocalizesBody(string culture, string expected)
    {
        EmailMessage message = AuthenticationEmailContent.Registration.CreateMessage(
            "owner@example.test", "012345", culture);

        Assert.Contains(expected, message.Body);
    }

    [TestMethod]
    public void CreateMessage_Login_SetsRecipient()
    {
        EmailMessage message = AuthenticationEmailContent.Login.CreateMessage(
            "owner@example.test", "012345", "en-US");

        Assert.AreEqual("owner@example.test", message.Recipient);
    }

    [TestMethod]
    public void CreateMessage_Login_IncludesVerificationCode()
    {
        EmailMessage message = AuthenticationEmailContent.Login.CreateMessage(
            "owner@example.test", "012345", "en-US");

        Assert.Contains("012345", message.Body);
    }

    [TestMethod]
    public void CreateMessage_UnsupportedCulture_UsesEnglishSubject()
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test", "012345", "unknown");

        Assert.Contains("Password recovery", message.Subject);
    }
}
