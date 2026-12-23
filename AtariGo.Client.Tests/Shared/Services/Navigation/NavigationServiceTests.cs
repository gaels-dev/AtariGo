using System.Windows;
using System.Windows.Controls;

using AtariGo.Client.Features.Lobby.ViewModels;
using AtariGo.Client.Shell.ViewModels;
using AtariGo.Client.Tests.Shell.Support;
using AtariGo.Client.Tests.Features.Rooms.Support;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Shell.Views;
using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Features.Sessions.Services;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Shared.Services.Navigation;

[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
public sealed class NavigationServiceTests
{
    [STATestMethod]
    public void NavigateAcrossSessionStates_RoutesScreensAndPresenceEvents()
    {
        // Arrange
        var application = new Application
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown
        };
        application.Resources["RoundedButtonStyle"] = new Style(typeof(Button));
        var navigation = new NavigationService();
        using var model = new MainViewModel(
            new ClientSessionContext { PlayerName = "PlayerOne" }, navigation,
            new StubMainWindowComponentFactory());
        var window = new MainWindow(model);
        application.MainWindow = window;

        try
        {
            // Act
            navigation.NavigateToFriendSearch();

            // Assert
            Assert.IsInstanceOfType<FriendSearchViewModel>(model.CurrentViewModel);

            // Act
            navigation.NavigateToFriendRequests();

            // Assert
            Assert.IsInstanceOfType<FriendRequestsViewModel>(model.CurrentViewModel);

            // Act
            navigation.NavigateToMainMenu();
            ViewModelBase lobby = model.CurrentViewModel;
            navigation.NavigateToCreatePrivateRoom();
            navigation.NavigateToJoinPrivateRoom();
            navigation.NavigateToGameHistory();
            navigation.NavigateToProfileCustomization();
            navigation.OpenChangePasswordDialog();

            // Assert
            Assert.AreSame(lobby, model.CurrentViewModel);
            Assert.IsNull(model.CurrentDialogViewModel);

            // Act
            navigation.OpenOptionsDialog();

            // Assert
            Assert.IsInstanceOfType<OptionsDialogViewModel>(model.CurrentDialogViewModel);

            // Act
            navigation.CloseDialog();

            // Assert
            Assert.IsFalse(model.IsDialogVisible);

            VerifyRegisteredNavigation(window, navigation);
        }
        finally
        {
            window.DataContext = null;
            model.Dispose();
            application.Shutdown();
        }
    }

    private static void VerifyRegisteredNavigation(
        MainWindow window, NavigationService navigation)
    {
        var sessionClient = new ControlledSessionClient();
        using var model = new MainViewModel(
            new ClientSessionContext
            {
                PlayerName = "RegisteredPlayer",
                SessionToken = "session-token"
            }, navigation, new StubMainWindowComponentFactory
            {
                SessionClient = sessionClient,
                RoomInvitations = new RoomInvitationsViewModel(navigation,
                    new StubRoomInvitationsClient(), new RoomInvitationsNavigationContext(
                        RoomInvitationsNavigationContext.IncomingRoomId))
            });
        window.DataContext = model;

        navigation.NavigateToCreatePrivateRoom();
        Assert.IsInstanceOfType<CreatePrivateRoomViewModel>(model.CurrentViewModel);

        navigation.NavigateToCreatePrivateRoomForInvitation(17);
        var createRoom = (CreatePrivateRoomViewModel)model.CurrentViewModel;
        Assert.AreEqual(17, createRoom.InvitationRecipientUserId);

        navigation.NavigateToJoinPrivateRoom();
        Assert.IsInstanceOfType<JoinPrivateRoomViewModel>(model.CurrentViewModel);

        navigation.NavigateToFriendSearch();
        Assert.IsInstanceOfType<FriendSearchViewModel>(model.CurrentViewModel);

        navigation.NavigateToFriendRequests();
        Assert.IsInstanceOfType<FriendRequestsViewModel>(model.CurrentViewModel);

        navigation.OpenChangePasswordDialog();
        Assert.IsInstanceOfType<ChangePasswordDialogViewModel>(
            model.CurrentDialogViewModel);
        navigation.CloseDialog();

        navigation.NavigateToMainMenu();
        VerifyPresenceUpdates(model, sessionClient);
    }

    private static void VerifyPresenceUpdates(
        MainViewModel model, ControlledSessionClient sessionClient)
    {
        Assert.IsNotNull(sessionClient.Callbacks);
        model.RoomInvitations?.Dispose();
        var snapshot = new FriendPresenceSnapshot();
        snapshot.Friends.Add(new FriendPresence
        {
            UserId = 17,
            UserName = "FirstName",
            IsOnline = false
        });

        sessionClient.Callbacks.EventReceived(new SessionServerEvent
        {
            FriendPresenceSnapshot = snapshot
        });
        Assert.HasCount(1, model.Friends);
        Assert.AreEqual("FirstName", model.Friends[0].UserName);

        sessionClient.Callbacks.EventReceived(new SessionServerEvent
        {
            FriendPresenceChanged = new FriendPresenceChanged
            {
                Friend = new FriendPresence
                {
                    UserId = 17,
                    UserName = "UpdatedName",
                    IsOnline = true
                }
            }
        });
        Assert.HasCount(1, model.Friends);
        Assert.AreEqual("UpdatedName", model.Friends[0].UserName);
        Assert.IsTrue(model.Friends[0].IsOnline);

        sessionClient.Callbacks.EventReceived(new SessionServerEvent
        {
            FriendshipRemoved = new FriendshipRemoved { FriendUserId = 17 }
        });
        Assert.IsEmpty(model.Friends);

        sessionClient.Callbacks.ConnectionFailed(ClientFailureReason.Unavailable);
        var lobby = (RegisteredPlayerLobbyViewModel)model.CurrentViewModel;
        Assert.IsFalse(string.IsNullOrWhiteSpace(lobby.PresenceStatus));
    }

    private sealed class ControlledSessionClient : ISessionClient
    {
        public SessionRealtimeCallbacks? Callbacks { get; private set; }

        public async Task RunRealtimeAsync(SessionRealtimeCallbacks callbacks,
            CancellationToken cancellationToken)
        {
            Callbacks = callbacks;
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
            return Task.CompletedTask;
        }
    }
}
