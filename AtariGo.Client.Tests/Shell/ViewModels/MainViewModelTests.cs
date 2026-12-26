using System.Globalization;
using System.Reflection;

using Grpc.Core;

using AtariGo.Client.Features.Lobby.Models;
using AtariGo.Client.Features.Lobby.ViewModels;
using AtariGo.Client.Shell.ViewModels;
using AtariGo.Client.Tests.Shell.Support;
using AtariGo.Client.Tests.Features.Authentication.Services;
using AtariGo.Client.Tests.Features.Rooms.Support;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Features.Leaderboard.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.Services.Transport;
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
        var sessionClient = new RecordingSessionClient();
        using MainViewModel model = CreateRegisteredModel(navigation, sessionClient);
        var lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;

        // Act
        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        // Assert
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
        StatusCode statusCode, bool useClientFailure)
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingSessionClient sessionClient = new RecordingSessionClient
        {
            LogoutResponse = CreateLogoutResponse(statusCode, useClientFailure)
        };
        using MainViewModel model = CreateRegisteredModel(navigation, sessionClient);
        var lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;

        // Act
        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        // Assert
        var recorder = (RecordingNavigationProxy)navigation;
        Assert.AreEqual(1, recorder.Calls.Count(
            call => call == nameof(INavigationService.SignOut)));
    }

    [TestMethod]
    public async Task SignOutAsync_ServerUnavailable_DoesNotRestartRealtimeAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingSessionClient sessionClient = new RecordingSessionClient
        {
            LogoutResponse = CreateLogoutResponse(StatusCode.Unavailable, true)
        };
        using MainViewModel model = CreateRegisteredModel(navigation, sessionClient);
        var lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;

        // Act
        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        // Assert
        Assert.AreEqual(1, sessionClient.RealtimeStartCalls);
    }

    [TestMethod]
    public async Task SignOutAsync_RequestCancelled_ReturnsToLoginAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingSessionClient sessionClient = new RecordingSessionClient
        {
            LogoutResponse = Task.FromException(new OperationCanceledException())
        };
        using MainViewModel model = CreateRegisteredModel(navigation, sessionClient);
        var lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;

        // Act
        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        // Assert
        var recorder = (RecordingNavigationProxy)navigation;
        Assert.AreEqual(1, recorder.Calls.Count(
            call => call == nameof(INavigationService.SignOut)));
    }

    [TestMethod]
    public async Task SignOutAsync_ServerUnavailable_DisposesLobbyAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingSessionClient sessionClient = new RecordingSessionClient
        {
            LogoutResponse = CreateLogoutResponse(StatusCode.Unavailable, true)
        };
        using MainViewModel model = CreateRegisteredModel(navigation, sessionClient);
        var lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;
        Task initialization = lobby.InitializeAsync();

        // Act
        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);
        await initialization.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.IsFalse(lobby.IsRefreshEnabled);
    }

    [TestMethod]
    public async Task SignOutAsync_WindowClosedDuringRequest_DoesNotOpenLoginAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource pendingLogout = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        RecordingSessionClient sessionClient = new RecordingSessionClient
        {
            LogoutResponse = pendingLogout.Task
        };
        using MainViewModel model = CreateRegisteredModel(navigation, sessionClient);
        var lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;
        Task signingOut = CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);
        await sessionClient.LogoutStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Act
        model.Dispose();
        await signingOut;

        // Assert
        var recorder = (RecordingNavigationProxy)navigation;
        Assert.IsFalse(recorder.Calls.Contains(nameof(INavigationService.SignOut)));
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

    [TestMethod]
    [DataRow(ClientFailureReason.None)]
    [DataRow(ClientFailureReason.Unavailable)]
    [DataRow(ClientFailureReason.ServerUnavailable)]
    [DataRow(ClientFailureReason.Timeout)]
    public async Task SignOutGuestAsync_RevocationOutcome_ReturnsToLoginAsync(
        ClientFailureReason failureReason)
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        StubGuestIdentityClient identityClient = new StubGuestIdentityClient
        {
            RevocationResponse = CreateGuestRevocationResponse(failureReason)
        };
        using MainViewModel model = CreateGuestModel(navigation, identityClient);
        var lobby = (GuestLobbyViewModel)model.CurrentViewModel;

        // Act
        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        // Assert
        var recorder = (RecordingNavigationProxy)navigation;
        Assert.AreEqual(1, recorder.Calls.Count(
            call => call == nameof(INavigationService.SignOut)));
    }

    [TestMethod]
    public async Task SignOutGuestAsync_CompletedRevocation_ClosesActiveDialogAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using MainViewModel model = CreateGuestModel(navigation, new StubGuestIdentityClient());
        var lobby = (GuestLobbyViewModel)model.CurrentViewModel;
        model.OpenOptionsDialog();

        // Act
        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        // Assert
        Assert.IsNull(model.CurrentDialogViewModel);
    }

    [TestMethod]
    public async Task SignOutGuestAsync_WindowAlreadyClosed_DoesNotOpenLoginAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using MainViewModel model = CreateGuestModel(navigation, new StubGuestIdentityClient());
        var lobby = (GuestLobbyViewModel)model.CurrentViewModel;
        model.Dispose();

        // Act
        await CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        // Assert
        var recorder = (RecordingNavigationProxy)navigation;
        Assert.IsFalse(recorder.Calls.Contains(nameof(INavigationService.SignOut)));
    }

    [TestMethod]
    public async Task SignOutGuestAsync_WindowClosedDuringRevocation_DoesNotOpenLoginAsync()
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource pendingRevocation = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubGuestIdentityClient identityClient = new StubGuestIdentityClient
        {
            RevocationResponse = pendingRevocation.Task
        };
        using MainViewModel model = CreateGuestModel(navigation, identityClient);
        var lobby = (GuestLobbyViewModel)model.CurrentViewModel;
        Task signingOut = CommandExecution.ExecuteAsync(lobby.SignOutCommand, null);

        // Act
        model.Dispose();
        pendingRevocation.SetResult();
        await signingOut;

        // Assert
        var recorder = (RecordingNavigationProxy)navigation;
        Assert.IsFalse(recorder.Calls.Contains(nameof(INavigationService.SignOut)));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RevokeGuestIdentityAsync_RepeatedCalls_AttemptsRevocationOnceAsync(
        bool serverFails)
    {
        // Arrange
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        TaskCompletionSource pendingRevocation = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        StubGuestIdentityClient identityClient = new StubGuestIdentityClient
        {
            RevocationResponse = pendingRevocation.Task
        };
        using MainViewModel model = CreateGuestModel(navigation, identityClient);

        // Act
        Task firstAttempt = model.RevokeGuestIdentityAsync();
        await model.RevokeGuestIdentityAsync();
        if (serverFails)
        {
            pendingRevocation.SetException(new RpcException(
                new Status(StatusCode.Unavailable, "Server unavailable.")));
        }
        else
        {
            pendingRevocation.SetResult();
        }
        await firstAttempt.WaitAsync(TimeSpan.FromSeconds(5));
        await model.RevokeGuestIdentityAsync();

        // Assert
        Assert.AreEqual(1, identityClient.RevocationCalls);
    }

    private static MainViewModel CreateGuestModel(
        INavigationService navigation, StubGuestIdentityClient identityClient)
    {
        return new MainViewModel(new ClientSessionContext
        {
            IsGuest = true,
            PlayerName = "GuestOne",
            GuestCredential = "existing-credential"
        }, navigation, new StubMainWindowComponentFactory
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
            return Task.FromException(new ClientRequestException(failureReason,
                string.Empty, transportFailure));
        }
        return Task.FromException(transportFailure);
    }

    private static MainViewModel CreateRegisteredModel(
        INavigationService navigation, RecordingSessionClient sessionClient)
    {
        var recorder = (RecordingNavigationProxy)navigation;
        recorder.RegisteredLobbyFactory = context => new RegisteredPlayerLobbyViewModel(
            navigation, new PendingLeaderboardClient(), context);
        return new MainViewModel(new ClientSessionContext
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
    }

    private static Task CreateLogoutResponse(StatusCode statusCode, bool useClientFailure)
    {
        if (statusCode == StatusCode.OK)
        {
            return Task.CompletedTask;
        }

        RpcException transportFailure = new RpcException(new Status(statusCode, "Server failure."));
        if (useClientFailure)
        {
            return Task.FromException(new ClientRequestException(
                GrpcClientFailures.GetReason(transportFailure), string.Empty, transportFailure));
        }
        return Task.FromException(transportFailure);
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
        public Task LogoutResponse { get; init; } = Task.CompletedTask;

        public TaskCompletionSource LogoutStarted { get; } =
            new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public int RealtimeStartCalls { get; private set; }

        public CancellationToken RealtimeToken { get; private set; }

        public bool RealtimeWasCancelledAtLogout { get; private set; }

        public async Task RunRealtimeAsync(SessionRealtimeCallbacks callbacks,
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
