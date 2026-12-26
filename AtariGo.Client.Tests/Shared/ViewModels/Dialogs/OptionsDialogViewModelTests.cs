using System.Globalization;

using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Shared.ViewModels.Dialogs;

namespace AtariGo.Client.Tests.Shared.ViewModels.Dialogs;

[TestClass]
[TestCategory("Unit")]
[DoNotParallelize]
public sealed class OptionsDialogViewModelTests
{
    private CultureInfo _originalUiCulture = null!;

    [TestInitialize]
    public void CaptureCulture()
    {
        _originalUiCulture = CultureInfo.CurrentUICulture;
    }

    [TestCleanup]
    public void RestoreCulture()
    {
        CultureInfo.CurrentUICulture = _originalUiCulture;
    }

    [TestMethod]
    [DataRow("es-MX", "Español", "es")]
    [DataRow("en-US", "English", "en")]
    [DataRow("de-DE", "Deutsch", "de")]
    [DataRow("fr-FR", "English", "en")]
    [DataRow("", "English", "en")]
    public void Constructor_CurrentCulture_SelectsSupportedLanguage(
        string cultureName, string language, string code)
    {
        // Arrange
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

        // Act
        var model = new OptionsDialogViewModel();

        // Assert
        Assert.AreEqual(language, model.SelectedLanguage);
        Assert.AreEqual(code, model.SelectedCultureCode);
        Assert.AreEqual(string.Empty, model.LanguageErrorMessage);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("Français")]
    [DataRow("fr")]
    [DataRow("es")]
    [DataRow("english")]
    [DataRow("English ")]
    [DataRow("not_a_real_culture_!")]
    public void SaveAndCloseCommand_InvalidSelection_ShowsErrorWithoutClosing(string? selection)
    {
        // Arrange
        var model = new OptionsDialogViewModel { SelectedLanguage = selection };
        int closeCount = 0;
        model.DialogClosed += _ => closeCount++;
        CultureInfo culture = CultureInfo.CurrentCulture;

        // Act
        model.SaveAndCloseCommand.Execute(null);

        // Assert
        Assert.AreEqual(0, closeCount);
        Assert.AreEqual(string.Empty, model.SelectedCultureCode);
        Assert.AreEqual(AuthenticationMessages.GetText("Lang_Err_InvalidSelection"),
            model.LanguageErrorMessage);
        Assert.AreSame(_originalUiCulture, CultureInfo.CurrentUICulture);
        Assert.AreSame(culture, CultureInfo.CurrentCulture);
    }

    [TestMethod]
    [DataRow("es", "Selecciona Español, English o Deutsch para continuar.")]
    [DataRow("en", "Select Español, English or Deutsch to continue.")]
    [DataRow("de", "Wähle Español, English oder Deutsch, um fortzufahren.")]
    public void SaveAndCloseCommand_InvalidSelection_ShowsLocalizedMessage(
        string cultureName, string expected)
    {
        // Arrange
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
        var model = new OptionsDialogViewModel { SelectedLanguage = null };

        // Act
        model.SaveAndCloseCommand.Execute(null);

        // Assert
        Assert.AreEqual(expected, model.LanguageErrorMessage);
    }

    [TestMethod]
    [DataRow("Español", "es")]
    [DataRow("English", "en")]
    [DataRow("Deutsch", "de")]
    public void SaveAndCloseCommand_CorrectedSelection_ClosesWithSupportedCode(
        string language, string code)
    {
        // Arrange
        var model = new OptionsDialogViewModel { SelectedLanguage = "Français" };
        bool? closed = null;
        model.DialogClosed += result => closed = result;
        model.SaveAndCloseCommand.Execute(null);
        Assert.IsFalse(string.IsNullOrEmpty(model.LanguageErrorMessage));

        // Act
        model.SelectedLanguage = language;
        Assert.AreEqual(string.Empty, model.LanguageErrorMessage);
        model.SaveAndCloseCommand.Execute(null);

        // Assert
        Assert.AreEqual(true, closed);
        Assert.AreEqual(code, model.SelectedCultureCode);
        Assert.AreEqual(string.Empty, model.LanguageErrorMessage);
        Assert.AreSame(_originalUiCulture, CultureInfo.CurrentUICulture);
    }
}
