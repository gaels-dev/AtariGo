using System.Globalization;
using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Features.Leaderboard.Services;
using AtariGo.Client.Features.Lobby.ViewModels;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Features.Sessions.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Client.Shell.ViewModels;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Client.Tests.Features.Rooms.Support;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Tests.Shell.Support;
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
        ClientSessionContext sessionContext = new ClientSessionContext { IsGuest = true };
        ArgumentNullException? failure = null;

        try
        {
            using MainViewModel model = new MainViewModel(
                sessionContext,
                null!,
                new StubMainWindowComponentFactory());
        }
        catch (ArgumentNullException exception)
        {
            failure = exception;
        }

        Assert.AreEqual("navigationService", failure?.ParamName);
    }

    [TestMethod]
    public void Constructor_RegisteredSessionWithoutConnection_RejectsDependency()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        ClientSessionContext sessionContext = new ClientSessionContext
        {
            PlayerName = "PlayerOne",
            SessionToken = "session-token"
        };
        ArgumentNullException? failure = null;

        try
        {
            using MainViewModel model = new MainViewModel(
                sessionContext,
                navigation,
                new StubMainWindowComponentFactory());
        }
        catch (ArgumentNullException exception)
        {
            failure = exception;
        }

        Assert.AreEqual("sessionConnection", failure?.ParamName);
    }

    [TestMethod]
    [DataRow(true, true)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(false, false)]
    public void OpenOptionsDialog_SavedAudioOptions_AppliesSelections(
        bool musicEnabled,
        bool soundEffectsEnabled)
    {
        using MainViewModel model = CreateModel();
        (bool Music, bool Sounds)? applied = null;
        model.AudioOptionsChanged += (music, sounds) => applied = (music, sounds);
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = musicEnabled;
        dialog.IsSoundEffectsEnabled = soundEffectsEnabled;

        dialog.SaveAndCloseCommand.Execute(null);

        Assert.AreEqual((musicEnabled, soundEffectsEnabled), applied);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OpenOptionsDialog_SavedAudioOptions_PreservesMusicSelectionWhenReopened(
        bool musicEnabled)
    {
        using MainViewModel model = CreateModel();
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = musicEnabled;

        dialog.SaveAndCloseCommand.Execute(null);
        model.NavigateToMainMenu();
        model.OpenOptionsDialog();

        Assert.AreEqual(musicEnabled, GetOptions(model).IsMusicEnabled);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void OpenOptionsDialog_SavedAudioOptions_PreservesSoundEffectsWhenReopened(
        bool soundEffectsEnabled)
    {
        using MainViewModel model = CreateModel();
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsSoundEffectsEnabled = soundEffectsEnabled;

        dialog.SaveAndCloseCommand.Execute(null);
        model.NavigateToMainMenu();
        model.OpenOptionsDialog();

        Assert.AreEqual(soundEffectsEnabled, GetOptions(model).IsSoundEffectsEnabled);
    }

    [TestMethod]
    public void OpenOptionsDialog_InvalidLanguage_KeepsDialogOpen()
    {
        using MainViewModel model = CreateModel();
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.SelectedLanguage = "invalid";

        dialog.SaveAndCloseCommand.Execute(null);

        Assert.AreSame(dialog, model.CurrentDialogViewModel);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void OpenOptionsDialog_UnsavedOrInvalidSelection_DoesNotRaiseAudioChanged(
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
        }

        dialog.CloseCommand.Execute(null);

        Assert.AreEqual(0, changes);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void OpenOptionsDialog_UnsavedOrInvalidSelection_PreservesMusicOption(
        bool invalidLanguage)
    {
        using MainViewModel model = CreateModel();
        model.SetAudioOptions(false, true);
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = true;
        if (invalidLanguage)
        {
            dialog.SelectedLanguage = "invalid";
            dialog.SaveAndCloseCommand.Execute(null);
        }

        dialog.CloseCommand.Execute(null);
        model.OpenOptionsDialog();

        Assert.IsFalse(GetOptions(model).IsMusicEnabled);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void OpenOptionsDialog_UnsavedOrInvalidSelection_PreservesSoundEffectsOption(
        bool invalidLanguage)
    {
        using MainViewModel model = CreateModel();
        model.SetAudioOptions(false, true);
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsSoundEffectsEnabled = false;
        if (invalidLanguage)
        {
            dialog.SelectedLanguage = "invalid";
            dialog.SaveAndCloseCommand.Execute(null);
        }

        dialog.CloseCommand.Execute(null);
        model.OpenOptionsDialog();

        Assert.IsTrue(GetOptions(model).IsSoundEffectsEnabled);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SaveOptions_AudioSelection_KeepsCurrentScreen(bool changeLanguage)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        using MainViewModel model = CreateModel();
        ViewModelBase screen = model.CurrentViewModel;
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = false;
        dialog.SelectedLanguage = changeLanguage ? "Español" : "English";

        dialog.SaveAndCloseCommand.Execute(null);

        Assert.AreSame(screen, model.CurrentViewModel);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SaveOptions_AudioSelection_ClosesDialog(bool changeLanguage)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        using MainViewModel model = CreateModel();
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = false;
        dialog.SelectedLanguage = changeLanguage ? "Español" : "English";

        dialog.SaveAndCloseCommand.Execute(null);

        Assert.IsNull(model.CurrentDialogViewModel);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void SaveOptions_AudioSelection_AppliesBeforeAnyRequiredLanguageChange(
        bool changeLanguage)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        using MainViewModel model = CreateModel();
        List<string> events = new List<string>();
        model.AudioOptionsChanged += (_, _) => events.Add("audio");
        model.LanguageChanged += () => events.Add("language");
        model.OpenOptionsDialog();
        OptionsDialogViewModel dialog = GetOptions(model);
        dialog.IsMusicEnabled = false;
        dialog.SelectedLanguage = changeLanguage ? "Español" : "English";

        dialog.SaveAndCloseCommand.Execute(null);

        string[] expected = changeLanguage ? ["audio", "language"] : ["audio"];
        CollectionAssert.AreEqual(expected, events);
    }

    [TestMethod]
    public async Task NavigateToMainMenu_RegisteredLobby_CreatesNewLobbyInstanceAsync()
    {
        PendingLeaderboardClient leaderboard = new PendingLeaderboardClient();
        INavigationService navigation = CreateRegisteredNavigation(leaderboard);
        ClientSessionContext session = new ClientSessionContext { PlayerName = "PlayerOne" };
        using MainViewModel model = new MainViewModel(
            session,
            navigation,
            new StubMainWindowComponentFactory());
        RegisteredPlayerLobbyViewModel firstLobby =
            (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;

        model.NavigateToMainMenu();

        RegisteredPlayerLobbyViewModel secondLobby =
            (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;
        Assert.AreNotSame(firstLobby, secondLobby);
        await Task.CompletedTask;
    }

    [TestMethod]
    public async Task NavigateToMainMenu_RegisteredLobby_RecordsThreeRequestsAsync()
    {
        PendingLeaderboardClient leaderboard = new PendingLeaderboardClient();
        (MainViewModel replacement, _, Task allTasks) =
            StartThreeLobbyRequests(leaderboard);
        using MainViewModel owner = replacement;
        CompleteLeaderboardResponse(leaderboard);

        await allTasks.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.HasCount(3, leaderboard.RequestTokens);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    public async Task NavigateToMainMenu_RegisteredLobby_CancelsReplacedRequestAsync(int index)
    {
        PendingLeaderboardClient leaderboard = new PendingLeaderboardClient();
        (MainViewModel replacement, _, Task allTasks) =
            StartThreeLobbyRequests(leaderboard);
        using MainViewModel owner = replacement;
        CompleteLeaderboardResponse(leaderboard);

        await allTasks.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.IsTrue(leaderboard.RequestTokens[index].IsCancellationRequested);
    }

    [TestMethod]
    public async Task NavigateToMainMenu_RegisteredLobby_KeepsLatestRequestActiveAsync()
    {
        PendingLeaderboardClient leaderboard = new PendingLeaderboardClient();
        (MainViewModel replacement, _, Task allTasks) =
            StartThreeLobbyRequests(leaderboard);
        using MainViewModel owner = replacement;
        CompleteLeaderboardResponse(leaderboard);

        await allTasks.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.IsFalse(leaderboard.RequestTokens[2].IsCancellationRequested);
    }

    [TestMethod]
    public async Task NavigateToMainMenu_RegisteredLobby_LoadsLatestLeaderboardEntryAsync()
    {
        PendingLeaderboardClient leaderboard = new PendingLeaderboardClient();
        (MainViewModel replacement, RegisteredPlayerLobbyViewModel thirdLobby, Task allTasks) =
            StartThreeLobbyRequests(leaderboard);
        using MainViewModel owner = replacement;
        CompleteLeaderboardResponse(leaderboard);

        await allTasks.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.AreEqual("TopPlayer", thirdLobby.LeaderboardEntries.Single().UserName);
    }

    [TestMethod]
    public void UpdatePlayerProfile_RegisteredLobby_UpdatesModelPlayerName()
    {
        using MainViewModel model = CreateUpdatedProfileModel();

        Assert.AreEqual("UpdatedPlayer", model.PlayerName);
    }

    [TestMethod]
    public void UpdatePlayerProfile_RegisteredLobby_UpdatesModelAvatarId()
    {
        using MainViewModel model = CreateUpdatedProfileModel();

        Assert.AreEqual(7, model.PlayerAvatarId);
    }

    [TestMethod]
    public void UpdatePlayerProfile_RegisteredLobby_UpdatesLobbyPlayerName()
    {
        using MainViewModel model = CreateUpdatedProfileModel();
        RegisteredPlayerLobbyViewModel lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;

        Assert.AreEqual("UpdatedPlayer", lobby.PlayerName);
    }

    [TestMethod]
    public void UpdatePlayerProfile_RegisteredLobby_UpdatesLobbyAvatarId()
    {
        using MainViewModel model = CreateUpdatedProfileModel();
        RegisteredPlayerLobbyViewModel lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;

        Assert.AreEqual(7, lobby.PlayerAvatarId);
    }

    [TestMethod]
    public void OpenDialog_ReplacingDialogAndClosingFirst_KeepsSecondDialogActive()
    {
        using MainViewModel model = CreateModel();
        OptionsDialogViewModel firstDialog = new OptionsDialogViewModel();
        OptionsDialogViewModel secondDialog = new OptionsDialogViewModel();

        model.OpenDialog(firstDialog);
        model.OpenDialog(secondDialog);
        firstDialog.Close();

        Assert.AreSame(secondDialog, model.CurrentDialogViewModel);
    }

    [TestMethod]
    public void OpenDialog_ReplacingDialogAndClosingFirst_KeepsDialogVisible()
    {
        using MainViewModel model = CreateModel();
        OptionsDialogViewModel firstDialog = new OptionsDialogViewModel();
        OptionsDialogViewModel secondDialog = new OptionsDialogViewModel();

        model.OpenDialog(firstDialog);
        model.OpenDialog(secondDialog);
        firstDialog.Close();

        Assert.IsTrue(model.IsDialogVisible);
    }

    [TestMethod]
    public void OpenDialog_ReplacingDialogAndClosingFirst_RaisesVisibilityThreeTimes()
    {
        using MainViewModel model = CreateModel();
        OptionsDialogViewModel firstDialog = new OptionsDialogViewModel();
        OptionsDialogViewModel secondDialog = new OptionsDialogViewModel();
        List<string?> changedProperties = new List<string?>();
        model.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        model.OpenDialog(firstDialog);
        model.OpenDialog(secondDialog);
        firstDialog.Close();

        Assert.AreEqual(
            3,
            changedProperties.Count(name => name == nameof(MainViewModel.IsDialogVisible)));
    }

    [TestMethod]
    public void OpenDialog_ClosingSecondDialog_ClearsCurrentDialog()
    {
        using MainViewModel model = CreateModel();
        OptionsDialogViewModel firstDialog = new OptionsDialogViewModel();
        OptionsDialogViewModel secondDialog = new OptionsDialogViewModel();
        model.OpenDialog(firstDialog);
        model.OpenDialog(secondDialog);
        firstDialog.Close();

        secondDialog.Close();

        Assert.IsNull(model.CurrentDialogViewModel);
    }

    [TestMethod]
    public void OpenDialog_ClosingSecondDialog_HidesDialog()
    {
        using MainViewModel model = CreateModel();
        OptionsDialogViewModel firstDialog = new OptionsDialogViewModel();
        OptionsDialogViewModel secondDialog = new OptionsDialogViewModel();
        model.OpenDialog(firstDialog);
        model.OpenDialog(secondDialog);
        firstDialog.Close();

        secondDialog.Close();

        Assert.IsFalse(model.IsDialogVisible);
    }

    [TestMethod]
    public void OpenDialog_ClosingSecondDialog_RaisesVisibilityFourTimes()
    {
        using MainViewModel model = CreateModel();
        OptionsDialogViewModel firstDialog = new OptionsDialogViewModel();
        OptionsDialogViewModel secondDialog = new OptionsDialogViewModel();
        List<string?> changedProperties = new List<string?>();
        model.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);
        model.OpenDialog(firstDialog);
        model.OpenDialog(secondDialog);
        firstDialog.Close();

        secondDialog.Close();

        Assert.AreEqual(
            4,
            changedProperties.Count(name => name == nameof(MainViewModel.IsDialogVisible)));
    }

    [TestMethod]
    public async Task SignOutAsync_ActiveSession_CancelsRealtimeBeforeLogoutAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        RecordingSessionClient sessionClient = new RecordingSessionClient();
        using MainViewModel model = CreateRegisteredModel(navigation, sessionClient);
        RegisteredPlayerLobbyViewModel lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;

        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        Assert.IsTrue(sessionClient.RealtimeWasCancelledAtLogout);
    }

    [TestMethod]
    [DataRow(StatusCode.OK, false)]
    [DataRow(StatusCode.Unavailable, false)]
    [DataRow(StatusCode.Unavailable, true)]
    [DataRow(StatusCode.DeadlineExceeded, true)]
    [DataRow(StatusCode.Unauthenticated, true)]
    [DataRow(StatusCode.Cancelled, false)]
    public async Task SignOutAsync_RemoteOutcome_ReturnsToLoginAsync(
        StatusCode statusCode,
        bool useClientFailure)
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        RecordingSessionClient sessionClient = new RecordingSessionClient
        {
            LogoutResponse = CreateLogoutResponse(statusCode, useClientFailure)
        };
        using MainViewModel model = CreateRegisteredModel(navigation, sessionClient);
        RegisteredPlayerLobbyViewModel lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;

        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        Assert.AreEqual(
            1,
            recorder.Calls.Count(call => call == nameof(INavigationService.SignOut)));
    }

    [TestMethod]
    public async Task SignOutAsync_ServerUnavailable_DoesNotRestartRealtimeAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        RecordingSessionClient sessionClient = new RecordingSessionClient
        {
            LogoutResponse = CreateLogoutResponse(StatusCode.Unavailable, true)
        };
        using MainViewModel model = CreateRegisteredModel(navigation, sessionClient);
        RegisteredPlayerLobbyViewModel lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;

        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        Assert.AreEqual(1, sessionClient.RealtimeStartCalls);
    }

    [TestMethod]
    public async Task SignOutAsync_RequestCancelled_ReturnsToLoginAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        RecordingSessionClient sessionClient = new RecordingSessionClient
        {
            LogoutResponse = Task.FromException(new OperationCanceledException())
        };
        using MainViewModel model = CreateRegisteredModel(navigation, sessionClient);
        RegisteredPlayerLobbyViewModel lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;

        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        Assert.AreEqual(
            1,
            recorder.Calls.Count(call => call == nameof(INavigationService.SignOut)));
    }

    [TestMethod]
    public async Task SignOutAsync_ServerUnavailable_DisposesLobbyAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        RecordingSessionClient sessionClient = new RecordingSessionClient
        {
            LogoutResponse = CreateLogoutResponse(StatusCode.Unavailable, true)
        };
        using MainViewModel model = CreateRegisteredModel(navigation, sessionClient);
        RegisteredPlayerLobbyViewModel lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;
        Task initialization = lobby.InitializeAsync();

        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);
        await initialization.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.IsFalse(lobby.IsRefreshEnabled);
    }

    [TestMethod]
    public async Task SignOutAsync_WindowClosedDuringRequest_DoesNotOpenLoginAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource pendingLogout = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        RecordingSessionClient sessionClient = new RecordingSessionClient
        {
            LogoutResponse = pendingLogout.Task
        };
        using MainViewModel model = CreateRegisteredModel(navigation, sessionClient);
        RegisteredPlayerLobbyViewModel lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;
        Task signingOut = CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);
        await sessionClient.LogoutStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        model.Dispose();
        await signingOut;

        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        Assert.IsFalse(recorder.Calls.Contains(nameof(INavigationService.SignOut)));
    }

    [TestMethod]
    public void Constructor_LobbyCreationFails_ReleasesIncomingInvitations()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        recorder.RegisteredLobbyFactory = _ =>
            throw new InvalidOperationException("Lobby creation failed.");
        using RoomInvitationsViewModel invitations = new RoomInvitationsViewModel(
            navigation,
            new StubRoomInvitationsClient(),
            new RoomInvitationsNavigationContext(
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

        try
        {
            using MainViewModel model = new MainViewModel(sessionContext, navigation, components);
        }
        catch (InvalidOperationException)
        {
        }

        Assert.IsFalse(invitations.CanInteract);
    }

    [TestMethod]
    public void Dispose_GuestWindow_DoesNotRevokeIdentity()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        StubGuestIdentityClient identityClient = new StubGuestIdentityClient();
        StubMainWindowComponentFactory components = new StubMainWindowComponentFactory
        {
            GuestIdentityClient = identityClient
        };
        using MainViewModel model = new MainViewModel(
            new ClientSessionContext
            {
                IsGuest = true,
                GuestCredential = "existing-credential"
            },
            navigation,
            components);

        model.Dispose();

        Assert.IsNull(identityClient.RevokedCredential);
    }

    [TestMethod]
    public async Task RevokeGuestIdentityAsync_DisposedWindow_UsesExistingCredentialAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        StubGuestIdentityClient identityClient = new StubGuestIdentityClient();
        StubMainWindowComponentFactory components = new StubMainWindowComponentFactory
        {
            GuestIdentityClient = identityClient
        };
        using MainViewModel model = new MainViewModel(
            new ClientSessionContext
            {
                IsGuest = true,
                GuestCredential = "existing-credential"
            },
            navigation,
            components);
        model.Dispose();

        await model.RevokeGuestIdentityAsync();

        Assert.AreEqual("existing-credential", identityClient.RevokedCredential);
    }

    [TestMethod]
    [DataRow(ClientFailureReason.None)]
    [DataRow(ClientFailureReason.Unavailable)]
    [DataRow(ClientFailureReason.ServerUnavailable)]
    [DataRow(ClientFailureReason.Timeout)]
    public async Task SignOutGuestAsync_RevocationOutcome_ReturnsToLoginAsync(
        ClientFailureReason failureReason)
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        StubGuestIdentityClient identityClient = new StubGuestIdentityClient
        {
            RevocationResponse = CreateGuestRevocationResponse(failureReason)
        };
        using MainViewModel model = CreateGuestModel(navigation, identityClient);
        GuestLobbyViewModel lobby = (GuestLobbyViewModel)model.CurrentViewModel;

        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        Assert.AreEqual(
            1,
            recorder.Calls.Count(call => call == nameof(INavigationService.SignOut)));
    }

    [TestMethod]
    public async Task SignOutGuestAsync_CompletedRevocation_ClosesActiveDialogAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        using MainViewModel model = CreateGuestModel(navigation, new StubGuestIdentityClient());
        GuestLobbyViewModel lobby = (GuestLobbyViewModel)model.CurrentViewModel;
        model.OpenOptionsDialog();

        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        Assert.IsNull(model.CurrentDialogViewModel);
    }

    [TestMethod]
    public async Task SignOutGuestAsync_WindowAlreadyClosed_DoesNotOpenLoginAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        using MainViewModel model = CreateGuestModel(navigation, new StubGuestIdentityClient());
        GuestLobbyViewModel lobby = (GuestLobbyViewModel)model.CurrentViewModel;
        model.Dispose();

        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        Assert.IsFalse(recorder.Calls.Contains(nameof(INavigationService.SignOut)));
    }

    [TestMethod]
    public async Task SignOutGuestAsync_WindowClosedDuringRevocation_DoesNotOpenLoginAsync()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource pendingRevocation = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubGuestIdentityClient identityClient = new StubGuestIdentityClient
        {
            RevocationResponse = pendingRevocation.Task
        };
        using MainViewModel model = CreateGuestModel(navigation, identityClient);
        GuestLobbyViewModel lobby = (GuestLobbyViewModel)model.CurrentViewModel;
        Task signingOut = CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        model.Dispose();
        pendingRevocation.SetResult();
        await signingOut;

        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        Assert.IsFalse(recorder.Calls.Contains(nameof(INavigationService.SignOut)));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RevokeGuestIdentityAsync_RepeatedCalls_AttemptsRevocationOnceAsync(
        bool serverFails)
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource pendingRevocation = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubGuestIdentityClient identityClient = new StubGuestIdentityClient
        {
            RevocationResponse = pendingRevocation.Task
        };
        using MainViewModel model = CreateGuestModel(navigation, identityClient);

        Task firstAttempt = model.RevokeGuestIdentityAsync();
        await model.RevokeGuestIdentityAsync();
        if (serverFails)
        {
            pendingRevocation.SetException(
                new RpcException(new Status(StatusCode.Unavailable, "Server unavailable.")));
        }
        else
        {
            pendingRevocation.SetResult();
        }
        await firstAttempt.WaitAsync(TimeSpan.FromSeconds(5));
        await model.RevokeGuestIdentityAsync();

        Assert.AreEqual(1, identityClient.RevocationCalls);
    }

    private static INavigationService CreateRegisteredNavigation(
        PendingLeaderboardClient leaderboard)
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        recorder.RegisteredLobbyFactory = context =>
            new RegisteredPlayerLobbyViewModel(navigation, leaderboard, context);
        return navigation;
    }

    private static (
        MainViewModel Replacement,
        RegisteredPlayerLobbyViewModel ThirdLobby,
        Task AllTasks)
        StartThreeLobbyRequests(PendingLeaderboardClient leaderboard)
    {
        INavigationService navigation = CreateRegisteredNavigation(leaderboard);
        ClientSessionContext session = new ClientSessionContext { PlayerName = "PlayerOne" };
        using MainViewModel original = new MainViewModel(
            session,
            navigation,
            new StubMainWindowComponentFactory());
        RegisteredPlayerLobbyViewModel firstLobby =
            (RegisteredPlayerLobbyViewModel)original.CurrentViewModel;
        Task firstLoad = firstLobby.InitializeAsync();

        original.NavigateToMainMenu();
        RegisteredPlayerLobbyViewModel secondLobby =
            (RegisteredPlayerLobbyViewModel)original.CurrentViewModel;
        Task secondLoad = secondLobby.InitializeAsync();
        original.Dispose();

        MainViewModel replacement = new MainViewModel(
            session,
            navigation,
            new StubMainWindowComponentFactory());
        RegisteredPlayerLobbyViewModel thirdLobby =
            (RegisteredPlayerLobbyViewModel)replacement.CurrentViewModel;
        Task thirdLoad = thirdLobby.InitializeAsync();
        return (replacement, thirdLobby, Task.WhenAll(firstLoad, secondLoad, thirdLoad));
    }

    private static void CompleteLeaderboardResponse(PendingLeaderboardClient leaderboard)
    {
        GetTopPlayersResponse response = new GetTopPlayersResponse();
        response.Entries.Add(new LeaderboardEntry { UserName = "TopPlayer" });
        leaderboard.Response.SetResult(response);
    }

    private static MainViewModel CreateUpdatedProfileModel()
    {
        INavigationService navigation = CreateRegisteredNavigation(new PendingLeaderboardClient());
        MainViewModel model = new MainViewModel(
            new ClientSessionContext { PlayerName = "Original" },
            navigation,
            new StubMainWindowComponentFactory());
        UserProfile updatedProfile = new UserProfile
        {
            UserName = "UpdatedPlayer",
            AvatarId = 7
        };
        model.UpdatePlayerProfile(updatedProfile);
        model.NavigateToMainMenu();
        return model;
    }

    private static MainViewModel CreateGuestModel(
        INavigationService navigation,
        StubGuestIdentityClient identityClient)
    {
        return new MainViewModel(
            new ClientSessionContext
            {
                IsGuest = true,
                PlayerName = "GuestOne",
                GuestCredential = "existing-credential"
            },
            navigation,
            new StubMainWindowComponentFactory
            {
                GuestIdentityClient = identityClient
            });
    }

    private static Task CreateGuestRevocationResponse(ClientFailureReason failureReason)
    {
        if (failureReason == ClientFailureReason.None)
        {
            return Task.CompletedTask;
        }
        if (failureReason == ClientFailureReason.Timeout)
        {
            return Task.FromException(new OperationCanceledException());
        }

        RpcException transportFailure = new RpcException(
            new Status(StatusCode.Unavailable, "Server unavailable."));
        if (failureReason == ClientFailureReason.ServerUnavailable)
        {
            return Task.FromException(
                new ClientRequestException(failureReason, string.Empty, transportFailure));
        }
        return Task.FromException(transportFailure);
    }

    private static MainViewModel CreateRegisteredModel(
        INavigationService navigation,
        RecordingSessionClient sessionClient)
    {
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        recorder.RegisteredLobbyFactory = context => new RegisteredPlayerLobbyViewModel(
            navigation,
            new PendingLeaderboardClient(),
            context);
        return new MainViewModel(
            new ClientSessionContext
            {
                PlayerName = "PlayerOne",
                SessionToken = "session-token"
            },
            navigation,
            new StubMainWindowComponentFactory
            {
                SessionClient = sessionClient,
                RoomInvitations = new RoomInvitationsViewModel(
                    navigation,
                    new StubRoomInvitationsClient(),
                    new RoomInvitationsNavigationContext(
                        RoomInvitationsNavigationContext.IncomingRoomId))
            });
    }

    private static Task CreateLogoutResponse(StatusCode statusCode, bool useClientFailure)
    {
        if (statusCode == StatusCode.OK)
        {
            return Task.CompletedTask;
        }

        RpcException transportFailure = new RpcException(
            new Status(statusCode, "Server failure."));
        if (useClientFailure)
        {
            return Task.FromException(
                new ClientRequestException(
                    GrpcClientFailures.GetReason(transportFailure),
                    string.Empty,
                    transportFailure));
        }
        return Task.FromException(transportFailure);
    }

    private static MainViewModel CreateModel()
    {
        INavigationService navigation = DispatchProxy.Create<
            INavigationService,
            RecordingNavigationProxy>();
        return new MainViewModel(
            new ClientSessionContext { IsGuest = true },
            navigation,
            new StubMainWindowComponentFactory());
    }

    private static OptionsDialogViewModel GetOptions(MainViewModel model)
    {
        return (OptionsDialogViewModel)model.CurrentDialogViewModel!;
    }

    private sealed class PendingLeaderboardClient : ILeaderboardClient
    {
        public List<CancellationToken> RequestTokens { get; } = new();

        public TaskCompletionSource<GetTopPlayersResponse> Response { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<GetTopPlayersResponse> GetTopPlayersAsync(
            int limit,
            CancellationToken cancellationToken = default)
        {
            RequestTokens.Add(cancellationToken);
            return Response.Task.WaitAsync(cancellationToken);
        }
    }

    private sealed class RecordingSessionClient : ISessionClient
    {
        public Task LogoutResponse { get; init; } = Task.CompletedTask;

        public TaskCompletionSource LogoutStarted { get; } =
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public int RealtimeStartCalls { get; private set; }

        public CancellationToken RealtimeToken { get; private set; }

        public bool RealtimeWasCancelledAtLogout { get; private set; }

        public async Task RunRealtimeAsync(
            SessionRealtimeCallbacks callbacks,
            CancellationToken cancellationToken)
        {
            RealtimeStartCalls++;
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
            RealtimeWasCancelledAtLogout = RealtimeToken.IsCancellationRequested;
            LogoutStarted.TrySetResult();
            return LogoutResponse.WaitAsync(cancellationToken);
        }
    }
}