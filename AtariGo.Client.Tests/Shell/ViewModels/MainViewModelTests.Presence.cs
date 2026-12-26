using System.Globalization;
using System.Reflection;

using AtariGo.Client.Features.Lobby.ViewModels;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Shell.ViewModels;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Tests.Shell.Support;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Shell.ViewModels;

public sealed partial class MainViewModelTests
{
    [TestMethod]
    public void Constructor_BeforeFirstPresenceSnapshot_ShowsLoadingMessage()
    {
        // Arrange
        using MainViewModel model = CreatePresenceModel();

        // Act
        string message = ((RegisteredPlayerLobbyViewModel)model.CurrentViewModel).PresenceStatus;

        // Assert
        Assert.AreEqual(GetPresenceMessage("Presence_Msg_Loading"), message);
    }

    [TestMethod]
    public void ApplySessionEvent_FirstFriendAfterEmptySnapshot_ClearsEmptyMessage()
    {
        // Arrange
        using MainViewModel model = CreatePresenceModel();
        ApplyPresenceEvent(model, new SessionServerEvent
        {
            FriendPresenceSnapshot = new FriendPresenceSnapshot()
        });

        // Act
        ApplyPresenceEvent(model, new SessionServerEvent
        {
            FriendPresenceChanged = new FriendPresenceChanged { Friend = CreatePresenceFriend() }
        });

        // Assert
        Assert.AreEqual(string.Empty,
            ((RegisteredPlayerLobbyViewModel)model.CurrentViewModel).PresenceStatus);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Friends_LastFriendRemoved_ShowsEmptyMessage(bool serverEvent)
    {
        // Arrange
        using MainViewModel model = CreatePresenceModel();
        ApplyPresenceEvent(model, CreatePresenceSnapshot(1));

        // Act
        if (serverEvent)
        {
            ApplyPresenceEvent(model, new SessionServerEvent
            {
                FriendshipRemoved = new FriendshipRemoved { FriendUserId = 17 }
            });
        }
        else
        {
            model.Friends.RemoveAt(0);
        }

        // Assert
        Assert.AreEqual(GetPresenceMessage("Presence_Msg_Empty"),
            ((RegisteredPlayerLobbyViewModel)model.CurrentViewModel).PresenceStatus);
    }

    [TestMethod]
    public void Friends_RemovedWhileDisconnected_PreservesConnectionFailure()
    {
        // Arrange
        using MainViewModel model = CreatePresenceModel();
        ApplyPresenceEvent(model, CreatePresenceSnapshot(1));
        ReportPresenceFailure(model);

        // Act
        model.Friends.Clear();

        // Assert
        Assert.AreEqual(GetPresenceMessage("Connection_Err_Unavailable"),
            ((RegisteredPlayerLobbyViewModel)model.CurrentViewModel).PresenceStatus);
    }

    [TestMethod]
    [DataRow(0, "Presence_Msg_Empty")]
    [DataRow(1, "")]
    public void ApplySessionEvent_SnapshotAfterFailure_ReplacesConnectionMessage(
        int friendCount, string expectedResourceKey)
    {
        // Arrange
        using MainViewModel model = CreatePresenceModel();
        ReportPresenceFailure(model);

        // Act
        ApplyPresenceEvent(model, CreatePresenceSnapshot(friendCount));

        // Assert
        Assert.AreEqual(GetPresenceMessage(expectedResourceKey),
            ((RegisteredPlayerLobbyViewModel)model.CurrentViewModel).PresenceStatus);
    }

    private static MainViewModel CreatePresenceModel()
    {
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        RecordingNavigationProxy recorder = (RecordingNavigationProxy)navigation;
        recorder.RegisteredLobbyFactory = context => new RegisteredPlayerLobbyViewModel(
            navigation, new PendingLeaderboardClient(), context);
        return new MainViewModel(new ClientSessionContext
        {
            PlayerName = "PlayerOne",
            SessionToken = "session-token"
        }, navigation, new StubMainWindowComponentFactory
        {
            SessionClient = new RecordingSessionClient()
        });
    }

    private static void ApplyPresenceEvent(MainViewModel model, SessionServerEvent serverEvent)
    {
        MethodInfo method = typeof(MainViewModel).GetMethod("ApplySessionEvent",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        method.Invoke(model, new object[] { serverEvent });
    }

    private static void ReportPresenceFailure(MainViewModel model)
    {
        MethodInfo method = typeof(MainViewModel).GetMethod("HandleRealtimeFailure",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        method.Invoke(model, new object[] { ClientFailureReason.Unavailable });
    }

    private static SessionServerEvent CreatePresenceSnapshot(int friendCount)
    {
        FriendPresenceSnapshot snapshot = new FriendPresenceSnapshot();
        if (friendCount > 0)
        {
            snapshot.Friends.Add(CreatePresenceFriend());
        }
        return new SessionServerEvent { FriendPresenceSnapshot = snapshot };
    }

    private static FriendPresence CreatePresenceFriend()
    {
        return new FriendPresence { UserId = 17, UserName = "Friend", IsOnline = true };
    }

    private static string GetPresenceMessage(string resourceKey)
    {
        if (string.IsNullOrEmpty(resourceKey))
        {
            return string.Empty;
        }
        return Client.Properties.Resources.ResourceManager.GetString(resourceKey,
            CultureInfo.CurrentUICulture)!;
    }
}
