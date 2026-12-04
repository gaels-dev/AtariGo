using System.Globalization;
using System.Reflection;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Client.ViewModels.Dialogs;

namespace AtariGo.Client.Tests.ViewModels;
public sealed partial class GameBoardViewModelTests
{
    [TestMethod]
    [DataRow("en", "close")]
    [DataRow("es", "cerrar")]
    [DataRow("de", "schließen")]
    public async Task RequestApplicationCloseAsync_SupportedCulture_RejectsClosingAsync(
        string culture,
        string expectedWord)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            StubGameSessionStream stream = new StubGameSessionStream();
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
            using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
            await WaitForTurnAsync(model);
            Task<bool> closing = model.RequestApplicationCloseAsync(CancellationToken.None);
            ConfirmActionDialogViewModel dialog = (ConfirmActionDialogViewModel)recorded.OpenedDialog!;
            bool translated = dialog.Message.Contains(
                expectedWord,
                StringComparison.OrdinalIgnoreCase);
            dialog.Close(false);
            Assert.IsFalse(await closing);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }


    [TestMethod]
    [DataRow("en", "close")]
    [DataRow("es", "cerrar")]
    [DataRow("de", "schließen")]
    public async Task RequestApplicationCloseAsync_SupportedCulture_AcceptsTranslatedAsync(
        string culture,
        string expectedWord)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            StubGameSessionStream stream = new StubGameSessionStream();
            INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
                );
            RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
            using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
            await WaitForTurnAsync(model);
            Task<bool> closing = model.RequestApplicationCloseAsync(CancellationToken.None);
            ConfirmActionDialogViewModel dialog = (ConfirmActionDialogViewModel)recorded.OpenedDialog!;
            bool translated = dialog.Message.Contains(
                expectedWord,
                StringComparison.OrdinalIgnoreCase);
            dialog.Close(false);
            _ = await closing;
            Assert.IsTrue(translated);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }


    [TestMethod]
    [DataRow("RejectsAllowed")]
    [DataRow("RejectsStreamIsDisposed")]
    [DataRow("RejectsSecond")]
    public async Task
        RequestApplicationCloseAsync_CancelledConfirmation_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitForTurnAsync(model);
        Task<bool> closing = model.RequestApplicationCloseAsync(CancellationToken.None);
        ConfirmActionDialogViewModel dialog = (ConfirmActionDialogViewModel)recorded.OpenedDialog!;
        dialog.CancelCommand.Execute(null);
        bool allowed = await closing;
        observations["RejectsAllowed"] = allowed;
        observations["RejectsStreamIsDisposed"] = stream.IsDisposed;
        Task<bool> second = model.RequestApplicationCloseAsync(CancellationToken.None);
        recorded.OpenedDialog!.Close(false);
        observations["RejectsSecond"] = await second;
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsStreamSentIsEmpty")]
    [DataRow("AcceptsModelCanSurrender")]
    [DataRow("AcceptsModelIsMyTurn")]
    public async Task
        RequestApplicationCloseAsync_CancelledConfirmation_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitForTurnAsync(model);
        Task<bool> closing = model.RequestApplicationCloseAsync(CancellationToken.None);
        ConfirmActionDialogViewModel dialog = (ConfirmActionDialogViewModel)recorded.OpenedDialog!;
        dialog.CancelCommand.Execute(null);
        bool allowed = await closing;
        observations["AcceptsStreamSentIsEmpty"] = stream.Sent.IsEmpty;
        observations["AcceptsModelCanSurrender"] = model.CanSurrender;
        observations["AcceptsModelIsMyTurn"] = model.IsMyTurn;
        Task<bool> second = model.RequestApplicationCloseAsync(CancellationToken.None);
        recorded.OpenedDialog!.Close(false);
        _ = await second;
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsAllowed")]
    [DataRow("AcceptsWaited")]
    [DataRow("AcceptsStreamIsCompleting")]
    public async Task RequestApplicationCloseAsync_Confirmed_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitForTurnAsync(model);
        Task<bool> closing = model.RequestApplicationCloseAsync(CancellationToken.None);
        recorded.OpenedDialog!.Close(true);
        bool HasSentSurrender()
        {
            return stream.Sent.Count == 1;
        }

        await WaitUntilAsync(HasSentSurrender);
        bool waited = !closing.IsCompleted && !stream.IsDisposed;
        stream.Publish(AcceptSurrender(stream));
        bool allowed = await closing.WaitAsync(TimeSpan.FromSeconds(5));
        observations["AcceptsAllowed"] = allowed;
        observations["AcceptsWaited"] = waited;
        observations["AcceptsStreamIsCompleting"] = stream.IsCompleting;
        _ = recorded.Calls.Contains(nameof(INavigationService.NavigateToMainMenu));
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("RejectsStreamWasCancelledBeforeCompletion")]
    [DataRow("RejectsModelCanLeaveGame")]
    [DataRow("RejectsContainsNameofINavigationServiceNavigateToMainMenu")]
    public async Task RequestApplicationCloseAsync_Confirmed_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitForTurnAsync(model);
        Task<bool> closing = model.RequestApplicationCloseAsync(CancellationToken.None);
        recorded.OpenedDialog!.Close(true);
        bool HasSentSurrender()
        {
            return stream.Sent.Count == 1;
        }

        await WaitUntilAsync(HasSentSurrender);
        bool waited = !closing.IsCompleted && !stream.IsDisposed;
        stream.Publish(AcceptSurrender(stream));
        bool allowed = await closing.WaitAsync(TimeSpan.FromSeconds(5));
        observations["RejectsStreamWasCancelledBeforeCompletion"] = stream.WasCancelledBeforeCompletion;
        observations["RejectsModelCanLeaveGame"] = model.CanLeaveGame;
        observations["RejectsContainsNameofINavigationServiceNavigateToMainMenu"] = recorded.Calls.Contains(
            nameof(INavigationService.NavigateToMainMenu));
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsAllowed")]
    [DataRow("AcceptsStreamSentIsEmpty")]
    [DataRow("AcceptsStreamIsCompleting")]
    public async Task
        RequestApplicationCloseAsync_GameFinishesDuringPrompt_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        using GameBoardViewModel model = CreateModel(stream);
        await WaitForTurnAsync(model);
        Task<bool> closing = model.RequestApplicationCloseAsync(CancellationToken.None);
        stream.Publish(FinishedGame());
        bool allowed = await closing.WaitAsync(TimeSpan.FromSeconds(5));
        bool? actualObservation = observationName switch
        {
            "AcceptsAllowed" => allowed,
            "AcceptsStreamSentIsEmpty" => stream.Sent.IsEmpty,
            "AcceptsStreamIsCompleting" => stream.IsCompleting,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("AcceptsAllowed")]
    [DataRow("AcceptsStreamSentIsEmpty")]
    [DataRow("AcceptsStreamIsCompleting")]
    public async Task RequestApplicationCloseAsync_AlreadyFinished_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitForTurnAsync(model);
        stream.Publish(FinishedGame());
        bool IsGameOverDialogOpen()
        {
            return recorded.OpenedDialog is GameOverDialogViewModel;
        }

        await WaitUntilAsync(IsGameOverDialogOpen);
        DialogViewModelBase previous = recorded.OpenedDialog!;
        bool allowed = await model.RequestApplicationCloseAsync(CancellationToken.None);
        bool? actualObservation = observationName switch
        {
            "AcceptsAllowed" => allowed,
            "AcceptsStreamSentIsEmpty" => stream.Sent.IsEmpty,
            "AcceptsStreamIsCompleting" => stream.IsCompleting,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task RequestApplicationCloseAsync_AlreadyFinished_KeepsRecordedOpenedDialogAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using GameBoardViewModel model = CreateModel(stream, navigation: navigation);
        await WaitForTurnAsync(model);
        stream.Publish(FinishedGame());
        bool IsGameOverDialogOpen()
        {
            return recorded.OpenedDialog is GameOverDialogViewModel;
        }

        await WaitUntilAsync(IsGameOverDialogOpen);
        DialogViewModelBase previous = recorded.OpenedDialog!;
        bool allowed = await model.RequestApplicationCloseAsync(CancellationToken.None);
        Assert.AreSame(previous, recorded.OpenedDialog);
    }


    [TestMethod]
    [DataRow("RejectsClosing")]
    [DataRow("RejectsStreamIsDisposed")]
    public async Task RequestApplicationCloseAsync_MainViewModel_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using MainViewModel main = new MainViewModel(
            new ClientSessionContext { IsGuest = true, PlayerName = "Guest" },
            navigation);
        GameBoardViewModel game = CreateModel(stream, navigation: navigation);
        main.CurrentViewModel = game;
        await WaitForTurnAsync(game);
        Task<bool> closing = main.RequestApplicationCloseAsync(CancellationToken.None);
        recorded.OpenedDialog!.Close(false);
        observations["RejectsClosing"] = await closing;
        observations["RejectsStreamIsDisposed"] = stream.IsDisposed;
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public async Task RequestApplicationCloseAsync_MainViewModel_KeepsMainCurrentViewModelAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using MainViewModel main = new MainViewModel(
            new ClientSessionContext { IsGuest = true, PlayerName = "Guest" },
            navigation);
        GameBoardViewModel game = CreateModel(stream, navigation: navigation);
        main.CurrentViewModel = game;
        await WaitForTurnAsync(game);
        Task<bool> closing = main.RequestApplicationCloseAsync(CancellationToken.None);
        recorded.OpenedDialog!.Close(false);
        _ = await closing;
        Assert.AreSame(game, main.CurrentViewModel);
    }


    [TestMethod]
    public async Task RequestApplicationCloseAsync_MainViewModel_AcceptsGameCanSurrenderAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        using MainViewModel main = new MainViewModel(
            new ClientSessionContext { IsGuest = true, PlayerName = "Guest" },
            navigation);
        GameBoardViewModel game = CreateModel(stream, navigation: navigation);
        main.CurrentViewModel = game;
        await WaitForTurnAsync(game);
        Task<bool> closing = main.RequestApplicationCloseAsync(CancellationToken.None);
        recorded.OpenedDialog!.Close(false);
        _ = await closing;
        Assert.IsTrue(game.CanSurrender);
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