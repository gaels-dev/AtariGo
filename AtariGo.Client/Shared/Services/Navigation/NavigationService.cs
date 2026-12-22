using System.Windows;
using System.Windows.Threading;

using AtariGo.Client.Features.Lobby.Models;
using AtariGo.Client.Features.Lobby.ViewModels;
using AtariGo.Client.Shell.ViewModels;
using AtariGo.Client.Shell.Views;
using AtariGo.Client.Features.Profiles.ViewModels;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Features.Authentication.Services;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Features.Authentication.Views;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.Services;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Audio;
using AtariGo.Client.Features.Social.Services;
using AtariGo.Client.Features.Games.Services;
using AtariGo.Client.Features.Leaderboard.Services;
using AtariGo.Client.Features.Moderation.Services;
using AtariGo.Client.Features.Matchmaking.Models;
using AtariGo.Client.Features.Matchmaking.Services;
using AtariGo.Client.Features.Matchmaking.ViewModels;
using AtariGo.Client.Features.Profiles.Services;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Client.Shared.ViewModels.Dialogs;

namespace AtariGo.Client.Shared.Services.Navigation
{
    public sealed class NavigationService : INavigationService
    {
        public void NavigateToMainWindow(ClientSessionContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            Dispatch(() => ShowMainWindow(context));
        }

        public void RefreshLoginView()
        {
            Dispatch(ReplaceLoginWindow);
        }

        public void NavigateToMainMenu()
        {
            Dispatch(() => GetMainViewModel()?.NavigateToMainMenu());
        }

        public RegisteredPlayerLobbyViewModel CreateRegisteredLobby(RegisteredLobbyContext context,
            string? sessionToken)
        {
            ArgumentNullException.ThrowIfNull(context);
            IFriendshipsClient? friendshipsClient = string.IsNullOrWhiteSpace(sessionToken)
                ? null : new GrpcFriendshipsClient(sessionToken);
            RegisteredLobbyContext lobbyContext = context with
            {
                FriendshipsClient = friendshipsClient
            };
            return new RegisteredPlayerLobbyViewModel(this, new GrpcLeaderboardClient(),
                lobbyContext);
        }

        public void NavigateToLobby()
        {
            Dispatch(ShowPublicMatchSearch);
        }

        public void NavigateToSharedGame(PrivateRoomNavigationContext navigationContext)
        {
            ArgumentNullException.ThrowIfNull(navigationContext);
            Dispatch(() => ShowSharedGame(navigationContext));
        }

        public void NavigateToPublicGame(PublicMatchNavigationContext navigationContext)
        {
            ArgumentNullException.ThrowIfNull(navigationContext);
            Dispatch(() => ShowPublicGame(navigationContext));
        }

        public void NavigateToProfileCustomization()
        {
            Dispatch(ShowProfileCustomization);
        }

        public void NavigateToCreatePrivateRoom()
        {
            Dispatch(ShowCreatePrivateRoom);
        }

        public void NavigateToCreatePrivateRoomForInvitation(int recipientUserId)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(recipientUserId);
            Dispatch(() => ShowCreatePrivateRoom(recipientUserId));
        }

        public void NavigateToJoinPrivateRoom()
        {
            Dispatch(ShowJoinPrivateRoom);
        }

        public void NavigateToPrivateRoomLobby(PrivateRoomNavigationContext navigationContext)
        {
            ArgumentNullException.ThrowIfNull(navigationContext);
            Dispatch(() => ShowPrivateRoomLobby(navigationContext));
        }

        public void NavigateToFriendSearch()
        {
            Dispatch(ShowFriendSearch);
        }

        public void NavigateToFriendRequests()
        {
            Dispatch(ShowFriendRequests);
        }

        public void NavigateToGameHistory()
        {
            Dispatch(ShowGameHistory);
        }

        public void OpenOptionsDialog()
        {
            Dispatch(() => GetMainViewModel()?.OpenOptionsDialog());
        }

