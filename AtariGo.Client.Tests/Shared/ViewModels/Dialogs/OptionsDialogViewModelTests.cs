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
    [DataRow("es-MX", "Español")]
    [DataRow("en-US", "English")]
    [DataRow("de-DE", "Deutsch")]
    [DataRow("fr-FR", "English")]
    [DataRow("", "English")]
    public void Constructor_CurrentCulture_SelectsSupportedLanguage(
        string cultureName,
        string language)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

        OptionsDialogViewModel model = new OptionsDialogViewModel();

        Assert.AreEqual(language, model.SelectedLanguage);
    }

    [TestMethod]
    [DataRow("es-MX", "es")]
    [DataRow("en-US", "en")]
    [DataRow("de-DE", "de")]
    [DataRow("fr-FR", "en")]
    [DataRow("", "en")]
    public void Constructor_CurrentCulture_SelectsSupportedCultureCode(
        string cultureName,
        string code)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

        OptionsDialogViewModel model = new OptionsDialogViewModel();

        Assert.AreEqual(code, model.SelectedCultureCode);
    }

    [TestMethod]
    [DataRow("es-MX")]
    [DataRow("en-US")]
    [DataRow("de-DE")]
    [DataRow("fr-FR")]
    [DataRow("")]
    public void Constructor_CurrentCulture_ClearsLanguageErrorMessage(string cultureName)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

        OptionsDialogViewModel model = new OptionsDialogViewModel();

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
    public void SaveAndCloseCommand_InvalidSelection_DoesNotClose(string? selection)
    {
        OptionsDialogViewModel model = new OptionsDialogViewModel { SelectedLanguage = selection };
        int closeCount = 0;
        model.DialogClosed += _ => closeCount++;

        model.SaveAndCloseCommand.Execute(null);

        Assert.AreEqual(0, closeCount);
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
    public void SaveAndCloseCommand_InvalidSelection_LeavesCultureCodeEmpty(string? selection)
    {
        OptionsDialogViewModel model = new OptionsDialogViewModel { SelectedLanguage = selection };

        model.SaveAndCloseCommand.Execute(null);

        Assert.AreEqual(string.Empty, model.SelectedCultureCode);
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
    public void SaveAndCloseCommand_InvalidSelection_SetsInvalidSelectionError(string? selection)
    {
        OptionsDialogViewModel model = new OptionsDialogViewModel { SelectedLanguage = selection };

        model.SaveAndCloseCommand.Execute(null);

        Assert.AreEqual(
            AuthenticationMessages.GetText("Lang_Err_InvalidSelection"),
            model.LanguageErrorMessage);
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
    public void SaveAndCloseCommand_InvalidSelection_PreservesUiCulture(string? selection)
    {
        OptionsDialogViewModel model = new OptionsDialogViewModel { SelectedLanguage = selection };

        model.SaveAndCloseCommand.Execute(null);

        Assert.AreSame(_originalUiCulture, CultureInfo.CurrentUICulture);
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
    public void SaveAndCloseCommand_InvalidSelection_PreservesCurrentCulture(string? selection)
    {
        OptionsDialogViewModel model = new OptionsDialogViewModel { SelectedLanguage = selection };
        CultureInfo culture = CultureInfo.CurrentCulture;

        model.SaveAndCloseCommand.Execute(null);

        Assert.AreSame(culture, CultureInfo.CurrentCulture);
    }

    [TestMethod]
    [DataRow("es", "Selecciona Español, English o Deutsch para continuar.")]
    [DataRow("en", "Select Español, English or Deutsch to continue.")]
    [DataRow("de", "Wähle Español, English oder Deutsch, um fortzufahren.")]
    public void SaveAndCloseCommand_InvalidSelection_ShowsLocalizedMessage(
        string cultureName,
        string expected)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
        OptionsDialogViewModel model = new OptionsDialogViewModel { SelectedLanguage = null };

        model.SaveAndCloseCommand.Execute(null);

        Assert.AreEqual(expected, model.LanguageErrorMessage);
    }

    [TestMethod]
    [DataRow("Español")]
    [DataRow("English")]
    [DataRow("Deutsch")]
    public void SelectedLanguage_AfterInvalidSelection_ClearsErrorMessage(string language)
    {
        OptionsDialogViewModel model = new OptionsDialogViewModel { SelectedLanguage = "Français" };
        model.SaveAndCloseCommand.Execute(null);

        model.SelectedLanguage = language;

        Assert.AreEqual(string.Empty, model.LanguageErrorMessage);
    }

    [TestMethod]
    [DataRow("Español")]
    [DataRow("English")]
    [DataRow("Deutsch")]
    public void SaveAndCloseCommand_CorrectedSelection_ClosesDialog(string language)
    {
        OptionsDialogViewModel model = new OptionsDialogViewModel { SelectedLanguage = "Français" };
        bool? closed = null;
        model.DialogClosed += result => closed = result;
        model.SaveAndCloseCommand.Execute(null);

        model.SelectedLanguage = language;
        model.SaveAndCloseCommand.Execute(null);

        Assert.AreEqual(true, closed);
    }

    [TestMethod]
    [DataRow("Español", "es")]
    [DataRow("English", "en")]
    [DataRow("Deutsch", "de")]
    public void SaveAndCloseCommand_CorrectedSelection_SetsSupportedCode(
        string language,
        string code)
    {
        OptionsDialogViewModel model = new OptionsDialogViewModel { SelectedLanguage = "Français" };
        model.SaveAndCloseCommand.Execute(null);

        model.SelectedLanguage = language;
        model.SaveAndCloseCommand.Execute(null);

        Assert.AreEqual(code, model.SelectedCultureCode);
    }

    [TestMethod]
    [DataRow("Español")]
    [DataRow("English")]
    [DataRow("Deutsch")]
    public void SaveAndCloseCommand_CorrectedSelection_LeavesErrorEmpty(string language)
    {
        OptionsDialogViewModel model = new OptionsDialogViewModel { SelectedLanguage = "Français" };
        model.SaveAndCloseCommand.Execute(null);

        model.SelectedLanguage = language;
        model.SaveAndCloseCommand.Execute(null);

        Assert.AreEqual(string.Empty, model.LanguageErrorMessage);
    }

    [TestMethod]
    [DataRow("Español")]
    [DataRow("English")]
    [DataRow("Deutsch")]
    public void SaveAndCloseCommand_CorrectedSelection_PreservesUiCulture(string language)
    {
        OptionsDialogViewModel model = new OptionsDialogViewModel { SelectedLanguage = "Français" };
        model.SaveAndCloseCommand.Execute(null);

        model.SelectedLanguage = language;
        model.SaveAndCloseCommand.Execute(null);

        Assert.AreSame(_originalUiCulture, CultureInfo.CurrentUICulture);
    }
}