using System.Globalization;
using System.Reflection;

using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Client.Shell.ViewModels;
using AtariGo.Client.Tests.Features.Games.Services;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Tests.Shell.Support;

namespace AtariGo.Client.Tests.Features.Games.ViewModels;

public sealed partial class GameBoardViewModelTests
{
    private const int SingleEvent = 1;
    private const int CloseTimeoutSeconds = 5;
    private const string ApplicationExitGuestName = "Guest";

    [TestMethod]
    [DataRow("en")]
    [DataRow("es")]
    [DataRow("de")]
    public async Task RequestApplicationCloseAsync_SupportedCulture_ReturnsFalseOnCancelAsync(
        string culture)
    {
        (bool allowed, _) = await RunLocalizedCloseAsync(culture, string.Empty);

        Assert.IsFalse(allowed);
    }

    [TestMethod]
    [DataRow("en", "close")]
    [DataRow("es", "cerrar")]
    [DataRow("de", "schließen")]
    public async Task RequestApplicationCloseAsync_SupportedCulture_LocalizesConfirmationAsync(
        string culture,
        string expectedWord)
    {
        (_, bool translated) = await RunLocalizedCloseAsync(culture, expectedWord);

        Assert.IsTrue(translated);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_CancelledConfirmation_ReturnsFalseAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        bool allowed = await RunCancelledCloseAsync(model, recorded);

        Assert.IsFalse(allowed);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_CancelledConfirmation_DoesNotDisposeStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await RunCancelledCloseAsync(model, recorded);

        Assert.IsFalse(stream.IsDisposed);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_CancelledConfirmation_LeavesStreamEmptyAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await RunCancelledCloseAsync(model, recorded);

        Assert.IsTrue(stream.Sent.IsEmpty);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_CancelledConfirmation_KeepsCanSurrenderAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await RunCancelledCloseAsync(model, recorded);

        Assert.IsTrue(model.CanSurrender);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_CancelledConfirmation_KeepsPlayerTurnAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await RunCancelledCloseAsync(model, recorded);

        Assert.IsTrue(model.IsMyTurn);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_CancelledAgain_ReturnsFalseOnSecondPromptAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await RunCancelledCloseAsync(model, recorded);

        Task<bool> second = model.RequestApplicationCloseAsync(CancellationToken.None);
        recorded.OpenedDialog!.Close(false);

        Assert.IsFalse(await second);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_Confirmed_ReturnsTrueAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        (bool allowed, _) = await RunConfirmedCloseAsync(model, stream, recorded);

        Assert.IsTrue(allowed);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_Confirmed_WaitsForServerAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        (_, bool waited) = await RunConfirmedCloseAsync(model, stream, recorded);

        Assert.IsTrue(waited);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_Confirmed_CompletesStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await RunConfirmedCloseAsync(model, stream, recorded);

        Assert.IsTrue(stream.IsCompleting);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_Confirmed_DoesNotCancelBeforeCompletionAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await RunConfirmedCloseAsync(model, stream, recorded);

        Assert.IsFalse(stream.WasCancelledBeforeCompletion);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_Confirmed_DisablesLeaveGameAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await RunConfirmedCloseAsync(model, stream, recorded);

        Assert.IsFalse(model.CanLeaveGame);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_Confirmed_DoesNotNavigateToMainMenuAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await RunConfirmedCloseAsync(model, stream, recorded);

        Assert.IsFalse(recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu)));
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_GameFinishesDuringPrompt_ReturnsTrueAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        bool allowed = await RunFinishedDuringPromptAsync(model, stream);

        Assert.IsTrue(allowed);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_GameFinishesDuringPrompt_DoesNotSurrenderAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await RunFinishedDuringPromptAsync(model, stream);

        Assert.IsTrue(stream.Sent.IsEmpty);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_GameFinishesDuringPrompt_CompletesStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await RunFinishedDuringPromptAsync(model, stream);

        Assert.IsTrue(stream.IsCompleting);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_AlreadyFinished_ReturnsTrueAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        (bool allowed, _) = await RunAlreadyFinishedCloseAsync(model, stream, recorded);

        Assert.IsTrue(allowed);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_AlreadyFinished_DoesNotAskAgainAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        (_, DialogViewModelBase previous) =
            await RunAlreadyFinishedCloseAsync(model, stream, recorded);

        Assert.AreSame(previous, recorded.OpenedDialog);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_AlreadyFinished_DoesNotSurrenderAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await RunAlreadyFinishedCloseAsync(model, stream, recorded);

        Assert.IsTrue(stream.Sent.IsEmpty);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_AlreadyFinished_CompletesStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await RunAlreadyFinishedCloseAsync(model, stream, recorded);

        Assert.IsTrue(stream.IsCompleting);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_MainViewModel_ReturnsFalseOnCancelAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using MainViewModel main = CreateGuestMain(navigation);
        GameBoardViewModel game = CreateModel(stream, navigation: navigation);
        bool allowed = await RunMainViewModelCancelAsync(main, game, recorded);

        Assert.IsFalse(allowed);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_MainViewModel_KeepsGameViewModelAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using MainViewModel main = CreateGuestMain(navigation);
        GameBoardViewModel game = CreateModel(stream, navigation: navigation);
        await RunMainViewModelCancelAsync(main, game, recorded);

        Assert.AreSame(game, main.CurrentViewModel);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_MainViewModel_DoesNotDisposeStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using MainViewModel main = CreateGuestMain(navigation);
        GameBoardViewModel game = CreateModel(stream, navigation: navigation);
        await RunMainViewModelCancelAsync(main, game, recorded);

        Assert.IsFalse(stream.IsDisposed);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_MainViewModel_KeepsCanSurrenderAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = CreateNavigation();
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using MainViewModel main = CreateGuestMain(navigation);
        GameBoardViewModel game = CreateModel(stream, navigation: navigation);
        await RunMainViewModelCancelAsync(main, game, recorded);

        Assert.IsTrue(game.CanSurrender);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_ReplacedConfirmation_DoesNotAuthorizeExitAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            DialogHostingNavigationProxy>();
        using MainViewModel host = CreateHostedMain(navigation);
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        host.CurrentViewModel = model;
        await WaitForTurnAsync(model);
        Task<bool> closing = model.RequestApplicationCloseAsync(CancellationToken.None);

        host.OpenDialog(new OptionsDialogViewModel());
        bool allowed = await closing.WaitAsync(TimeSpan.FromSeconds(CloseTimeoutSeconds));

        Assert.IsFalse(allowed);
    }

    [TestMethod]
    public async Task SurrenderCommand_ReplacedConfirmation_IgnoresLateConfirmationAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            DialogHostingNavigationProxy>();
        using MainViewModel host = CreateHostedMain(navigation);
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        host.CurrentViewModel = model;
        await WaitForTurnAsync(model);
        model.SurrenderCommand.Execute(null);
        ConfirmActionDialogViewModel confirmation =
            (ConfirmActionDialogViewModel)host.CurrentDialogViewModel!;

        host.OpenDialog(new OptionsDialogViewModel());
        confirmation.ConfirmCommand.Execute(null);

        Assert.IsTrue(stream.Sent.IsEmpty);
    }

    [TestMethod]
    public async Task RequestApplicationCloseAsync_HostedPrompt_GameEndStillAuthorizesExitAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            DialogHostingNavigationProxy>();
        using MainViewModel host = CreateHostedMain(navigation);
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        host.CurrentViewModel = model;
        await WaitForTurnAsync(model);
        Task<bool> closing = model.RequestApplicationCloseAsync(CancellationToken.None);

        stream.Publish(FinishedGame());
        bool allowed = await closing.WaitAsync(TimeSpan.FromSeconds(CloseTimeoutSeconds));

        Assert.IsTrue(allowed);
    }

    private static INavigationService CreateNavigation()
    {
        return DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
    }

    private static MainViewModel CreateGuestMain(INavigationService navigation)
    {
        return new MainViewModel(
            new ClientSessionContext { IsGuest = true, PlayerName = ApplicationExitGuestName },
            navigation,
            new StubMainWindowComponentFactory());
    }

    private static MainViewModel CreateHostedMain(INavigationService navigation)
    {
        MainViewModel host = new MainViewModel(
            new ClientSessionContext { IsGuest = true },
            navigation,
            new StubMainWindowComponentFactory());
        ((DialogHostingNavigationProxy)navigation).Host = host;
        return host;
    }

    private static async Task<(bool Allowed, bool Translated)> RunLocalizedCloseAsync(
        string culture,
        string expectedWord)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            StubGameSessionStream stream = new StubGameSessionStream();
            INavigationService navigation = CreateNavigation();
            RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
            using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
            await WaitForTurnAsync(model);

            Task<bool> closing = model.RequestApplicationCloseAsync(CancellationToken.None);
            ConfirmActionDialogViewModel dialog =
                (ConfirmActionDialogViewModel)recorded.OpenedDialog!;
            bool translated = dialog.Message.Contains(
                expectedWord,
                StringComparison.OrdinalIgnoreCase);
            dialog.Close(false);

            return (await closing, translated);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    private static async Task<bool> RunCancelledCloseAsync(
        GameBoardViewModel model,
        RecordingNavigationProxy recorded)
    {
        await WaitForTurnAsync(model);
        Task<bool> closing = model.RequestApplicationCloseAsync(CancellationToken.None);
        ConfirmActionDialogViewModel dialog =
            (ConfirmActionDialogViewModel)recorded.OpenedDialog!;
        dialog.CancelCommand.Execute(null);
        return await closing;
    }

    private static async Task<(bool Allowed, bool Waited)> RunConfirmedCloseAsync(
        GameBoardViewModel model,
        StubGameSessionStream stream,
        RecordingNavigationProxy recorded)
    {
        await WaitForTurnAsync(model);
        Task<bool> closing = model.RequestApplicationCloseAsync(CancellationToken.None);
        recorded.OpenedDialog!.Close(true);
        bool HasSentSurrender()
        {
            return stream.Sent.Count == SingleEvent;
        }
        await WaitUntilAsync(HasSentSurrender);
        bool waited = !closing.IsCompleted && !stream.IsDisposed;
        stream.Publish(AcceptSurrender(stream));
        bool allowed = await closing.WaitAsync(TimeSpan.FromSeconds(CloseTimeoutSeconds));
        return (allowed, waited);
    }

    private static async Task<bool> RunFinishedDuringPromptAsync(
        GameBoardViewModel model,
        StubGameSessionStream stream)
    {
        await WaitForTurnAsync(model);
        Task<bool> closing = model.RequestApplicationCloseAsync(CancellationToken.None);
        stream.Publish(FinishedGame());
        return await closing.WaitAsync(TimeSpan.FromSeconds(CloseTimeoutSeconds));
    }

    private static async Task<(bool Allowed, DialogViewModelBase Previous)>
        RunAlreadyFinishedCloseAsync(
            GameBoardViewModel model,
            StubGameSessionStream stream,
            RecordingNavigationProxy recorded)
    {
        await WaitForTurnAsync(model);
        stream.Publish(FinishedGame());
        bool IsGameOverDialogOpen()
        {
            return recorded.OpenedDialog is GameOverDialogViewModel;
        }
        await WaitUntilAsync(IsGameOverDialogOpen);
        DialogViewModelBase previous = recorded.OpenedDialog!;
        bool allowed = await model.RequestApplicationCloseAsync(CancellationToken.None);
        return (allowed, previous);
    }

    private static async Task<bool> RunMainViewModelCancelAsync(
        MainViewModel main,
        GameBoardViewModel game,
        RecordingNavigationProxy recorded)
    {
        main.CurrentViewModel = game;
        await WaitForTurnAsync(game);
        Task<bool> closing = main.RequestApplicationCloseAsync(CancellationToken.None);
        recorded.OpenedDialog!.Close(false);
        return await closing;
    }

    private static Task WaitForTurnAsync(GameBoardViewModel model)
    {
        bool HasTurn()
        {
            return model.IsMyTurn;
        }
        return WaitUntilAsync(HasTurn);
    }
}
