using AtariGo.Client.Features.Lobby.Models;
using AtariGo.Client.Features.Lobby.ViewModels;
using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.ViewModels.Dialogs;

namespace AtariGo.Client.Shared.Services.Navigation
{
    public interface INavigationService
    {
        void NavigateToMainWindow(ClientSessionContext context);

        void RefreshLoginView();

        void NavigateToMainMenu();

        RegisteredPlayerLobbyViewModel CreateRegisteredLobby(RegisteredLobbyContext context,
            string? sessionToken);

        void NavigateToLobby();

        void NavigateToSharedGame(PrivateRoomNavigationContext navigationContext);

        void NavigateToPublicGame(PublicMatchNavigationContext navigationContext);

        void NavigateToProfileCustomization();

        void NavigateToCreatePrivateRoom();

        void NavigateToCreatePrivateRoomForInvitation(int recipientUserId);

        void NavigateToJoinPrivateRoom();

        void NavigateToPrivateRoomLobby(
            PrivateRoomNavigationContext navigationContext);

        void NavigateToFriendSearch();

        void NavigateToFriendRequests();

        void NavigateToGameHistory();

        void OpenOptionsDialog();

        void OpenDialog(DialogViewModelBase dialog);

        void CloseDialog();

        void ExitApplication();

        void SignOut();

        void SignOutAfterSessionExpired(
            ClientFailureReason reason = ClientFailureReason.SessionExpired);

        void OpenRegisterDialog();

        void ShowRegistrationSuccess();

        void ShowPasswordRecoverySuccess();

        void OpenForgotPasswordDialog();

        void OpenChangePasswordDialog();

        void CloseLoginDialog();
    }
}