        public void OpenDialog(DialogViewModelBase dialog)
        {
            ArgumentNullException.ThrowIfNull(dialog);
            Dispatch(() => GetMainViewModel()?.OpenDialog(dialog));
        }

        public void CloseDialog()
        {
            Dispatch(() => GetMainViewModel()?.CloseDialog());
        }

        public void ExitApplication()
        {
            Dispatch(() => Application.Current.Shutdown());
        }

        public void SignOut()
        {
            ShowLoginAfterSignOut(ClientFailureReason.None);
        }

        public void SignOutAfterSessionExpired(
            ClientFailureReason reason = ClientFailureReason.SessionExpired)
        {
            ShowLoginAfterSignOut(reason);
        }

        public void OpenRegisterDialog()
        {
            Dispatch(() => GetLoginViewModel()?.OpenRegisterDialog());
        }

        public void ShowRegistrationSuccess()
        {
            Dispatch(() => GetLoginViewModel()?.ShowRegistrationSuccess());
        }

        public void OpenForgotPasswordDialog()
        {
            Dispatch(() => GetLoginViewModel()?.OpenForgotPasswordDialog());
        }

        public void OpenChangePasswordDialog()
        {
            Dispatch(ShowChangePasswordDialog);
        }

        public void CloseLoginDialog()
        {
            Dispatch(() => GetLoginViewModel()?.CloseDialog());
        }

        private void ShowLoginAfterSignOut(ClientFailureReason reason)
        {
            Dispatch(() => ReplaceMainWindowWithLogin(reason));
        }

        private void ShowPublicGame(PublicMatchNavigationContext navigationContext)
        {
            MainViewModel? mainViewModel = GetMainViewModel();
            if (mainViewModel is null)
            {
                navigationContext.PreparedSession?.Dispose();
                return;
            }

            GameplaySession? session = navigationContext.PreparedSession;
            if (session is null)
            {
                session = CreatePublicGameplaySession(
                    mainViewModel.SessionToken, mainViewModel.GuestCredential);
            }

            IReportClient? reportClient = null;
            if (!string.IsNullOrWhiteSpace(mainViewModel.SessionToken))
            {
                reportClient = new GrpcReportsClient(mainViewModel.SessionToken);
            }

            GameBoardViewModelContext boardContext = new GameBoardViewModelContext(
                session,
                navigationContext.IsGuest,
                navigationContext.PlayerName)
            {
                ReportClient = reportClient
            };
            GameBoardViewModel gameBoard = new GameBoardViewModel(this, boardContext);
            gameBoard.OpenPublicGame(navigationContext);
            mainViewModel.CurrentViewModel = gameBoard;
        }

        private static GameplaySession CreatePublicGameplaySession(
            string? sessionToken, string? guestCredential)
        {
            return new GameplaySession(new GrpcGameSessionClient(sessionToken, guestCredential),
                !GrpcClientConnection.Shared.ServerAddress.IsLoopback);
        }

        private static MainViewModel? GetMainViewModel()
        {
            return Application.Current?.Windows
                .OfType<MainWindow>()
                .Select(window => window.DataContext as MainViewModel)
                .FirstOrDefault(viewModel => viewModel is not null);
        }

        private static LoginViewModel? GetLoginViewModel()
        {
            return Application.Current?.Windows
                .OfType<LoginView>()
                .Select(window => window.DataContext as LoginViewModel)
                .FirstOrDefault(viewModel => viewModel is not null);
        }

        private static void CloseLoginWindow(Window? except = null)
        {
            foreach (Window window in Application.Current.Windows
                .OfType<LoginView>()
                .Where(window => window != except)
                .ToList())
            {
                window.Close();
            }
        }

        private static void Dispatch(Action action)
        {
            Dispatcher? dispatcher = Application.Current?.Dispatcher;
            if (dispatcher is null || dispatcher.CheckAccess())
            {
                action();
                return;
            }

            dispatcher.BeginInvoke(action);
        }

