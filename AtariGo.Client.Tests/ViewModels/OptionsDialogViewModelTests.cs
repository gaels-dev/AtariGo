using System.Globalization;
using AtariGo.Client.Services.Authentication;
using AtariGo.Client.ViewModels.Dialogs;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
[DoNotParallelize]
public sealed class OptionsDialogViewModelTests
{
    private CultureInfo _originalUiCulture = null !;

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
    public void Constructor_CurrentCulture_MatchesModelSelectedLanguage(
        string cultureName,
        string language,
        string code)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
        var model = new OptionsDialogViewModel();
        (object? expectedObservation, object? actualObservation) = (
            (object? )(language),
            (object? )(model.SelectedLanguage));
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("es-MX", "Español", "es")]
    [DataRow("en-US", "English", "en")]
    [DataRow("de-DE", "Deutsch", "de")]
    [DataRow("fr-FR", "English", "en")]
    [DataRow("", "English", "en")]
    public void Constructor_CurrentCulture_MatchesModelSelectedCultureCode(
        string cultureName,
        string language,
        string code)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
        var model = new OptionsDialogViewModel();
        (object? expectedObservation, object? actualObservation) = (
            (object? )(code),
            (object? )(model.SelectedCultureCode));
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("es-MX", "Español", "es")]
    [DataRow("en-US", "English", "en")]
    [DataRow("de-DE", "Deutsch", "de")]
    [DataRow("fr-FR", "English", "en")]
    [DataRow("", "English", "en")]
    public void Constructor_CurrentCulture_MatchesModelLanguageErrorMessage(
        string cultureName,
        string language,
        string code)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
        var model = new OptionsDialogViewModel();
        (object? expectedObservation, object? actualObservation) = (
            (object? )(string.Empty),
            (object? )(model.LanguageErrorMessage));
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(null, "MatchesCloseCount")]
    [DataRow("", "MatchesCloseCount")]
    [DataRow(" ", "MatchesCloseCount")]
    [DataRow("Français", "MatchesCloseCount")]
    [DataRow("fr", "MatchesCloseCount")]
    [DataRow("es", "MatchesCloseCount")]
    [DataRow("english", "MatchesCloseCount")]
    [DataRow("English ", "MatchesCloseCount")]
    [DataRow("not_a_real_culture_!", "MatchesCloseCount")]
    [DataRow(null, "MatchesModelSelectedCultureCode")]
    [DataRow("", "MatchesModelSelectedCultureCode")]
    [DataRow(" ", "MatchesModelSelectedCultureCode")]
    [DataRow("Français", "MatchesModelSelectedCultureCode")]
    [DataRow("fr", "MatchesModelSelectedCultureCode")]
    [DataRow("es", "MatchesModelSelectedCultureCode")]
    [DataRow("english", "MatchesModelSelectedCultureCode")]
    [DataRow("English ", "MatchesModelSelectedCultureCode")]
    [DataRow("not_a_real_culture_!", "MatchesModelSelectedCultureCode")]
    [DataRow(null, "MatchesModelLanguageErrorMessage")]
    [DataRow("", "MatchesModelLanguageErrorMessage")]
    [DataRow(" ", "MatchesModelLanguageErrorMessage")]
    [DataRow("Français", "MatchesModelLanguageErrorMessage")]
    [DataRow("fr", "MatchesModelLanguageErrorMessage")]
    [DataRow("es", "MatchesModelLanguageErrorMessage")]
    [DataRow("english", "MatchesModelLanguageErrorMessage")]
    [DataRow("English ", "MatchesModelLanguageErrorMessage")]
    [DataRow("not_a_real_culture_!", "MatchesModelLanguageErrorMessage")]
    public void SaveAndCloseCommand_InvalidSelection_MatchesExpectedValues(
        string? selection,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var model = new OptionsDialogViewModel
        {
            SelectedLanguage = selection
        };
        int closeCount = 0;
        model.DialogClosed += _ => closeCount++;
        CultureInfo culture = CultureInfo.CurrentCulture;
        model.SaveAndCloseCommand.Execute(null);
        observations["MatchesCloseCount"] = ((object? )(0), (object? )(closeCount));
        observations["MatchesModelSelectedCultureCode"] = (
            (object? )(string.Empty),
            (object? )(model.SelectedCultureCode));
        observations["MatchesModelLanguageErrorMessage"] = (
            (object? )(AuthenticationMessages.GetText("Lang_Err_InvalidSelection")),
            (object? )(model.LanguageErrorMessage));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(null, "KeepsCultureInfoCurrentUICulture")]
    [DataRow("", "KeepsCultureInfoCurrentUICulture")]
    [DataRow(" ", "KeepsCultureInfoCurrentUICulture")]
    [DataRow("Français", "KeepsCultureInfoCurrentUICulture")]
    [DataRow("fr", "KeepsCultureInfoCurrentUICulture")]
    [DataRow("es", "KeepsCultureInfoCurrentUICulture")]
    [DataRow("english", "KeepsCultureInfoCurrentUICulture")]
    [DataRow("English ", "KeepsCultureInfoCurrentUICulture")]
    [DataRow("not_a_real_culture_!", "KeepsCultureInfoCurrentUICulture")]
    [DataRow(null, "KeepsCultureInfoCurrentCulture")]
    [DataRow("", "KeepsCultureInfoCurrentCulture")]
    [DataRow(" ", "KeepsCultureInfoCurrentCulture")]
    [DataRow("Français", "KeepsCultureInfoCurrentCulture")]
    [DataRow("fr", "KeepsCultureInfoCurrentCulture")]
    [DataRow("es", "KeepsCultureInfoCurrentCulture")]
    [DataRow("english", "KeepsCultureInfoCurrentCulture")]
    [DataRow("English ", "KeepsCultureInfoCurrentCulture")]
    [DataRow("not_a_real_culture_!", "KeepsCultureInfoCurrentCulture")]
    public void SaveAndCloseCommand_InvalidSelection_AreSameExpectedValues(
        string? selection,
        string observationName)
    {
        var observations = new Dictionary<string, (global::System.Globalization.CultureInfo? Value0, global::System.Globalization.CultureInfo? Value1)>(
            );
        var model = new OptionsDialogViewModel
        {
            SelectedLanguage = selection
        };
        int closeCount = 0;
        model.DialogClosed += _ => closeCount++;
        CultureInfo culture = CultureInfo.CurrentCulture;
        model.SaveAndCloseCommand.Execute(null);
        _ = AuthenticationMessages.GetText("Lang_Err_InvalidSelection");
        observations["KeepsCultureInfoCurrentUICulture"] = (
            _originalUiCulture,
            CultureInfo.CurrentUICulture);
        observations["KeepsCultureInfoCurrentCulture"] = (culture, CultureInfo.CurrentCulture);
        (
            global::System.Globalization.CultureInfo? expectedObservation,
            global::System.Globalization.CultureInfo? actualObservation) = observations[observationName];
        Assert.AreSame(expectedObservation, actualObservation);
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
        var model = new OptionsDialogViewModel
        {
            SelectedLanguage = null
        };
        model.SaveAndCloseCommand.Execute(null);
        Assert.AreEqual(expected, model.LanguageErrorMessage);
    }


    [TestMethod]
    [DataRow("Español", "es")]
    [DataRow("English", "en")]
    [DataRow("Deutsch", "de")]
    public void
        SaveAndCloseCommand_CorrectedSelection_RejectsIsNullOrEmptyModelLanguageErrorMessage(
        string language,
        string code)
    {
        var model = new OptionsDialogViewModel
        {
            SelectedLanguage = "Français"
        };
        model.SaveAndCloseCommand.Execute(null);
        Assert.IsFalse(string.IsNullOrEmpty(model.LanguageErrorMessage));
        model.SelectedLanguage = language;
        model.SaveAndCloseCommand.Execute(null);
    }


    [TestMethod]
    [DataRow("Español", "es", "MatchesModelLanguageErrorMessage")]
    [DataRow("English", "en", "MatchesModelLanguageErrorMessage")]
    [DataRow("Deutsch", "de", "MatchesModelLanguageErrorMessage")]
    [DataRow("Español", "es", "MatchesClosed")]
    [DataRow("English", "en", "MatchesClosed")]
    [DataRow("Deutsch", "de", "MatchesClosed")]
    [DataRow("Español", "es", "MatchesModelSelectedCultureCode")]
    [DataRow("English", "en", "MatchesModelSelectedCultureCode")]
    [DataRow("Deutsch", "de", "MatchesModelSelectedCultureCode")]
    [DataRow("Español", "es", "MatchesModelLanguageErrorMessage2")]
    [DataRow("English", "en", "MatchesModelLanguageErrorMessage2")]
    [DataRow("Deutsch", "de", "MatchesModelLanguageErrorMessage2")]
    public void SaveAndCloseCommand_CorrectedSelection_MatchesExpectedValues(
        string language,
        string code,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var model = new OptionsDialogViewModel
        {
            SelectedLanguage = "Français"
        };
        bool? closed = null;
        model.DialogClosed += result => closed = result;
        model.SaveAndCloseCommand.Execute(null);
        _ = string.IsNullOrEmpty(model.LanguageErrorMessage);
        model.SelectedLanguage = language;
        observations["MatchesModelLanguageErrorMessage"] = (
            (object? )(string.Empty),
            (object? )(model.LanguageErrorMessage));
        model.SaveAndCloseCommand.Execute(null);
        observations["MatchesClosed"] = ((object? )(bool? )(true), (object? )(closed));
        observations["MatchesModelSelectedCultureCode"] = (
            (object? )(code),
            (object? )(model.SelectedCultureCode));
        observations["MatchesModelLanguageErrorMessage2"] = (
            (object? )(string.Empty),
            (object? )(model.LanguageErrorMessage));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("Español", "es")]
    [DataRow("English", "en")]
    [DataRow("Deutsch", "de")]
    public void SaveAndCloseCommand_CorrectedSelection_KeepsCultureInfoCurrentUICulture(
        string language,
        string code)
    {
        var model = new OptionsDialogViewModel
        {
            SelectedLanguage = "Français"
        };
        model.SaveAndCloseCommand.Execute(null);
        _ = string.IsNullOrEmpty(model.LanguageErrorMessage);
        model.SelectedLanguage = language;
        model.SaveAndCloseCommand.Execute(null);
        Assert.AreSame(_originalUiCulture, CultureInfo.CurrentUICulture);
    }
}