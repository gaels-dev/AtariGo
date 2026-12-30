using System.Globalization;

using AtariGo.Client.Features.Authentication.Models;
using AtariGo.Client.Features.Authentication.Services;

namespace AtariGo.Client.Tests.Features.Authentication.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class AuthenticationMessagesTests
{
    private const long RetryAtUnixSecondsSample = 1800000000;
    private const int ChallengeSentenceCount = 2;
    private const string ChallengeLifetimeMinutes = "10";

    [TestMethod]
    [DataRow("es", "Esta cuenta ya está conectada en otro cliente. "
        + "Cierra sesión allí antes de ingresar aquí.")]
    [DataRow("en", "This account is already connected in another client. "
        + "Sign out there before signing in here.")]
    [DataRow("de", "Dieses Konto ist bereits in einem anderen Client verbunden. "
        + "Melde dich dort ab, bevor du dich hier anmeldest.")]
    public void GetMessage_AlreadySignedIn_ExplainsHowToAccessInSelectedLanguage(
        string culture,
        string expected)
    {
        LoginAttemptResult result = new LoginAttemptResult
        {
            Status = LoginAttemptStatus.AlreadySignedIn
        };

        string message = GetLocalizedMessage(culture, result);

        Assert.AreEqual(expected, message);
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void GetMessage_ChallengeRequired_DoesNotContainLineBreak(string culture)
    {
        LoginAttemptResult result = CreateChallengeRequiredResult();

        string message = GetLocalizedMessage(culture, result);

        Assert.IsFalse(message.Contains('\n'));
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void GetMessage_ChallengeRequired_DoesNotContainFormatBrace(string culture)
    {
        LoginAttemptResult result = CreateChallengeRequiredResult();

        string message = GetLocalizedMessage(culture, result);

        Assert.IsFalse(message.Contains('{'));
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void GetMessage_ChallengeRequired_ContainsExpectedSentenceCount(string culture)
    {
        LoginAttemptResult result = CreateChallengeRequiredResult();

        string message = GetLocalizedMessage(culture, result);

        Assert.AreEqual(
            ChallengeSentenceCount,
            message.Count(character => character == '.'));
    }

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void GetMessage_ChallengeRequired_ContainsFormattedLifetime(string culture)
    {
        LoginAttemptResult result = CreateChallengeRequiredResult();

        string message = GetLocalizedMessage(culture, result);

        StringAssert.Contains(message, ChallengeLifetimeMinutes);
    }

    [TestMethod]
    public void GetMessage_SpanishChallengeRequired_EndsWithLifetimeSentence()
    {
        LoginAttemptResult result = CreateChallengeRequiredResult();

        string message = GetLocalizedMessage("es", result);

        StringAssert.EndsWith(message, "Dura 10 minutos.");
    }

    [TestMethod]
    public void GetMessage_SpanishUnconfirmed_EndsAtRequestedSentence()
    {
        LoginAttemptResult result = new LoginAttemptResult
        {
            Status = LoginAttemptStatus.Unconfirmed
        };

        string message = GetLocalizedMessage("es", result);

        StringAssert.EndsWith(message, "vuelve e inicia de nuevo.");
    }

    private static LoginAttemptResult CreateChallengeRequiredResult()
    {
        return new LoginAttemptResult
        {
            Status = LoginAttemptStatus.ChallengeRequired,
            RetryAtUnixSeconds = RetryAtUnixSecondsSample
        };
    }

    private static string GetLocalizedMessage(string culture, LoginAttemptResult result)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            return AuthenticationMessages.GetMessage(result);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}