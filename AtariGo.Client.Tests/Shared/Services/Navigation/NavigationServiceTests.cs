using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

using AtariGo.Client.Features.Authentication.ViewModels;
using AtariGo.Client.Features.Lobby.ViewModels;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Features.Sessions.Services;
using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shared.ViewModels;
using AtariGo.Client.Shared.ViewModels.Dialogs;
using AtariGo.Client.Shell.ViewModels;
using AtariGo.Client.Shell.Views;
using AtariGo.Client.Tests.Features.Rooms.Support;
using AtariGo.Client.Tests.Shell.Support;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Shared.Services.Navigation;

[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
public sealed partial class NavigationServiceTests
{
    private const int FriendUserId = 17;
    private static readonly Lazy<Dispatcher> SharedDispatcher = new Lazy<Dispatcher>(
        StartSharedStaDispatcher);

    [STATestMethod]
    public void NavigateToFriendSearch_GuestSession_ShowsFriendSearch()
    {
        var actual = RunWithGuestSession((navigation, model) =>
        {
            navigation.NavigateToFriendSearch();
            return model.CurrentViewModel;
        });

        Assert.IsInstanceOfType<FriendSearchViewModel>(actual);
    }

    [STATestMethod]
    public void NavigateToFriendRequests_GuestSession_ShowsFriendRequests()
    {
        var actual = RunWithGuestSession((navigation, model) =>
        {
            navigation.NavigateToFriendRequests();
            return model.CurrentViewModel;
        });

        Assert.IsInstanceOfType<FriendRequestsViewModel>(actual);
    }

    [STATestMethod]
    public void OpenChangePasswordDialog_GuestSession_DoesNotOpenDialog()
    {
        var actual = RunWithGuestSession((navigation, model) =>
        {
            navigation.OpenChangePasswordDialog();
            return model.CurrentDialogViewModel;
        });

        Assert.IsNull(actual);
    }

    [STATestMethod]
    public void OpenOptionsDialog_GuestSession_OpensOptionsDialog()
    {
        var actual = RunWithGuestSession((navigation, model) =>
        {
            navigation.OpenOptionsDialog();
            return model.CurrentDialogViewModel;
        });

        Assert.IsInstanceOfType<OptionsDialogViewModel>(actual);
    }

    [STATestMethod]
    public void CloseDialog_GuestSession_HidesDialog()
    {
        var actual = RunWithGuestSession((navigation, model) =>
        {
            navigation.OpenOptionsDialog();
            navigation.CloseDialog();
            return model.IsDialogVisible;
        });

        Assert.IsFalse(actual);
    }

    [STATestMethod]
    public void NavigateToCreatePrivateRoom_RegisteredSession_ShowsCreateRoom()
    {
        var actual = RunWithRegisteredSession((navigation, model, _) =>
        {
            navigation.NavigateToCreatePrivateRoom();
            return model.CurrentViewModel;
        });

        Assert.IsInstanceOfType<CreatePrivateRoomViewModel>(actual);
    }

    [STATestMethod]
    public void NavigateToCreatePrivateRoomForInvitation_RegisteredSession_SetsRecipientUserId()
    {
        var actual = RunWithRegisteredSession((navigation, model, _) =>
        {
            navigation.NavigateToCreatePrivateRoomForInvitation(FriendUserId);
            return ((CreatePrivateRoomViewModel)model.CurrentViewModel).InvitationRecipientUserId;
        });

        Assert.AreEqual(FriendUserId, actual);
    }

    [STATestMethod]
    public void NavigateToJoinPrivateRoom_RegisteredSession_ShowsJoinRoom()
    {
        var actual = RunWithRegisteredSession((navigation, model, _) =>
        {
            navigation.NavigateToJoinPrivateRoom();
            return model.CurrentViewModel;
        });

        Assert.IsInstanceOfType<JoinPrivateRoomViewModel>(actual);
    }

    [STATestMethod]
    public void NavigateToFriendSearch_RegisteredSession_ShowsFriendSearch()
    {
        var actual = RunWithRegisteredSession((navigation, model, _) =>
        {
            navigation.NavigateToFriendSearch();
            return model.CurrentViewModel;
        });

        Assert.IsInstanceOfType<FriendSearchViewModel>(actual);
    }

    [STATestMethod]
    public void NavigateToFriendRequests_RegisteredSession_ShowsFriendRequests()
    {
        var actual = RunWithRegisteredSession((navigation, model, _) =>
        {
            navigation.NavigateToFriendRequests();
            return model.CurrentViewModel;
        });

        Assert.IsInstanceOfType<FriendRequestsViewModel>(actual);
    }

    [STATestMethod]
    public void OpenChangePasswordDialog_RegisteredSession_OpensChangePasswordDialog()
    {
        var actual = RunWithRegisteredSession((navigation, model, _) =>
        {
            navigation.OpenChangePasswordDialog();
            return model.CurrentDialogViewModel;
        });

        Assert.IsInstanceOfType<ChangePasswordDialogViewModel>(actual);
    }

    [STATestMethod]
    [DataRow(nameof(INavigationService.NavigateToCreatePrivateRoom))]
    [DataRow(nameof(INavigationService.NavigateToJoinPrivateRoom))]
    [DataRow(nameof(INavigationService.NavigateToGameHistory))]
    [DataRow(nameof(INavigationService.NavigateToProfileCustomization))]
    [DataRow(nameof(INavigationService.OpenChangePasswordDialog))]
    public void NavigateToRestrictedScreens_GuestSession_KeepsLobbyActive(string operation)
    {
        bool keptLobby = RunWithGuestSession((navigation, model) =>
        {
            ViewModelBase lobby = model.CurrentViewModel;
            typeof(NavigationService).GetMethod(operation)!.Invoke(navigation, null);
            return ReferenceEquals(lobby, model.CurrentViewModel);
        });

        Assert.IsTrue(keptLobby);
    }

    [STATestMethod]
    public void GuestSession_InitialContext_UsesGuestIdentity()
    {
        bool isGuest = RunWithGuestSession((_, model) => model.IsGuest);

        Assert.IsTrue(isGuest);
    }

    [STATestMethod]
    public void RegisteredSession_StartsRealtimeCallbacks()
    {
        bool started = RunWithRegisteredSession((_, _, client) => client.Callbacks is not null);

        Assert.IsTrue(started);
    }

    [STATestMethod]
    public void PresenceSnapshot_AddsFriendToList()
    {
        var actual = RunWithRegisteredSession((_, model, client) =>
        {
            PublishInitialPresence(model, client);
            return model.Friends.Count;
        });

        Assert.AreEqual(1, actual);
    }

    [STATestMethod]
    public void PresenceSnapshot_SetsInitialFriendUserName()
    {
        var actual = RunWithRegisteredSession((_, model, client) =>
        {
            PublishInitialPresence(model, client);
            return model.Friends[0].UserName;
        });

        Assert.AreEqual("FirstName", actual);
    }

    [STATestMethod]
    public void PresenceChanged_UpdatesFriendUserName()
    {
        var actual = RunWithRegisteredSession((_, model, client) =>
        {
            PublishInitialPresence(model, client);
            client.Callbacks!.EventReceived(CreateChangedEvent());
            return model.Friends[0].UserName;
        });

        Assert.AreEqual("UpdatedName", actual);
    }

    [STATestMethod]
    public void PresenceChanged_UpdatesFriendOnlineStatus()
    {
        var actual = RunWithRegisteredSession((_, model, client) =>
        {
            PublishInitialPresence(model, client);
            client.Callbacks!.EventReceived(CreateChangedEvent());
            return model.Friends[0].IsOnline;
        });

        Assert.IsTrue(actual);
    }

    [STATestMethod]
    public void FriendshipRemoved_RemovesFriendFromList()
    {
        var actual = RunWithRegisteredSession((_, model, client) =>
        {
            PublishInitialPresence(model, client);
            client.Callbacks!.EventReceived(CreateRemovedEvent());
            return model.Friends.Count;
        });

        Assert.AreEqual(0, actual);
    }

    [STATestMethod]
    public void ConnectionFailed_ShowsPresenceStatusMessage()
    {
        var actual = RunWithRegisteredSession((_, model, client) =>
        {
            model.RoomInvitations?.Dispose();
            client.Callbacks!.ConnectionFailed(ClientFailureReason.Unavailable);
            return ((RegisteredPlayerLobbyViewModel)model.CurrentViewModel).PresenceStatus;
        });

        Assert.IsFalse(string.IsNullOrWhiteSpace(actual));
    }

    private static Dispatcher StartSharedStaDispatcher()
    {
        var ready = new TaskCompletionSource<Dispatcher>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        Thread thread = new Thread(() => RunSharedDispatcher(ready))
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return ready.Task.GetAwaiter().GetResult();
    }

    private static void RunSharedDispatcher(TaskCompletionSource<Dispatcher> ready)
    {
        try
        {
            Application application = new Application
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown
            };
            application.Resources["RoundedButtonStyle"] = new Style(typeof(Button));
            application.Resources["AuthenticationButtonStyle"] = new Style(typeof(Button));
            ready.SetResult(application.Dispatcher);
            Dispatcher.Run();
        }
        catch (Exception exception)
        {
            ready.TrySetException(exception);
        }
    }

    private static TResult RunWithGuestSession<TResult>(
        Func<NavigationService, MainViewModel, TResult> test)
    {
        return SharedDispatcher.Value.Invoke(() => ExecuteGuestSession(test));
    }

    private static TResult ExecuteGuestSession<TResult>(
        Func<NavigationService, MainViewModel, TResult> test)
    {
        NavigationService navigation = new NavigationService();
        using MainViewModel model = new MainViewModel(
            new ClientSessionContext { IsGuest = true, PlayerName = "Guest-PlayerOne" },
            navigation,
            new StubMainWindowComponentFactory());
        MainWindow window = new MainWindow(model);
        Application.Current.MainWindow = window;
        try
        {
            return test(navigation, model);
        }
        finally
        {
            CloseLoginWindows();
            window.DataContext = null;
            window.Close();
        }
    }

    private static TResult RunWithRegisteredSession<TResult>(
        Func<NavigationService, MainViewModel, ControlledSessionClient, TResult> test)
    {
        return SharedDispatcher.Value.Invoke(() => ExecuteRegisteredSession(test));
    }

    private static TResult ExecuteRegisteredSession<TResult>(
        Func<NavigationService, MainViewModel, ControlledSessionClient, TResult> test)
    {
        NavigationService navigation = new NavigationService();
        ControlledSessionClient client = new ControlledSessionClient();
        using MainViewModel model = CreateRegisteredModel(navigation, client);
        MainWindow window = new MainWindow(model);
        Application.Current.MainWindow = window;
        try
        {
            return test(navigation, model, client);
        }
        finally
        {
            window.DataContext = null;
            window.Close();
        }
    }

    private static MainViewModel CreateRegisteredModel(
        NavigationService navigation, ControlledSessionClient client)
    {
        return new MainViewModel(
            new ClientSessionContext
            {
                PlayerName = "RegisteredPlayer",
                SessionToken = "session-token"
            },
            navigation,
            new StubMainWindowComponentFactory
            {
                SessionClient = client,
                RoomInvitations = new RoomInvitationsViewModel(navigation,
                    new StubRoomInvitationsClient(),
                    new RoomInvitationsNavigationContext(
                        RoomInvitationsNavigationContext.IncomingRoomId))
            });
    }

    private static void PublishInitialPresence(MainViewModel model, ControlledSessionClient client)
    {
        model.RoomInvitations?.Dispose();
        FriendPresenceSnapshot snapshot = new FriendPresenceSnapshot();
        snapshot.Friends.Add(new FriendPresence
        {
            UserId = FriendUserId, UserName = "FirstName", IsOnline = false
        });
        client.Callbacks!.EventReceived(new SessionServerEvent { FriendPresenceSnapshot = snapshot });
    }

    private static SessionServerEvent CreateChangedEvent()
    {
        return new SessionServerEvent
        {
            FriendPresenceChanged = new FriendPresenceChanged
            {
                Friend = new FriendPresence
                {
                    UserId = FriendUserId, UserName = "UpdatedName", IsOnline = true
                }
            }
        };
    }

    private static SessionServerEvent CreateRemovedEvent()
    {
        return new SessionServerEvent
        {
            FriendshipRemoved = new FriendshipRemoved { FriendUserId = FriendUserId }
        };
    }
    private sealed class ControlledSessionClient : ISessionClient
    {
        public SessionRealtimeCallbacks? Callbacks { get; private set; }

        public async Task RunRealtimeAsync(
            SessionRealtimeCallbacks callbacks,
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
