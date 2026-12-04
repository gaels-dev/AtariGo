using AtariGo.Server.Application.Email;

namespace AtariGo.Server.Tests.Email;
[TestClass]
[TestCategory("Unit")]
public sealed class AuthenticationEmailContentTests
{
    [TestMethod]
    [DataRow("es-MX", "Tu código", "Verificación")]
    [DataRow("de-DE", "Dein Anmeldecode", "Anmeldebestätigung")]
    [DataRow("en-US", "Your login code", "Login verification")]
    [DataRow("unknown", "Your login code", "Login verification")]
    public void CreateMessage_LoginCulture_MatchesMessageRecipient(
        string culture,
        string body,
        string subject)
    {
        EmailMessage message = AuthenticationEmailContent.Login.CreateMessage(
            "owner@example.test",
            "012345",
            culture);
        {
            Assert.AreEqual("owner@example.test", message.Recipient);
        }
    }


    [TestMethod]
    [DataRow("es-MX", "Tu código", "Verificación")]
    [DataRow("de-DE", "Dein Anmeldecode", "Anmeldebestätigung")]
    [DataRow("en-US", "Your login code", "Login verification")]
    [DataRow("unknown", "Your login code", "Login verification")]
    public void CreateMessage_LoginCulture_ContainsMessageSubject(
        string culture,
        string body,
        string subject)
    {
        string? actualObservation = default !;
        string? expectedObservation = default !;
        EmailMessage message = AuthenticationEmailContent.Login.CreateMessage(
            "owner@example.test",
            "012345",
            culture);
        {
            {
                actualObservation = message.Subject;
                expectedObservation = subject;
            }
        }

        StringAssert.Contains(actualObservation, expectedObservation);
    }


    [TestMethod]
    [DataRow("es-MX", "Tu código", "Verificación")]
    [DataRow("de-DE", "Dein Anmeldecode", "Anmeldebestätigung")]
    [DataRow("en-US", "Your login code", "Login verification")]
    [DataRow("unknown", "Your login code", "Login verification")]
    public void CreateMessage_LoginCulture_ContainsMessageBody(
        string culture,
        string body,
        string subject)
    {
        string? actualObservation = default !;
        string? expectedObservation = default !;
        EmailMessage message = AuthenticationEmailContent.Login.CreateMessage(
            "owner@example.test",
            "012345",
            culture);
        {
            {
                actualObservation = message.Body;
                expectedObservation = body;
            }
        }

        StringAssert.Contains(actualObservation, expectedObservation);
    }


    [TestMethod]
    [DataRow("es-MX", "Tu código", "Verificación")]
    [DataRow("de-DE", "Dein Anmeldecode", "Anmeldebestätigung")]
    [DataRow("en-US", "Your login code", "Login verification")]
    [DataRow("unknown", "Your login code", "Login verification")]
    public void CreateMessage_LoginCulture_ContainsMessageBody2(
        string culture,
        string body,
        string subject)
    {
        string? actualObservation = default !;
        string? expectedObservation = default !;
        EmailMessage message = AuthenticationEmailContent.Login.CreateMessage(
            "owner@example.test",
            "012345",
            culture);
        {
            {
                actualObservation = message.Body;
                expectedObservation = "012345";
            }
        }

        StringAssert.Contains(actualObservation, expectedObservation);
    }


    [TestMethod]
    [DataRow("es-MX", "Tu código", "Verificación")]
    [DataRow("de-DE", "Dein Anmeldecode", "Anmeldebestätigung")]
    [DataRow("en-US", "Your login code", "Login verification")]
    [DataRow("unknown", "Your login code", "Login verification")]
    public void CreateMessage_LoginCulture_RejectsMessageBodyContainsStringComparison(
        string culture,
        string body,
        string subject)
    {
        EmailMessage message = AuthenticationEmailContent.Login.CreateMessage(
            "owner@example.test",
            "012345",
            culture);
        {
            Assert.IsFalse(message.Body.Contains("{0}", StringComparison.Ordinal));
        }
    }


