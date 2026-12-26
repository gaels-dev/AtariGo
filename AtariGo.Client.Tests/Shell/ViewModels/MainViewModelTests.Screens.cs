using System.Reflection;

using AtariGo.Client.Features.Lobby.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Shell.ViewModels;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Tests.Shell.Support;

namespace AtariGo.Client.Tests.Shell.ViewModels;

public sealed partial class MainViewModelTests
{
    [TestMethod]
    public void CurrentViewModel_DisposedModel_KeepsPreviousScreen()
    {
        // Arrange
        using MainViewModel model = CreateModel();
        ViewModelBase previous = model.CurrentViewModel;
        DisposableScreenViewModel rejected = new DisposableScreenViewModel();
        model.Dispose();

        // Act
        model.CurrentViewModel = rejected;

        // Assert
        Assert.AreSame(previous, model.CurrentViewModel);
    }

    [TestMethod]
    public void CurrentViewModel_DisposedModel_ReleasesRejectedScreenOnce()
    {
        // Arrange
        using MainViewModel model = CreateModel();
        DisposableScreenViewModel rejected = new DisposableScreenViewModel();
        model.Dispose();

        // Act
        model.CurrentViewModel = rejected;
        model.Dispose();

        // Assert
        Assert.AreEqual(1, rejected.DisposeCalls);
    }

    [TestMethod]
    public void CurrentViewModel_DisposedModel_DoesNotPublishScreenChange()
    {
        // Arrange
        using MainViewModel model = CreateModel();
        model.Dispose();
        List<string?> changes = new List<string?>();
        model.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        // Act
        model.CurrentViewModel = new DisposableScreenViewModel();

        // Assert
        Assert.HasCount(0, changes);
    }

    [TestMethod]
    public void CurrentViewModel_PreviousScreenAfterDisposal_DoesNotDisposeItAgain()
    {
        // Arrange
        using MainViewModel model = CreateModel();
        DisposableScreenViewModel screen = new DisposableScreenViewModel();
        model.CurrentViewModel = screen;
        model.Dispose();

        // Act
        model.CurrentViewModel = screen;

        // Assert
        Assert.AreEqual(1, screen.DisposeCalls);
    }

    [TestMethod]
    public void CurrentViewModel_ActiveModel_ReleasesReplacedScreen()
    {
        // Arrange
        using MainViewModel model = CreateModel();
        DisposableScreenViewModel previous = new DisposableScreenViewModel();
        model.CurrentViewModel = previous;

        // Act
        model.CurrentViewModel = new DisposableScreenViewModel();

        // Assert
        Assert.AreEqual(1, previous.DisposeCalls);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void NavigateToMainMenu_DisposedModel_DoesNotReplaceScreen(bool isGuest)
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        var recorder = (RecordingNavigationProxy)navigation;
        recorder.RegisteredLobbyFactory = context => new RegisteredPlayerLobbyViewModel(
            navigation, new PendingLeaderboardClient(), context);
        using MainViewModel model = new MainViewModel(new ClientSessionContext
        {
            IsGuest = isGuest,
            PlayerName = "PlayerOne"
        }, navigation, new StubMainWindowComponentFactory());
        ViewModelBase previous = model.CurrentViewModel;
        model.Dispose();

        // Act
        model.NavigateToMainMenu();

        // Assert
        Assert.AreSame(previous, model.CurrentViewModel);
    }

    [TestMethod]
    public void NavigateToMainMenu_DisposedModel_DoesNotCreateRegisteredLobby()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using MainViewModel model = CreateRegisteredModel(navigation, new RecordingSessionClient());
        var recorder = (RecordingNavigationProxy)navigation;
        int initialCreations = recorder.Calls.Count(
            call => call == nameof(INavigationService.CreateRegisteredLobby));
        model.Dispose();

        // Act
        model.NavigateToMainMenu();

        // Assert
        Assert.AreEqual(initialCreations, recorder.Calls.Count(
            call => call == nameof(INavigationService.CreateRegisteredLobby)));
    }

    private sealed class DisposableScreenViewModel : ViewModelBase, IDisposable
    {
        public int DisposeCalls { get; private set; }

        public void Dispose()
        {
            DisposeCalls++;
        }
    }
}