        private void ShowMainWindow(ClientSessionContext context)
        {
            AudioPlaybackService? audio = (Application.Current as App)?.AudioPlayback;
            var mainWindow = new MainWindow(new MainViewModel(context, this), audio);
            Application.Current.MainWindow = mainWindow;
            mainWindow.Show();
            CloseLoginWindow();
        }

        private void ReplaceLoginWindow()
        {
            LoginViewModel? loginViewModel = GetLoginViewModel();
            LoginView loginView = loginViewModel is null
                ? new LoginView()
                : new LoginView(loginViewModel);
            Application.Current.MainWindow = loginView;
            loginView.Show();
            CloseLoginWindow(loginView);
        }

        private void ShowPublicMatchSearch()
        {
            MainViewModel? mainViewModel = GetMainViewModel();
            if (mainViewModel is null)
            {
                return;
            }

            GameplaySession CreateGameplaySession()
            {
                return CreatePublicGameplaySession(
                    mainViewModel.SessionToken, mainViewModel.GuestCredential);
            }

            ClientSessionContext player = new ClientSessionContext
            {
                IsGuest = mainViewModel.IsGuest,
                PlayerName = mainViewModel.PlayerName
            };
            PublicMatchSearchContext searchContext = new PublicMatchSearchContext(
                player, CreateGameplaySession);
            GrpcMatchmakingClient matchmakingClient = new GrpcMatchmakingClient(
                mainViewModel.SessionToken, mainViewModel.GuestCredential);
            mainViewModel.CurrentViewModel = new SearchingOpponentViewModel(
                this, matchmakingClient, searchContext);
        }

        private void ShowSharedGame(PrivateRoomNavigationContext navigationContext)
        {
            MainViewModel? mainViewModel = GetMainViewModel();
            if (mainViewModel is null)
            {
                return;
            }

            IReportClient? reportClient = null;
            if (!string.IsNullOrWhiteSpace(mainViewModel.SessionToken))
            {
                reportClient = new GrpcReportsClient(mainViewModel.SessionToken);
            }

            GameplaySession session = new GameplaySession(
                new GrpcGameSessionClient(mainViewModel.SessionToken, null),
                !GrpcClientConnection.Shared.ServerAddress.IsLoopback);
            GameBoardViewModelContext boardContext = new GameBoardViewModelContext(
                session,
                false,
                mainViewModel.PlayerName)
            {
                ReportClient = reportClient
            };
            GameBoardViewModel gameBoard = new GameBoardViewModel(this, boardContext);
            gameBoard.OpenSharedGame(navigationContext);
            mainViewModel.CurrentViewModel = gameBoard;
        }

        private void ShowProfileCustomization()
        {
            MainViewModel? mainViewModel = GetMainViewModel();
            if (mainViewModel is null || mainViewModel.IsGuest
                || string.IsNullOrWhiteSpace(mainViewModel.SessionToken))
            {
                return;
            }

            GrpcProfileClient client = new GrpcProfileClient(mainViewModel.SessionToken);
            ProfileCustomizationViewModel profile = new ProfileCustomizationViewModel(
                this, client, mainViewModel.UpdatePlayerProfile);
            mainViewModel.CurrentViewModel = profile;
            profile.LoadCommand.Execute(null);
        }

        private void ShowChangePasswordDialog()
        {
            MainViewModel? mainViewModel = GetMainViewModel();
            if (mainViewModel is null || mainViewModel.IsGuest
                || string.IsNullOrWhiteSpace(mainViewModel.SessionToken))
            {
                return;
            }
            var client = new GrpcCredentialsClient(mainViewModel.SessionToken);
            mainViewModel.OpenDialog(new ChangePasswordDialogViewModel(client));
        }

        private void ShowCreatePrivateRoom()
        {
            ShowCreatePrivateRoom(0);
        }

