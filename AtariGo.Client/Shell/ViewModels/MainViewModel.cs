using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Globalization;
using System.Windows;

using Grpc.Core;

using AtariGo.Client.Features.Lobby.Models;
using AtariGo.Client.Features.Lobby.ViewModels;
using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Features.Matchmaking.Services;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Shell.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Diagnostics;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Features.Sessions.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Shell.ViewModels
{
    public class MainViewModel : ViewModelBase, IDisposable
    {
        private readonly INavigationService _navigationService;
        private readonly SessionConnectionController? _sessionConnection;
        private readonly IGuestIdentityClient? _guestIdentityClient;
        private readonly CancellationTokenSource _lifetimeCancellation =
            new CancellationTokenSource();
        private ViewModelBase _currentViewModel = null!;
        private DialogViewModelBase? _currentDialogViewModel;
        private Action<bool?>? _dialogClosedHandler;
        private readonly bool _isGuest;
        private string _playerName;
        private int? _playerAvatarId;
        private string _presenceFailureResourceKey = string.Empty;
        private bool _hasPresenceSnapshot;
        private bool _isDisposed;
        private bool _isSigningOut;
        private bool _guestRevocationAttempted;
        private bool _isMusicEnabled = true;
        private bool _isSoundEffectsEnabled = true;

        public MainViewModel(
            ClientSessionContext sessionContext,
            INavigationService navigationService,
            IMainWindowComponentFactory componentFactory)
        {
            ArgumentNullException.ThrowIfNull(sessionContext);
            ArgumentNullException.ThrowIfNull(navigationService);
            ArgumentNullException.ThrowIfNull(componentFactory);

            _isGuest = sessionContext.IsGuest;
            _playerName = sessionContext.PlayerName;
            SessionToken = sessionContext.SessionToken;
            GuestCredential = sessionContext.GuestCredential;
            _navigationService = navigationService;
            bool isInitialized = false;
            try
            {
                _sessionConnection = componentFactory.CreateSessionConnection(sessionContext);
                if (!_isGuest && !string.IsNullOrWhiteSpace(SessionToken))
                {
                    ArgumentNullException.ThrowIfNull(_sessionConnection, "sessionConnection");
                }
                _guestIdentityClient = componentFactory.CreateGuestIdentityClient(sessionContext);
                RoomInvitations = componentFactory.CreateIncomingRoomInvitations(sessionContext);
                Friends.CollectionChanged += OnFriendsChanged;
                NavigateToMainMenu();
                StartRealtimeConnection();
                isInitialized = true;
            }
            finally
            {
                if (!isInitialized)
                {
                    Dispose();
                }
            }
        }

        public event Action? LanguageChanged;

        public event Action<bool, bool>? AudioOptionsChanged;

        public RoomInvitationsViewModel? RoomInvitations
        {
            get;
        }

        public ViewModelBase CurrentViewModel
        {
            get
            {
                return _currentViewModel;
            }
            set
            {
                if (_isDisposed)
                {
                    if (!ReferenceEquals(_currentViewModel, value))
                    {
                        (value as IDisposable)?.Dispose();
                    }
                    return;
                }

                ViewModelBase? previousViewModel = _currentViewModel;
                if (SetProperty(ref _currentViewModel, value))
                {
                    (previousViewModel as IDisposable)?.Dispose();
                    if (RoomInvitations is not null)
                    {
                        RoomInvitations.IsAcceptanceAllowed =
                            value is RegisteredPlayerLobbyViewModel;
                    }
                }
            }
        }

        public DialogViewModelBase? CurrentDialogViewModel
        {
            get
            {
                return _currentDialogViewModel;
            }
            private set
            {
                if (SetProperty(ref _currentDialogViewModel, value))
                {
                    OnPropertyChanged(nameof(IsDialogVisible));
                }
            }
        }

        public bool IsDialogVisible
        {
            get
            {
                return _currentDialogViewModel != null;
            }
        }

        public bool IsGuest
        {
            get
            {
                return _isGuest;
            }
        }

        public string PlayerName
        {
            get
            {
                return _playerName;
            }
            set
            {
                SetProperty(ref _playerName, value);
            }
        }

        public int? PlayerAvatarId
        {
            get => _playerAvatarId;
            private set => SetProperty(ref _playerAvatarId, value);
        }

        public string? SessionToken
        {
            get;
        }

        public string? GuestCredential
        {
            get;
            private set;
        }

        public ObservableCollection<FriendItemViewModel> Friends
        {
            get;
        } =
            new();

        public void UpdatePlayerName(string playerName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(playerName);
            PlayerName = playerName;
        }

        public void UpdatePlayerProfile(UserProfile profile)
        {
            ArgumentNullException.ThrowIfNull(profile);
            UpdatePlayerName(profile.UserName);
            UpdatePlayerAvatarId(profile.AvatarId);
        }

        public Task<bool> RequestApplicationCloseAsync(CancellationToken cancellationToken)
        {
            if (CurrentViewModel is GameBoardViewModel game)
            {
                return game.RequestApplicationCloseAsync(cancellationToken);
            }
            return Task.FromResult(true);
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            Friends.CollectionChanged -= OnFriendsChanged;
            _lifetimeCancellation.Cancel();
            _sessionConnection?.Dispose();
            RoomInvitations?.Dispose();
            CloseDialog();
            (CurrentViewModel as IDisposable)?.Dispose();
            _lifetimeCancellation.Dispose();
        }

        public void InvalidateGuestIdentity()
        {
            if (!_isGuest)
            {
                return;
            }

            GuestCredential = null;
            Dispose();
        }

        public void NavigateToMainMenu()
        {
            if (_isDisposed)
            {
                return;
            }

            if (_isGuest)
            {
                CurrentViewModel = new GuestLobbyViewModel(
                    _navigationService,
                    _playerName,
                    SignOutGuestAsync);
                return;
            }

            var context = new RegisteredLobbyContext
            {
                Friends = Friends,
                InitialAvatarId = PlayerAvatarId,
                AvatarLoaded = UpdatePlayerAvatarId,
                SignOutAsync = SignOutAsync,
                RoomInvitations = RoomInvitations
            };
            RegisteredPlayerLobbyViewModel lobby =
                _navigationService.CreateRegisteredLobby(context, SessionToken);
            lobby.PlayerName = _playerName;
            CurrentViewModel = lobby;
            UpdatePresenceStatus();
        }

        public void StopRealtimeConnection()
        {
            _sessionConnection?.Cancel();
        }

        public async Task RevokeGuestIdentityAsync()
        {
            if (!_isGuest || _guestRevocationAttempted
                || string.IsNullOrWhiteSpace(GuestCredential)
                || _guestIdentityClient is null)
            {
                return;
            }

            _guestRevocationAttempted = true;
            try
            {
                await _guestIdentityClient.RevokeAsync(
                    GuestCredential,
                    CancellationToken.None);
            }
            catch (RpcException exception)
            {
                ReportGuestRevocationFailure(exception);
            }
            catch (ClientRequestException exception)
            {
                ReportGuestRevocationFailure(exception);
            }
            catch (OperationCanceledException exception)
            {
                ReportGuestRevocationFailure(exception);
            }
        }

        public void SetAudioOptions(bool musicEnabled, bool soundEffectsEnabled)
        {
            _isMusicEnabled = musicEnabled;
            _isSoundEffectsEnabled = soundEffectsEnabled;
            AudioOptionsChanged?.Invoke(musicEnabled, soundEffectsEnabled);
        }

        public void OpenOptionsDialog()
        {
            if (_isDisposed)
            {
                return;
            }

            OptionsDialogViewModel dialog = new OptionsDialogViewModel(
                _isMusicEnabled, _isSoundEffectsEnabled);
            OpenDialog(dialog);
        }

        public void OpenDialog(DialogViewModelBase dialog)
        {
            ArgumentNullException.ThrowIfNull(dialog);
            if (_isDisposed)
            {
                (dialog as IDisposable)?.Dispose();
                return;
            }
            if (ReferenceEquals(CurrentDialogViewModel, dialog))
            {
                return;
            }

            CloseDialog();
            if (_isDisposed || CurrentDialogViewModel is not null)
            {
                if (!ReferenceEquals(CurrentDialogViewModel, dialog))
                {
                    (dialog as IDisposable)?.Dispose();
                }
                return;
            }

            _dialogClosedHandler = result => OnDialogClosed(dialog, result);
            dialog.DialogClosed += _dialogClosedHandler;
            CurrentDialogViewModel = dialog;
        }

        public void CloseDialog()
        {
            DialogViewModelBase? dialog = CurrentDialogViewModel;
            Action<bool?>? closedHandler = _dialogClosedHandler;
            _dialogClosedHandler = null;
            if (dialog is not null && closedHandler is not null)
            {
                dialog.DialogClosed -= closedHandler;
            }
            CurrentDialogViewModel = null;
            (dialog as IDisposable)?.Dispose();
        }

        private void ApplyOptions(OptionsDialogViewModel dialog, bool? result)
        {
            if (result == true && !_isDisposed)
            {
                SetAudioOptions(dialog.IsMusicEnabled, dialog.IsSoundEffectsEnabled);
                if (!_isDisposed && dialog.SelectedCultureCode
                    != CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)
                {
                    ApplyLanguage(dialog.SelectedCultureCode);
                }
            }
        }

        private void OnDialogClosed(DialogViewModelBase dialog, bool? result)
        {
            if (_isDisposed || !ReferenceEquals(CurrentDialogViewModel, dialog))
            {
                return;
            }

            CloseDialog();
            if (dialog is OptionsDialogViewModel options)
            {
                ApplyOptions(options, result);
            }
        }

        private void UpdatePlayerAvatarId(int avatarId)
        {
            PlayerAvatarId = avatarId;
        }

        private static void ReportGuestRevocationFailure(Exception exception)
        {
            Trace.TraceWarning(
                "Guest identity revocation failed with status {0}.",
                ClientDiagnostics.GetPublicResult(GrpcClientFailures.GetReason(exception)));
        }

        private async Task SignOutGuestAsync()
        {
            if (_isDisposed || _isSigningOut)
            {
                return;
            }

            _isSigningOut = true;
            try
            {
                await RevokeGuestIdentityAsync();
            }
            finally
            {
                if (!_isDisposed)
                {
                    Dispose();
                    _navigationService.SignOut();
                }
            }
        }

        private void StartRealtimeConnection()
        {
            if (_isDisposed || _isSigningOut || _sessionConnection is null)
            {
                return;
            }

            var callbacks = new SessionRealtimeCallbacks(
                ApplySessionEvent, HandleRealtimeFailure, HandleExpiredSession);
            _sessionConnection.Start(callbacks, DispatchRealtimeUpdate);
        }

        private void DispatchRealtimeUpdate(Action update)
        {
            Application? application = Application.Current;
            if (application is null || application.Dispatcher.HasShutdownStarted)
            {
                return;
            }

            application.Dispatcher.Invoke(update);
        }

        private void HandleRealtimeFailure(ClientFailureReason reason)
        {
            _presenceFailureResourceKey = ClientFailureMessages.GetResourceKey(reason);
            UpdatePresenceStatus();
        }

        private void ApplySessionEvent(SessionServerEvent serverEvent)
        {
            switch (serverEvent.EventCase)
            {
                case SessionServerEvent.EventOneofCase.RoomInvitationsChanged:
                    RefreshRoomInvitations();
                    break;
                case SessionServerEvent.EventOneofCase.FriendshipRemoved:
                    RemoveFriendFromList(serverEvent.FriendshipRemoved.FriendUserId);
                    break;
                case SessionServerEvent.EventOneofCase.FriendPresenceSnapshot:
                    ApplyFriendPresenceSnapshot(
                        serverEvent.FriendPresenceSnapshot);
                    RefreshRoomInvitations();
                    break;
                case SessionServerEvent.EventOneofCase.FriendPresenceChanged:
                    ApplyFriendPresenceChange(
                        serverEvent.FriendPresenceChanged.Friend);
                    break;
            }
        }

        private void RefreshRoomInvitations()
        {
            RoomInvitations?.RequestRefresh();
            if (CurrentViewModel is PrivateRoomLobbyViewModel lobby)
            {
                lobby.RoomInvitations?.RequestRefresh();
            }
        }

        private void RemoveFriendFromList(int friendUserId)
        {
            FriendItemViewModel? friend = Friends.FirstOrDefault(
                candidate => candidate.UserId == friendUserId);
            if (friend is not null)
            {
                Friends.Remove(friend);
            }
        }

        private void ApplyFriendPresenceSnapshot(
            FriendPresenceSnapshot snapshot)
        {
            Friends.Clear();
            foreach (FriendPresence friend in snapshot.Friends)
            {
                Friends.Add(new FriendItemViewModel(
                    friend.UserId,
                    friend.UserName,
                    friend.IsOnline));
            }

            _hasPresenceSnapshot = true;
            _presenceFailureResourceKey = string.Empty;
            UpdatePresenceStatus();
        }

        private void ApplyFriendPresenceChange(FriendPresence friendPresence)
        {
            FriendItemViewModel? friend = Friends.FirstOrDefault(
                candidate => candidate.UserId == friendPresence.UserId);
            if (friend is null)
            {
                Friends.Add(new FriendItemViewModel(friendPresence.UserId,
                    friendPresence.UserName, friendPresence.IsOnline));
                return;
            }

            friend.IsOnline = friendPresence.IsOnline;
            friend.UserName = friendPresence.UserName;
            if (CurrentViewModel is RegisteredPlayerLobbyViewModel lobby)
            {
                lobby.FilteredFriends.Refresh();
            }
        }

        private void OnFriendsChanged(object? sender, NotifyCollectionChangedEventArgs eventArgs)
        {
            UpdatePresenceStatus();
        }

        private void UpdatePresenceStatus()
        {
            string resourceKey = _presenceFailureResourceKey;
            if (string.IsNullOrEmpty(resourceKey))
            {
                if (!_hasPresenceSnapshot && _sessionConnection is not null)
                {
                    resourceKey = "Presence_Msg_Loading";
                }
                else if (_hasPresenceSnapshot && Friends.Count == 0)
                {
                    resourceKey = "Presence_Msg_Empty";
                }
            }
            SetPresenceStatus(resourceKey);
        }

        private void SetPresenceStatus(string resourceKey)
        {
            if (CurrentViewModel is RegisteredPlayerLobbyViewModel lobby)
            {
                lobby.PresenceStatus = string.IsNullOrEmpty(resourceKey)
                    ? string.Empty
                    : Properties.Resources.ResourceManager.GetString(
                        resourceKey,
                        CultureInfo.CurrentUICulture)
                        ?? resourceKey;
            }
        }

        private void HandleExpiredSession(ClientFailureReason reason)
        {
            StopRealtimeConnection();
            _navigationService.SignOutAfterSessionExpired(reason);
        }

        private async Task SignOutAsync()
        {
            if (_isDisposed || _isSigningOut)
            {
                return;
            }

            _isSigningOut = true;
            CancellationToken cancellationToken = _lifetimeCancellation.Token;
            try
            {
                if (_sessionConnection is not null)
                {
                    await _sessionConnection.LogoutAsync(cancellationToken);
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                Trace.TraceInformation("Logout wait cancelled because its window was closed.");
            }
            catch (OperationCanceledException exception)
            {
                ClientDiagnostics.ReportFailure(exception, "Notify server of sign-out");
            }
            catch (ClientRequestException exception)
            {
                ClientDiagnostics.ReportFailure(exception, "Notify server of sign-out");
            }
            catch (RpcException exception)
            {
                ClientDiagnostics.ReportFailure(exception, "Notify server of sign-out");
            }
            finally
            {
                if (!_isDisposed && !cancellationToken.IsCancellationRequested)
                {
                    Dispose();
                    _navigationService.SignOut();
                }
            }
        }

        private void ApplyLanguage(string cultureCode)
        {
            CultureInfo culture = new CultureInfo(cultureCode);

            Properties.Resources.Culture = culture;
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;

            LanguageChanged?.Invoke();
        }
    }
}
