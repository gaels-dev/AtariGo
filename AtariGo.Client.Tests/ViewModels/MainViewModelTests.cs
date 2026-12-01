using System.Globalization;
using System.Reflection;

using AtariGo.Client.Models;
using AtariGo.Client.Services;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Client.ViewModels.Dialogs;

namespace AtariGo.Client.Tests.ViewModels;

[TestClass]
[TestCategory("Unit")]
[DoNotParallelize]
public sealed class MainViewModelTests
{
    private CultureInfo _culture = null!;
    private CultureInfo _uiCulture = null!;
    private CultureInfo? _defaultCulture;
    private CultureInfo? _defaultUiCulture;
    private CultureInfo? _resourceCulture;

    [TestInitialize]
    public void CaptureCulture()
    {
        _culture = CultureInfo.CurrentCulture;
        _uiCulture = CultureInfo.CurrentUICulture;
        _defaultCulture = CultureInfo.DefaultThreadCurrentCulture;
        _defaultUiCulture = CultureInfo.DefaultThreadCurrentUICulture;
        _resourceCulture = Client.Properties.Resources.Culture;
    }

    [TestCleanup]
    public void RestoreCulture()
    {
        CultureInfo.CurrentCulture = _culture;
        CultureInfo.CurrentUICulture = _uiCulture;
        CultureInfo.DefaultThreadCurrentCulture = _defaultCulture;
        CultureInfo.DefaultThreadCurrentUICulture = _defaultUiCulture;
        Client.Properties.Resources.Culture = _resourceCulture;
    }

    [TestMethod]
    [DataRow(true, true)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(false, false)]
    public void OpenOptionsDialog_SavedAudioOptions_PreservesIndependentSelections(
        bool musicEnabled, bool soundEffectsEnabled)
    {
        using MainViewModel model = CreateModel();
        (bool Music, bool Sounds)? applied = null;
        model.AudioOptionsChanged += (music, sounds) => applied = (music, sounds);
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = musicEnabled;
        dialog.IsSoundEffectsEnabled = soundEffectsEnabled;

        dialog.SaveAndCloseCommand.Execute(null);
        model.NavigateToMainMenu();
        model.OpenOptionsDialog();
        OptionsDialogViewModel reopened = GetOptions(model);

        Assert.AreEqual((musicEnabled, soundEffectsEnabled), applied);
        Assert.AreEqual(musicEnabled, reopened.IsMusicEnabled);
        Assert.AreEqual(soundEffectsEnabled, reopened.IsSoundEffectsEnabled);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void OpenOptionsDialog_UnsavedOrInvalidSelection_PreservesPreviousAudioOptions(
        bool invalidLanguage)
    {
        using MainViewModel model = CreateModel();
        model.SetAudioOptions(false, true);
        int changes = 0;
        model.AudioOptionsChanged += (_, _) => changes++;
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = true;
        dialog.IsSoundEffectsEnabled = false;
        if (invalidLanguage)
        {
            dialog.SelectedLanguage = "invalid";
            dialog.SaveAndCloseCommand.Execute(null);
            Assert.AreSame(dialog, model.CurrentDialogViewModel);
        }
        dialog.CloseCommand.Execute(null);
        model.OpenOptionsDialog();

        Assert.AreEqual(0, changes);
        Assert.IsFalse(GetOptions(model).IsMusicEnabled);
        Assert.IsTrue(GetOptions(model).IsSoundEffectsEnabled);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SaveOptions_AudioSelection_AppliesBeforeAnyRequiredLanguageChange(
        bool changeLanguage)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        using MainViewModel model = CreateModel();
        ViewModelBase screen = model.CurrentViewModel;
        var events = new List<string>();
        model.AudioOptionsChanged += (_, _) => events.Add("audio");
        model.LanguageChanged += () => events.Add("language");
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = false;
        dialog.SelectedLanguage = changeLanguage ? "Español" : "English";

        dialog.SaveAndCloseCommand.Execute(null);

        Assert.AreSame(screen, model.CurrentViewModel);
        Assert.IsNull(model.CurrentDialogViewModel);
        string[] expected = changeLanguage ? ["audio", "language"] : ["audio"];
        CollectionAssert.AreEqual(expected, events);
    }

    private static MainViewModel CreateModel()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        return new MainViewModel(new ClientSessionContext { IsGuest = true }, navigation);
    }

    private static OptionsDialogViewModel GetOptions(MainViewModel model)
    {
        Assert.IsInstanceOfType<OptionsDialogViewModel>(model.CurrentDialogViewModel);
        return (OptionsDialogViewModel)model.CurrentDialogViewModel;
    }
}
