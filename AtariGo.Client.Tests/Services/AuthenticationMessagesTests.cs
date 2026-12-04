using System.Globalization;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Authentication;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class AuthenticationMessagesTests
{
    [TestMethod]
    [DataRow(
        "es",
        "Esta cuenta ya está conectada en otro cliente. " + "Cierra sesión allí antes de ingresar aquí.")]
    [DataRow(
        "en",
        "This account is already connected in another client. " + "Sign out there before signing in here.")]
    [DataRow(
        "de",
        "Dieses Konto ist bereits in einem anderen Client verbunden. " + "Melde dich dort ab, bevor du dich hier anmeldest.")]
    public void GetMessage_AlreadySignedIn_ExplainsHowToAccessInSelectedLanguage(
        string culture,
        string expected)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            string message = AuthenticationMessages.GetMessage(
                new LoginAttemptResult { Status = LoginAttemptStatus.AlreadySignedIn });
            Assert.AreEqual(expected, message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }


    [TestMethod]
    [DataRow("es", "RejectsMessageContainsN")]
    [DataRow("en", "RejectsMessageContainsN")]
    [DataRow("de", "RejectsMessageContainsN")]
    [DataRow("es", "RejectsMessageContains")]
    [DataRow("en", "RejectsMessageContains")]
    [DataRow("de", "RejectsMessageContains")]
    public void GetMessage_ChallengeRequired_RejectsExpectedConditions(
        string culture,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            string message = AuthenticationMessages.GetMessage(
                new LoginAttemptResult {
                    Status = LoginAttemptStatus.ChallengeRequired,
                    RetryAtUnixSeconds = 1800000000 });
            observations["RejectsMessageContainsN"] = message.Contains('\n');
            observations["RejectsMessageContains"] = message.Contains('{');
            if (culture == "es")
            {
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }

        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void GetMessage_ChallengeRequired_MatchesMessageCountCharacterCharacter(string culture)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            string message = AuthenticationMessages.GetMessage(
                new LoginAttemptResult {
                    Status = LoginAttemptStatus.ChallengeRequired,
                    RetryAtUnixSeconds = 1800000000 });
            Assert.AreEqual(2, message.Count(character => character == '.'));
            if (culture == "es")
            {
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }


    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void GetMessage_ChallengeRequired_ContainsMessage(string culture)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            string message = AuthenticationMessages.GetMessage(
                new LoginAttemptResult {
                    Status = LoginAttemptStatus.ChallengeRequired,
                    RetryAtUnixSeconds = 1800000000 });
            StringAssert.Contains(message, "10");
            if (culture == "es")
            {
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }


    [TestMethod]
    [DataRow("es")]
    public void GetMessage_ChallengeRequired_EndsWithMessage(string culture)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            string message = AuthenticationMessages.GetMessage(
                new LoginAttemptResult {
                    Status = LoginAttemptStatus.ChallengeRequired,
                    RetryAtUnixSeconds = 1800000000 });
            if (culture == "es")
            {
                StringAssert.EndsWith(message, "Dura 10 minutos.");
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }


    [TestMethod]
    public void GetMessage_SpanishUnconfirmed_EndsAtRequestedSentence()
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("es");
        try
        {
            string message = AuthenticationMessages.GetMessage(
                new LoginAttemptResult { Status = LoginAttemptStatus.Unconfirmed });
            StringAssert.EndsWith(message, "vuelve e inicia de nuevo.");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}