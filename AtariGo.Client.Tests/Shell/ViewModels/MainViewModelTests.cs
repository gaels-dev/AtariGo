using System.Globalization;
using System.Reflection;

using AtariGo.Client.Features.Lobby.Models;
using AtariGo.Client.Features.Lobby.ViewModels;
using AtariGo.Client.Shell.ViewModels;
using AtariGo.Client.Tests.Shell.Support;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Client.Tests.Features.Rooms.Support;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Features.Leaderboard.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Features.Sessions.Services;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Shell.ViewModels;

[TestClass]
[TestCategory("Unit")]
[DoNotParallelize]
public sealed partial class MainViewModelTests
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
    public void Constructor_MissingNavigation_RejectsDependency()
    {
        // Arrange
        ClientSessionContext sessionContext = new ClientSessionContext { IsGuest = true };
        ArgumentNullException? failure = null;

        // Act
        try
        {
            using MainViewModel model = new MainViewModel(sessionContext, null!,
                new StubMainWindowComponentFactory());
        }
        catch (ArgumentNullException exception)
        {
            failure = exception;
        }

        // Assert
        Assert.AreEqual("navigationService", failure?.ParamName);
    }

    [TestMethod]
    public void Constructor_RegisteredSessionWithoutConnection_RejectsDependency()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        ClientSessionContext sessionContext = new ClientSessionContext
        {
            PlayerName = "PlayerOne",
            SessionToken = "session-token"
        };
        ArgumentNullException? failure = null;

        // Act
        try
        {
            using MainViewModel model = new MainViewModel(sessionContext, navigation,
                new StubMainWindowComponentFactory());
        }
        catch (ArgumentNullException exception)
        {
            failure = exception;
        }

        // Assert
        Assert.AreEqual("sessionConnection", failure?.ParamName);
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

    [TestMethod]
    public async Task NavigateToMainMenu_RegisteredLobby_LoadsAndCancelsReplacedRequestsAsync()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var leaderboard = new PendingLeaderboardClient();
        var recorder = (RecordingNavigationProxy)navigation;
        recorder.RegisteredLobbyFactory = context =>
            new RegisteredPlayerLobbyViewModel(navigation, leaderboard, context);
        var session = new ClientSessionContext { PlayerName = "PlayerOne" };
        using var original = new MainViewModel(session, navigation,
            new StubMainWindowComponentFactory());
        var firstLobby = (RegisteredPlayerLobbyViewModel)original.CurrentViewModel;
        Task firstLoad = firstLobby.InitializeAsync();

        // Act
        original.NavigateToMainMenu();
        var secondLobby = (RegisteredPlayerLobbyViewModel)original.CurrentViewModel;
        Task secondLoad = secondLobby.InitializeAsync();
        original.Dispose();
        using var replacement = new MainViewModel(session, navigation,
            new StubMainWindowComponentFactory());
        var thirdLobby = (RegisteredPlayerLobbyViewModel)replacement.CurrentViewModel;
        Task thirdLoad = thirdLobby.InitializeAsync();
        var response = new GetTopPlayersResponse();
        response.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });
        leaderboard.Response.SetResult(response);
        await Task.WhenAll(firstLoad, secondLoad, thirdLoad).WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.AreNotSame(firstLobby, secondLobby);
        Assert.HasCount(3, leaderboard.RequestTokens);
        Assert.IsTrue(leaderboard.RequestTokens[0].IsCancellationRequested);
        Assert.IsTrue(leaderboard.RequestTokens[1].IsCancellationRequested);
        Assert.IsFalse(leaderboard.RequestTokens[2].IsCancellationRequested);
        Assert.AreEqual("TopPlayer", thirdLobby.LeaderboardEntries.Single().UserName);
    }

    [TestMethod]
    public void UpdatePlayerProfile_RegisteredLobby_UsesUpdatedNameAndAvatar()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var recorder = (RecordingNavigationProxy)navigation;
        recorder.RegisteredLobbyFactory = context =>
            new RegisteredPlayerLobbyViewModel(navigation,
                new PendingLeaderboardClient(), context);
        using var model = new MainViewModel(
            new ClientSessionContext { PlayerName = "Original" }, navigation,
            new StubMainWindowComponentFactory());
        var updatedProfile = new UserProfile
        {
            UserName = "UpdatedPlayer",
            AvatarId = 7
        };

        // Act
        model.UpdatePlayerProfile(updatedProfile);
        model.NavigateToMainMenu();

        // Assert
        var lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;
        Assert.AreEqual("UpdatedPlayer", model.PlayerName);
        Assert.AreEqual(7, model.PlayerAvatarId);
        Assert.AreEqual("UpdatedPlayer", lobby.PlayerName);
        Assert.AreEqual(7, lobby.PlayerAvatarId);
    }

    [TestMethod]
    public void OpenDialog_ReplacingAndClosingDialog_UpdatesVisibility()
    {
        // Arrange
        using MainViewModel model = CreateModel();
        var firstDialog = new OptionsDialogViewModel();
        var secondDialog = new OptionsDialogViewModel();
        var changedProperties = new List<string?>();
        model.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        // Act
        model.OpenDialog(firstDialog);
        model.OpenDialog(secondDialog);
        firstDialog.Close();

        // Assert
        Assert.AreSame(secondDialog, model.CurrentDialogViewModel);
        Assert.IsTrue(model.IsDialogVisible);
        Assert.AreEqual(3, changedProperties.Count(
            name => name == nameof(MainViewModel.IsDialogVisible)));

        // Act
        secondDialog.Close();

        // Assert
        Assert.IsNull(model.CurrentDialogViewModel);
        Assert.IsFalse(model.IsDialogVisible);
        Assert.AreEqual(4, changedProperties.Count(
            name => name == nameof(MainViewModel.IsDialogVisible)));
    }

    [TestMethod]
    public async Task SignOutAsync_ActiveSession_CancelsRealtimeBeforeLogoutAsync()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var recorder = (RecordingNavigationProxy)navigation;
        var sessionClient = new RecordingSessionClient();
        RegisteredLobbyContext? lobbyContext = null;
        recorder.RegisteredLobbyFactory = context =>
        {
            lobbyContext = context;
            return new RegisteredPlayerLobbyViewModel(navigation,
                new PendingLeaderboardClient(), context);
        };
        using var model = new MainViewModel(
            new ClientSessionContext
            {
                PlayerName = "PlayerOne",
                SessionToken = "session-token"
            }, navigation, new StubMainWindowComponentFactory
            {
                SessionClient = sessionClient,
                RoomInvitations = new RoomInvitationsViewModel(navigation,
                    new StubRoomInvitationsClient(), new RoomInvitationsNavigationContext(
                        RoomInvitationsNavigationContext.IncomingRoomId))
            });
        Assert.IsNotNull(lobbyContext);
        Assert.IsNotNull(lobbyContext.SignOutAsync);

        // Act
        await lobbyContext.SignOutAsync().WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.IsTrue(sessionClient.RealtimeToken.IsCancellationRequested);
        Assert.IsTrue(sessionClient.LogoutCalled);
        Assert.IsTrue(sessionClient.RealtimeWasCancelledAtLogout);
        CollectionAssert.Contains(recorder.Calls.ToList(),
            nameof(INavigationService.SignOut));
    }

    [TestMethod]
    public void Constructor_LobbyCreationFails_ReleasesIncomingInvitations()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        recorder.RegisteredLobbyFactory = _ =>
            throw new InvalidOperationException("Lobby creation failed.");
        using RoomInvitationsViewModel invitations = new RoomInvitationsViewModel(navigation,
            new StubRoomInvitationsClient(), new RoomInvitationsNavigationContext(
                RoomInvitationsNavigationContext.IncomingRoomId));
        StubMainWindowComponentFactory components = new StubMainWindowComponentFactory
        {
            SessionClient = new RecordingSessionClient(),
            RoomInvitations = invitations
        };
        ClientSessionContext sessionContext = new ClientSessionContext
        {
            PlayerName = "PlayerOne",
            SessionToken = "session-token"
        };

        // Act
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            new MainViewModel(sessionContext, navigation, components));

        // Assert
        Assert.IsFalse(invitations.CanInteract);
    }

    [TestMethod]
    public void Dispose_GuestWindow_DoesNotRevokeIdentity()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubGuestIdentityClient identityClient = new StubGuestIdentityClient();
        StubMainWindowComponentFactory components = new StubMainWindowComponentFactory
        {
            GuestIdentityClient = identityClient
        };
        using MainViewModel model = new MainViewModel(new ClientSessionContext
        {
            IsGuest = true,
            GuestCredential = "existing-credential"
        }, navigation, components);

        // Act
        model.Dispose();

        // Assert
        Assert.IsNull(identityClient.RevokedCredential);
    }

    [TestMethod]
    public async Task RevokeGuestIdentityAsync_DisposedWindow_UsesExistingCredentialAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubGuestIdentityClient identityClient = new StubGuestIdentityClient();
        StubMainWindowComponentFactory components = new StubMainWindowComponentFactory
        {
            GuestIdentityClient = identityClient
        };
        using MainViewModel model = new MainViewModel(new ClientSessionContext
        {
            IsGuest = true,
            GuestCredential = "existing-credential"
        }, navigation, components);
        model.Dispose();

        // Act
        await model.RevokeGuestIdentityAsync();

        // Assert
        Assert.AreEqual("existing-credential", identityClient.RevokedCredential);
    }

    private static MainViewModel CreateModel()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        return new MainViewModel(new ClientSessionContext { IsGuest = true }, navigation,
            new StubMainWindowComponentFactory());
    }

    private static OptionsDialogViewModel GetOptions(MainViewModel model)
    {
        Assert.IsInstanceOfType<OptionsDialogViewModel>(model.CurrentDialogViewModel);
        return (OptionsDialogViewModel)model.CurrentDialogViewModel;
    }

    private sealed class PendingLeaderboardClient : ILeaderboardClient
    {
        public List<CancellationToken> RequestTokens { get; } = new();

        public TaskCompletionSource<GetTopPlayersResponse> Response { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<GetTopPlayersResponse> GetTopPlayersAsync(int limit,
            CancellationToken cancellationToken = default)
        {
            RequestTokens.Add(cancellationToken);
            return Response.Task.WaitAsync(cancellationToken);
        }
    }

    private sealed class RecordingSessionClient : ISessionClient
    {
        public CancellationToken RealtimeToken { get; private set; }

        public bool LogoutCalled { get; private set; }

        public bool RealtimeWasCancelledAtLogout { get; private set; }

        public async Task RunRealtimeAsync(SessionRealtimeCallbacks callbacks,
            CancellationToken cancellationToken)
        {
            RealtimeToken = cancellationToken;
            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
        }

        public Task LogoutAsync(CancellationToken cancellationToken = default)
        {
            LogoutCalled = true;
            RealtimeWasCancelledAtLogout = RealtimeToken.IsCancellationRequested;
            return Task.CompletedTask;
        }
    }
}
