using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Input;

using AtariGo.Client.Features.Lobby.Models;
using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Shared.Commands;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Services;
using AtariGo.Client.Shared.Services.Diagnostics;
using AtariGo.Client.Features.Leaderboard.Services;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Features.Profiles.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Lobby.ViewModels
{
    public class RegisteredPlayerLobbyViewModel : ViewModelBase, IDisposable
    {
        private const int LeaderboardLimit = 10;
        private const string DefaultPlayerName = "Player";

        private readonly ILeaderboardClient _leaderboardClient;
        private readonly IProfileClient? _profileClient;
        private readonly Action<int>? _avatarLoaded;
        private readonly CancellationTokenSource _lifetimeCancellation =
            new CancellationTokenSource();
        private readonly CancellationToken _lifetimeToken;

        private Task? _initializationTask;
        private string _playerName;
        private int _playerWins;
        private int? _playerAvatarId;
        private bool _isLeaderboardLoading;
        private string _leaderboardStatus = string.Empty;
        private string _presenceStatus = string.Empty;
        private string _friendSearchText = string.Empty;

        public RegisteredPlayerLobbyViewModel(
            INavigationService navigationService,
            ILeaderboardClient leaderboardClient,
            RegisteredLobbyContext? context = null)
        {
            ArgumentNullException.ThrowIfNull(navigationService);
            ArgumentNullException.ThrowIfNull(leaderboardClient);

            _lifetimeToken = _lifetimeCancellation.Token;
            _leaderboardClient = leaderboardClient;
            _profileClient = context?.ProfileClient;
            _avatarLoaded = context?.AvatarLoaded;
            _playerName = DefaultPlayerName;
            _playerAvatarId = context?.InitialAvatarId;
            RoomInvitations = context?.RoomInvitations;
            Friends = context?.Friends ?? new ObservableCollection<FriendItemViewModel>();
            FriendRemoval = new FriendRemovalViewModel(navigationService, Friends,
                context?.FriendshipsClient);
            FilteredFriends = CollectionViewSource.GetDefaultView(Friends);
            FilteredFriends.Filter = IsFriendVisible;
            Friends.CollectionChanged += HandleFriendsChanged;

            InitializePlayCommands(navigationService);
            InitializeAccountCommands(navigationService, context?.SignOutAsync);

            LeaderboardStatus = GetLocalizedMessage(
                "Leaderboard_Msg_Loading");
        }

        public ObservableCollection<LeaderboardEntry>
            LeaderboardEntries
        {
            get;
        } = new();

        public ObservableCollection<FriendItemViewModel> Friends
        {
            get;
        }

        public RoomInvitationsViewModel? RoomInvitations
        {
            get;
        }

        public ICollectionView FilteredFriends
        {
            get;
        }

        public FriendRemovalViewModel FriendRemoval
        {
            get;
        }

        public string FriendSearchText
        {
            get => _friendSearchText;
            set
            {
                if (SetProperty(ref _friendSearchText, value))
                {
                    FilteredFriends.Refresh();
                    OnPropertyChanged(nameof(FriendSearchStatus));
                }
            }
        }

        public string FriendSearchStatus =>
            !string.IsNullOrWhiteSpace(FriendSearchText)
                && FilteredFriends.IsEmpty
                    ? GetLocalizedMessage(
                        "FriendList_Msg_NoMatches")
                    : string.Empty;

        public string PresenceStatus
        {
            get => _presenceStatus;
            set => SetProperty(ref _presenceStatus, value);
        }

        public string RankHeader =>
            GetLocalizedMessage("Leaderboard_Col_Rank");

        public string PlayerHeader =>
            GetLocalizedMessage("Leaderboard_Col_Player");

        public string WinsHeader =>
            GetLocalizedMessage(
                "RegisterPlayerLobby_Lbl_WinsHeader");

        public string RefreshLabel =>
            GetLocalizedMessage("Leaderboard_Btn_Refresh");

        public bool IsLeaderboardLoading
        {
            get
            {
                return _isLeaderboardLoading;
            }
            private set
            {
                if (SetProperty(
                    ref _isLeaderboardLoading,
                    value))
                {
                    OnPropertyChanged(
                        nameof(IsRefreshEnabled));
                }
            }
        }

        public bool IsRefreshEnabled =>
            !IsLeaderboardLoading && !_lifetimeCancellation.IsCancellationRequested;

        public string LeaderboardStatus
        {
            get
            {
                return _leaderboardStatus;
            }
            private set
            {
                SetProperty(
                    ref _leaderboardStatus,
                    value);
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

        public int PlayerWins
        {
            get
            {
                return _playerWins;
            }
            set
            {
                SetProperty(ref _playerWins, value);
            }
        }

        public int? PlayerAvatarId
        {
            get => _playerAvatarId;
            private set
            {
                if (SetProperty(ref _playerAvatarId, value))
                {
                    OnPropertyChanged(nameof(HasPlayerAvatar));
                }
            }
        }

        public bool HasPlayerAvatar => PlayerAvatarId.HasValue;

        public ICommand PlayMultiplayerCommand { get; private set; } = null!;

        public ICommand CreatePrivateRoomCommand { get; private set; } = null!;

        public ICommand JoinWithCodeCommand { get; private set; } = null!;

        public ICommand OptionsCommand { get; private set; } = null!;

        public ICommand ExitCommand { get; private set; } = null!;

        public ICommand SignOutCommand { get; private set; } = null!;

        public ICommand CustomizeProfileCommand { get; private set; } = null!;

        public ICommand AddFriendCommand { get; private set; } = null!;

        public ICommand InviteFriendCommand { get; private set; } = null!;

        public ICommand InviteFriendByEmailCommand { get; private set; } = null!;

        public ICommand ManageFriendRequestsCommand { get; private set; } = null!;

        public string ManageFriendRequestsLabel => GetLocalizedMessage(
            "FriendRequests_Btn_Manage");


        public ICommand RemoveFriendCommand { get; private set; } = null!;

        public ICommand RefreshLeaderboardCommand { get; private set; } = null!;

        public ICommand GameHistoryCommand { get; private set; } = null!;

        public string GameHistoryLabel => GetLocalizedMessage("GameHistory_Lbl_Title");

        public Task InitializeAsync()
        {
            if (_lifetimeToken.IsCancellationRequested)
            {
                return Task.CompletedTask;
            }

            return _initializationTask ??= Task.WhenAll(
                LoadLeaderboardAsync(), LoadPlayerProfileAsync());
        }

        public void Dispose()
        {
            FriendRemoval.Dispose();
            Friends.CollectionChanged -= HandleFriendsChanged;
            if (FilteredFriends.Filter == IsFriendVisible)
            {
                FilteredFriends.Filter = null;
            }
            if (!_lifetimeToken.IsCancellationRequested)
            {
                _lifetimeCancellation.Cancel();
                _lifetimeCancellation.Dispose();
            }
        }

        private void InitializePlayCommands(INavigationService navigationService)
        {
            PlayMultiplayerCommand = new RelayCommand(navigationService.NavigateToLobby);
            CreatePrivateRoomCommand = new RelayCommand(
                navigationService.NavigateToCreatePrivateRoom);
            JoinWithCodeCommand = new RelayCommand(navigationService.NavigateToJoinPrivateRoom);
            InviteFriendCommand = new RelayCommand(parameter =>
                OpenInvitation(navigationService, parameter, isOnline: true));
            InviteFriendByEmailCommand = new RelayCommand(parameter =>
                OpenInvitation(navigationService, parameter, isOnline: false));
            RemoveFriendCommand = FriendRemoval.RemoveCommand;
        }

        private void OpenInvitation(INavigationService navigation, object? parameter, bool isOnline)
        {
            if (parameter is FriendItemViewModel friend && friend.IsOnline == isOnline
                && Friends.Contains(friend) && friend.UserId > 0)
            {
                navigation.NavigateToCreatePrivateRoomForInvitation(friend.UserId);
            }
        }

        private void InitializeAccountCommands(
            INavigationService navigationService,
            Func<Task>? signOutAsync)
        {
            OptionsCommand = new RelayCommand(navigationService.OpenOptionsDialog);
            GameHistoryCommand = new RelayCommand(navigationService.NavigateToGameHistory);
            ExitCommand = new RelayCommand(navigationService.ExitApplication);
            if (signOutAsync is null)
            {
                SignOutCommand = new RelayCommand(navigationService.SignOut);
            }
            else
            {
                SignOutCommand = new AsyncRelayCommand(
                    _ => ExecuteSignOutAsync(signOutAsync), HandleSignOutFailure, _lifetimeToken);
            }
            CustomizeProfileCommand = new RelayCommand(
                navigationService.NavigateToProfileCustomization);
            AddFriendCommand = new RelayCommand(navigationService.NavigateToFriendSearch);
            ManageFriendRequestsCommand = new RelayCommand(
                navigationService.NavigateToFriendRequests);
            RefreshLeaderboardCommand = new AsyncRelayCommand(
                _ => LoadLeaderboardAsync(), HandleLeaderboardFailure);
        }

        private void HandleFriendsChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            OnPropertyChanged(nameof(FriendSearchStatus));
        }

        private bool IsFriendVisible(object item)
        {
            if (item is not FriendItemViewModel friend)
            {
                return false;
            }

            string query = FriendSearchText.Trim();
            return string.IsNullOrEmpty(query)
                || friend.UserName.Contains(
                    query,
                    StringComparison.OrdinalIgnoreCase);
        }

        private async Task LoadLeaderboardAsync()
        {
            if (IsLeaderboardLoading || _lifetimeToken.IsCancellationRequested)
            {
                return;
            }

            IsLeaderboardLoading = true;
            LeaderboardStatus = GetLocalizedMessage(
                "Leaderboard_Msg_Loading");
            CancellationToken cancellationToken = _lifetimeToken;

            try
            {
                GetTopPlayersResponse response =
                    await _leaderboardClient.GetTopPlayersAsync(
                        LeaderboardLimit,
                        cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();

                ApplyLeaderboardResponse(response);
            }
            catch (Exception exception)
                when (GrpcCallPolicy.IsRequestedCancellation(exception, cancellationToken))
            {
                Trace.TraceInformation("Leaderboard refresh cancelled because its view was left.");
            }
            catch (Exception exception)
            {
                HandleLeaderboardFailure(exception);
            }
            finally
            {
                if (!cancellationToken.IsCancellationRequested)
                {
                    IsLeaderboardLoading = false;
                }
            }
        }

        private async Task LoadPlayerProfileAsync()
        {
            if (_profileClient is null || _lifetimeToken.IsCancellationRequested)
            {
                return;
            }

            CancellationToken cancellationToken = _lifetimeToken;
            try
            {
                UserProfile profile = await _profileClient.GetProfileAsync(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                PlayerWins = profile.Wins;
                PlayerAvatarId = profile.AvatarId;
                _avatarLoaded?.Invoke(profile.AvatarId);
            }
            catch (Exception exception)
                when (GrpcCallPolicy.IsRequestedCancellation(exception, cancellationToken))
            {
                Trace.TraceInformation("Lobby profile load was cancelled.");
            }
            catch (Exception exception)
            {
                Trace.TraceWarning("Lobby profile load failed. Result: {0}.",
                    ClientDiagnostics.GetPublicResult(GrpcClientFailures.GetReason(exception)));
            }
        }

        private void ApplyLeaderboardResponse(GetTopPlayersResponse response)
        {
            LeaderboardEntries.Clear();
            foreach (LeaderboardEntry entry in response.Entries)
            {
                LeaderboardEntries.Add(entry);
            }

            LeaderboardStatus = LeaderboardEntries.Count == 0
                ? GetLocalizedMessage("Leaderboard_Msg_Empty")
                : string.Empty;
        }

        private void HandleLeaderboardFailure(Exception exception)
        {
            string message = ClientFailureMessages.GetMessage(exception);
            if (_lifetimeToken.IsCancellationRequested)
            {
                return;
            }

            LeaderboardEntries.Clear();
            LeaderboardStatus = message;
        }

        private async Task ExecuteSignOutAsync(Func<Task> signOutAsync)
        {
            if (_lifetimeToken.IsCancellationRequested)
            {
                return;
            }

            await signOutAsync();
        }

        private static void HandleSignOutFailure(Exception exception)
        {
            ClientDiagnostics.ReportFailure(exception, "Sign out");
        }

        private static string GetLocalizedMessage(
            string key) =>
            Resources.ResourceManager.GetString(
                key,
                CultureInfo.CurrentUICulture)
            ?? key;
    }
}
