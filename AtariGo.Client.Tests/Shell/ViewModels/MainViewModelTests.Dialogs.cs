using System.Globalization;

using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Client.Shell.ViewModels;

namespace AtariGo.Client.Tests.Shell.ViewModels;

public sealed partial class MainViewModelTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SaveOptions_RemovedDialog_DoesNotApplySettings(bool disposeModel)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        using MainViewModel model = CreateModel();
        model.OpenOptionsDialog();
        OptionsDialogViewModel options = (OptionsDialogViewModel)model.CurrentDialogViewModel!;
        options.IsMusicEnabled = false;
        options.SelectedLanguage = "Español";
        List<string> changes = new List<string>();
        model.AudioOptionsChanged += (_, _) => changes.Add("audio");
        model.LanguageChanged += () => changes.Add("language");
        if (disposeModel)
        {
            model.Dispose();
        }
        else
        {
            model.OpenDialog(new ConfirmActionDialogViewModel("Confirmation", "Continue?"));
        }

        options.SaveAndCloseCommand.Execute(null);

        Assert.HasCount(0, changes);
    }

    [TestMethod]
    public void SaveOptions_ReplacedDialog_DoesNotCloseReplacement()
    {
        using MainViewModel model = CreateModel();
        model.OpenOptionsDialog();
        OptionsDialogViewModel options = (OptionsDialogViewModel)model.CurrentDialogViewModel!;
        ConfirmActionDialogViewModel replacement = new ConfirmActionDialogViewModel(
            "Confirmation", "Continue?");
        model.OpenDialog(replacement);

        options.SaveAndCloseCommand.Execute(null);

        Assert.AreSame(replacement, model.CurrentDialogViewModel);
    }

    [TestMethod]
    public void CloseDialog_CallbackOpensReplacement_DoesNotCloseReplacement()
    {
        using MainViewModel model = CreateModel();
        ConfirmActionDialogViewModel first = new ConfirmActionDialogViewModel(
            "First", "Continue?");
        ConfirmActionDialogViewModel replacement = new ConfirmActionDialogViewModel(
            "Second", "Continue?");
        first.DialogClosed += _ => model.OpenDialog(replacement);
        model.OpenDialog(first);

        first.Close(false);

        Assert.AreSame(replacement, model.CurrentDialogViewModel);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void OpenDialog_DisposedModel_DoesNotDisplayDialog(bool openOptions)
    {
        using MainViewModel model = CreateModel();
        model.Dispose();

        if (openOptions)
        {
            model.OpenOptionsDialog();
        }
        else
        {
            model.OpenDialog(new ConfirmActionDialogViewModel("Confirmation", "Continue?"));
        }

        Assert.IsNull(model.CurrentDialogViewModel);
    }

    [TestMethod]
    public void OpenDialog_DisposedModel_ReleasesIncomingDialog()
    {
        using MainViewModel model = CreateModel();
        DisposableDialogViewModel dialog = new DisposableDialogViewModel();
        model.Dispose();

        model.OpenDialog(dialog);

        Assert.AreEqual(1, dialog.DisposeCalls);
    }

    [TestMethod]
    public void OpenDialog_SameActiveDialog_DoesNotDisposeIt()
    {
        using MainViewModel model = CreateModel();
        DisposableDialogViewModel dialog = new DisposableDialogViewModel();
        model.OpenDialog(dialog);

        model.OpenDialog(dialog);

        Assert.AreEqual(0, dialog.DisposeCalls);
    }

    [TestMethod]
    public void CloseDialog_RepeatedClosure_ReleasesDialogOnce()
    {
        using MainViewModel model = CreateModel();
        DisposableDialogViewModel dialog = new DisposableDialogViewModel();
        model.OpenDialog(dialog);

        model.CloseDialog();
        model.CloseDialog();

        Assert.AreEqual(1, dialog.DisposeCalls);
    }

    [TestMethod]
    public void Dispose_ActiveDialog_ReleasesDialog()
    {
        using MainViewModel model = CreateModel();
        DisposableDialogViewModel dialog = new DisposableDialogViewModel();
        model.OpenDialog(dialog);

        model.Dispose();

        Assert.AreEqual(1, dialog.DisposeCalls);
    }

    [TestMethod]
    public void OpenDialog_ReplacingConfirmation_ReportsNotConfirmed()
    {
        using MainViewModel model = CreateModel();
        ConfirmActionDialogViewModel confirmation = new ConfirmActionDialogViewModel(
            "Confirmation", "Continue?");
        List<bool?> responses = new List<bool?>();
        confirmation.DialogClosed += responses.Add;
        model.OpenDialog(confirmation);

        model.OpenDialog(new OptionsDialogViewModel());

        CollectionAssert.AreEqual(new bool?[] { false }, responses);
    }

    [TestMethod]
    public void OpenDialog_ReplacingResultDialog_DoesNotPublishResponse()
    {
        using MainViewModel model = CreateModel();
        GameOverDialogViewModel resultDialog = new GameOverDialogViewModel(
            "Result", "Game finished.", "Continue");
        int responses = 0;
        resultDialog.DialogClosed += _ => responses++;
        model.OpenDialog(resultDialog);

        model.OpenDialog(new OptionsDialogViewModel());

        Assert.AreEqual(0, responses);
    }

    [TestMethod]
    public void OpenDialog_DiscardCallbackOpensAnotherDialog_PreservesNewestDialog()
    {
        using MainViewModel model = CreateModel();
        ConfirmActionDialogViewModel first = new ConfirmActionDialogViewModel(
            "First", "Continue?");
        OptionsDialogViewModel newest = new OptionsDialogViewModel();
        first.DialogClosed += _ => model.OpenDialog(newest);
        model.OpenDialog(first);

        model.OpenDialog(new ConfirmActionDialogViewModel("Second", "Continue?"));

        Assert.AreSame(newest, model.CurrentDialogViewModel);
    }

    private sealed class DisposableDialogViewModel : DialogViewModelBase, IDisposable
    {
        public DisposableDialogViewModel() : base("Disposable dialog")
        {
        }

        public int DisposeCalls { get; private set; }

        public void Dispose()
        {
            DisposeCalls++;
        }
    }
}