    [TestMethod]
    [DataRow("es-MX", "Tu código", "Recuperación")]
    [DataRow("de-DE", "Dein Wiederherstellungscode", "Passwortwiederherstellung")]
    [DataRow("en-US", "Your recovery code", "Password recovery")]
    [DataRow("unknown", "Your recovery code", "Password recovery")]
    public void CreateMessage_RecoveryCulture_MatchesMessageRecipient(
        string culture,
        string body,
        string subject)
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            culture);
        {
            Assert.AreEqual("owner@example.test", message.Recipient);
        }
    }


    [TestMethod]
    [DataRow("es-MX", "Tu código", "Recuperación")]
    [DataRow("de-DE", "Dein Wiederherstellungscode", "Passwortwiederherstellung")]
    [DataRow("en-US", "Your recovery code", "Password recovery")]
    [DataRow("unknown", "Your recovery code", "Password recovery")]
    public void CreateMessage_RecoveryCulture_ContainsMessageSubject(
        string culture,
        string body,
        string subject)
    {
        string? actualObservation = default !;
        string? expectedObservation = default !;
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            culture);
        {
            {
                actualObservation = message.Subject;
                expectedObservation = subject;
            }
        }

        StringAssert.Contains(actualObservation, expectedObservation);
    }


    [TestMethod]
    [DataRow("es-MX", "Tu código", "Recuperación")]
    [DataRow("de-DE", "Dein Wiederherstellungscode", "Passwortwiederherstellung")]
    [DataRow("en-US", "Your recovery code", "Password recovery")]
    [DataRow("unknown", "Your recovery code", "Password recovery")]
    public void CreateMessage_RecoveryCulture_ContainsMessageBody(
        string culture,
        string body,
        string subject)
    {
        string? actualObservation = default !;
        string? expectedObservation = default !;
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            culture);
        {
            {
                actualObservation = message.Body;
                expectedObservation = body;
            }
        }

        StringAssert.Contains(actualObservation, expectedObservation);
    }


    [TestMethod]
    [DataRow("es-MX", "Tu código", "Recuperación")]
    [DataRow("de-DE", "Dein Wiederherstellungscode", "Passwortwiederherstellung")]
    [DataRow("en-US", "Your recovery code", "Password recovery")]
    [DataRow("unknown", "Your recovery code", "Password recovery")]
    public void CreateMessage_RecoveryCulture_ContainsMessageBody2(
        string culture,
        string body,
        string subject)
    {
        string? actualObservation = default !;
        string? expectedObservation = default !;
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            culture);
        {
            {
                actualObservation = message.Body;
                expectedObservation = "012345";
            }
        }

        StringAssert.Contains(actualObservation, expectedObservation);
    }


    [TestMethod]
    [DataRow("es-MX", "Tu código", "Recuperación")]
    [DataRow("de-DE", "Dein Wiederherstellungscode", "Passwortwiederherstellung")]
    [DataRow("en-US", "Your recovery code", "Password recovery")]
    [DataRow("unknown", "Your recovery code", "Password recovery")]
    public void CreateMessage_RecoveryCulture_RejectsMessageBodyContainsStringComparison(
        string culture,
        string body,
        string subject)
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            culture);
        {
            Assert.IsFalse(message.Body.Contains("{0}", StringComparison.Ordinal));
        }
    }


    [TestMethod]
    public void CreateMessage_ExcessiveCulture_MatchesMessageRecipient()
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            new string ('x', 100_000));
        {
            Assert.AreEqual("owner@example.test", message.Recipient);
        }
    }


    [TestMethod]
    [DataRow("ContainsMessageSubject")]
    [DataRow("ContainsMessageBody")]
    [DataRow("ContainsMessageBody2")]
    public void CreateMessage_ExcessiveCulture_ContainsExpectedValues(string observationName)
    {
        var observations = new Dictionary<string, (string? Value0, string? Value1)>();
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            new string ('x', 100_000));
        {
            observations["ContainsMessageSubject"] = (message.Subject, "Password recovery");
            observations["ContainsMessageBody"] = (message.Body, "Your recovery code");
            observations["ContainsMessageBody2"] = (message.Body, "012345");
        }

        (string? actualObservation, string? expectedObservation) = observations[observationName];
        StringAssert.Contains(actualObservation, expectedObservation);
    }


    [TestMethod]
    public void CreateMessage_ExcessiveCulture_RejectsMessageBodyContainsStringComparison()
    {
        EmailMessage message = AuthenticationEmailContent.Recovery.CreateMessage(
            "owner@example.test",
            "012345",
            new string ('x', 100_000));
        {
            Assert.IsFalse(message.Body.Contains("{0}", StringComparison.Ordinal));
        }
    }
}