        private void ShowCreatePrivateRoom(int recipientUserId)
        {
            MainViewModel? mainViewModel = GetMainViewModel();
            if (mainViewModel is null || string.IsNullOrWhiteSpace(mainViewModel.SessionToken))
            {
                return;
            }

            var roomsClient = new GrpcRoomsClient(mainViewModel.SessionToken);
            mainViewModel.CurrentViewModel = new CreatePrivateRoomViewModel(this, roomsClient)
            {
                InvitationRecipientUserId = recipientUserId
            };
        }

        private void ShowJoinPrivateRoom()
        {
            MainViewModel? mainViewModel = GetMainViewModel();
            if (mainViewModel is null || string.IsNullOrWhiteSpace(mainViewModel.SessionToken))
            {
                return;
            }

            var roomsClient = new GrpcRoomsClient(mainViewModel.SessionToken);
            mainViewModel.CurrentViewModel = new JoinPrivateRoomViewModel(this, roomsClient);
        }

        private void ShowPrivateRoomLobby(PrivateRoomNavigationContext navigationContext)
        {
            MainViewModel? mainViewModel = GetMainViewModel();
            if (mainViewModel is null || string.IsNullOrWhiteSpace(mainViewModel.SessionToken))
            {
                return;
            }

            var roomsClient = new GrpcRoomsClient(mainViewModel.SessionToken);
            var session = new PrivateRoomSession(roomsClient, navigationContext.Room);
            var lobby = new PrivateRoomLobbyViewModel(this, session, navigationContext);
            if (navigationContext.IsHost)
            {
                var invitationContext = new RoomInvitationsNavigationContext(
                    navigationContext.Room.RoomId)
                {
                    Friends = mainViewModel.Friends,
                    InvitationRecipientUserId = navigationContext.InvitationRecipientUserId
                };
                lobby.AttachInvitations(new RoomInvitationsViewModel(
                    this,
                    new GrpcRoomInvitationsClient(mainViewModel.SessionToken),
                    invitationContext));
            }

            mainViewModel.CurrentViewModel = lobby;
            _ = lobby.WatchRoomAsync();
        }

        private void ShowFriendSearch()
        {
            MainViewModel? mainViewModel = GetMainViewModel();
            if (mainViewModel is null)
            {
                return;
            }

            IFriendClient? client = string.IsNullOrWhiteSpace(mainViewModel.SessionToken)
                ? null : new GrpcFriendClient(mainViewModel.SessionToken);
            mainViewModel.CurrentViewModel = new FriendSearchViewModel(this, client);
        }

        private void ShowFriendRequests()
        {
            MainViewModel? mainViewModel = GetMainViewModel();
            if (mainViewModel is null)
            {
                return;
            }

            IFriendClient? client = string.IsNullOrWhiteSpace(mainViewModel.SessionToken)
                ? null : new GrpcFriendClient(mainViewModel.SessionToken);
            mainViewModel.CurrentViewModel = new FriendRequestsViewModel(this, client);
        }

        private void ShowGameHistory()
        {
            MainViewModel? mainViewModel = GetMainViewModel();
            if (mainViewModel is null || mainViewModel.IsGuest
                || string.IsNullOrWhiteSpace(mainViewModel.SessionToken))
            {
                return;
            }
            var client = new GrpcGameHistoryClient(mainViewModel.SessionToken);
            var history = new GameHistoryViewModel(this, client);
            mainViewModel.CurrentViewModel = history;
            history.RefreshCommand.Execute(null);
        }

        private void ReplaceMainWindowWithLogin(ClientFailureReason reason)
        {
            (Application.Current as App)?.AudioPlayback.SetGameMusic(isInGame: false);
            LoginView loginView = new LoginView();
            if (reason != ClientFailureReason.None
                && loginView.DataContext is LoginViewModel loginViewModel)
            {
                loginViewModel.ShowSessionExpiredMessage(reason);
            }

            Application.Current.MainWindow = loginView;
            loginView.Show();
            foreach (Window window in Application.Current.Windows
                .OfType<Window>()
                .Where(window => window is MainWindow)
                .ToList())
            {
                window.Close();
            }
        }
    }
}
