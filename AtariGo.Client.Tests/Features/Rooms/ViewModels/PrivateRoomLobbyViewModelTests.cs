using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;

using Grpc.Core;

using AtariGo.Client.Tests.Features.Rooms.Support;
using AtariGo.Client.Tests.Shared.Services.Transport;
using AtariGo.Client.Tests.Shared.ViewModels;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.Services;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Rooms.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class PrivateRoomLobbyViewModelTests
{
    [TestMethod]
    public async Task WatchRoomAsync_BlockedStart_NotifiesGuestOnlyOnceAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        RoomSnapshot blocked = client.Room.Clone();
        blocked.Notice = RoomNotice.ParticipantSuspended;
        blocked.Version++;
        client.Updates.Add(blocked);
        client.Updates.Add(blocked.Clone());
        RoomSnapshot started = blocked.Clone();
        started.Notice = RoomNotice.None;
        started.State = RoomState.Started;
        started.GameId = 42;
        started.Version++;
        client.Updates.Add(started);
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        using var model = new PrivateRoomLobbyViewModel(navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, false));

        // Act
        await model.WatchRoomAsync();

        // Assert
        Assert.AreEqual(1, ((RecordingNavigationProxy)navigation).Calls.Count(
            call => call == nameof(INavigationService.OpenDialog)));
    }

    [TestMethod]
    public async Task StartGameCommand_SuspendedAccount_ShowsNoticeWithoutSigningOutAsync()
    {
        // Arrange
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var failure = new RpcException(new Status(StatusCode.PermissionDenied, "Suspended"),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.AccountSuspended } });
        StubRoomsClient client = CreateWaitingClient();
        client.StartHandler = _ => Task.FromException(failure);
        using var model = new PrivateRoomLobbyViewModel(navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, true));

        // Act
        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        // Assert
        CollectionAssert.AreEqual(new[] { nameof(INavigationService.OpenDialog) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public void CaptureGoals_PrivateRoom_OffersAllowedSelections()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();

        // Act
        using PrivateRoomLobbyViewModel model = CreateLobby(client);

        // Assert
        CollectionAssert.AreEqual(new[] { 1, 3, 5 }, model.CaptureGoals.ToArray());
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void CanEditConfiguration_PrivateRoom_RequiresHost(bool host)
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();

        // Act
        using PrivateRoomLobbyViewModel model = CreateLobby(client, host);

        // Assert
        Assert.AreEqual(host, model.CanEditConfiguration);
    }

    [TestMethod]
    [DataRow(true, 5, true)]
    [DataRow(false, 5, false)]
    [DataRow(true, 2, false)]
    [DataRow(false, 2, false)]
    public void CanStartGame_SelectedCaptureGoal_RequiresHostAndAllowedGoal(
        bool host, int captureGoal, bool expectedCanStart)
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client, host);

        // Act
        model.SelectedCaptureGoal = captureGoal;

        // Assert
        Assert.AreEqual(expectedCanStart, model.CanStartGame);
    }

    [TestMethod]
    public async Task WatchRoomAsync_BackgroundUpdate_UsesCapturedUiContextAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        RoomSnapshot started = client.Room.Clone();
        started.State = RoomState.Started;
        started.GameId = 42;
        started.Version++;
        client.Updates.Add(started);
        RecordingSynchronizationContext context = new RecordingSynchronizationContext();
        SynchronizationContext? previous = SynchronizationContext.Current;
        PrivateRoomLobbyViewModel model;
        try
        {
            SynchronizationContext.SetSynchronizationContext(context);
            model = CreateLobby(client);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
        using (model)
        {
            // Act
            await model.WatchRoomAsync();
            // Assert
            Assert.IsTrue(context.SendCount > 0);
        }
    }

    [TestMethod]
    public async Task StartGameCommand_PendingConfiguration_ConfirmsBeforeStartingAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;

        // Act
        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        // Assert
        CollectionAssert.AreEqual(new[] { "Update", "Start" }, client.Operations);
        Assert.AreEqual(new UpdateRoomConfigurationRequest
        {
            RoomId = client.Room.RoomId,
            ExpectedVersion = client.Room.Version,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3, GameTimeSeconds = 600, TurnTimeSeconds = 30
            }
        }, client.UpdateRequest);
        Assert.AreEqual(new StartGameRequest
        {
            RoomId = client.Room.RoomId, ExpectedRoomVersion = client.Room.Version + 1
        }, client.StartRequest);
    }

    [TestMethod]
    public async Task StartGameCommand_UnchangedConfiguration_DoesNotSendRedundantUpdateAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client);

        // Act
        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        // Assert
        CollectionAssert.AreEqual(new[] { "Start" }, client.Operations);
        Assert.AreEqual(client.Room.Version, client.StartRequest?.ExpectedRoomVersion);
    }

    [TestMethod]
    public async Task StartGameCommand_Opponent_DoesNotModifyOrStartRoomAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client, false);
        model.SelectedCaptureGoal = 5;

        // Act
        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        // Assert
        Assert.HasCount(0, client.Operations);
    }

    [TestMethod]
    public async Task WatchRoomAsync_ParticipantsChange_PreservesPendingConfigurationAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        RoomSnapshot joined = client.Room.Clone();
        joined.Version++;
        joined.Participants[1].UserName = "New opponent";
        var processed = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        client.WatchHandler = (_, token) =>
            StreamRoomUntilCancellationAsync(joined, processed, token);
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 5;

        // Act
        Task observing = model.WatchRoomAsync();
        await processed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        model.Dispose();
        await observing;

        // Assert
        Assert.AreEqual(5, model.SelectedCaptureGoal);
        Assert.AreEqual(1, model.TargetCaptures);
        Assert.IsNull(client.UpdateRequest);
    }

    [TestMethod]
    public async Task WatchRoomAsync_StartReceived_OpensSharedBoardAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        RoomSnapshot started = client.Room.Clone();
        started.State = RoomState.Started;
        started.GameId = 42;
        started.Version++;
        client.Updates.Add(started);
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        using var model = new PrivateRoomLobbyViewModel(navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, false));

        // Act
        await model.WatchRoomAsync();

        // Assert
        CollectionAssert.AreEqual(new[] { nameof(INavigationService.NavigateToSharedGame) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public async Task StartGameCommand_UpdateUnconfirmed_RecoversWithoutStartingOrReplayingAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        client.UpdateHandler = _ => Task.FromException<RoomSnapshot>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Unconfirmed")));
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version++;
        recovered.Configuration.CaptureGoal = 3;
        client.Updates.Add(recovered);
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;

        // Act
        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        // Assert
        CollectionAssert.AreEqual(new[] { "Update" }, client.Operations);
        Assert.IsFalse(client.Observation!.HasFromVersion);
        Assert.AreEqual(3, model.TargetCaptures);
        Assert.IsNull(client.StartRequest);
        Assert.AreNotEqual(string.Empty, model.ErrorMessage);
    }

    [TestMethod]
    public async Task StartGameCommand_VersionConflict_RecoversAndRequiresAnotherClickAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        client.StartHandler = _ => Task.FromException(
            new RpcException(new Status(StatusCode.Aborted, "Changed")));
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version = 3;
        recovered.Configuration.CaptureGoal = 3;
        client.Updates.Add(recovered);
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;

        // Act
        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        // Assert
        CollectionAssert.AreEqual(new[] { "Update", "Start" }, client.Operations);
        Assert.AreEqual(3, model.TargetCaptures);
        Assert.AreNotEqual(string.Empty, model.ErrorMessage);
    }

    [TestMethod]
    [DataRow(false, RoomNotice.HostClosedRoom, "PrivateRoom_Msg_HostClosedRoom")]
    [DataRow(false, RoomNotice.None, "PrivateRoom_Msg_NoLongerAvailable")]
    [DataRow(false, RoomNotice.RoomExpired, "PrivateRoom_Msg_RoomExpired")]
    [DataRow(true, RoomNotice.RoomExpired, "PrivateRoom_Msg_RoomExpired")]
    [DataRow(true, RoomNotice.StartExpired, "PrivateRoom_Msg_StartExpired")]
    public async Task WatchRoomAsync_ClosedRoom_NotifiesPlayerInMainMenuAsync(
        bool isHost, RoomNotice notice, string messageKey)
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        RoomSnapshot closed = client.Room.Clone();
        closed.State = RoomState.Closed;
        closed.Notice = notice;
        closed.Version++;
        client.Updates.Add(closed);
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        using var model = new PrivateRoomLobbyViewModel(navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, isHost));

        // Act
        await model.WatchRoomAsync();

        // Assert
        var recorded = (RecordingNavigationProxy)navigation;
        CollectionAssert.AreEqual(new[]
        {
            nameof(INavigationService.NavigateToMainMenu), nameof(INavigationService.OpenDialog)
        }, recorded.Calls.ToArray());
        var dialog = (GameOverDialogViewModel)recorded.OpenedDialog!;
        Assert.AreEqual(Resources.ResourceManager.GetString(messageKey,
            CultureInfo.CurrentUICulture), dialog.Message);
    }

    [TestMethod]
    public async Task WatchRoomAsync_TransportFailure_ReturnsToLobbyAfterReconnectAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version++;
        recovered.Configuration.CaptureGoal = 5;
        client.WatchHandler = (_, token) => ObserveRecoveryAsync(client, recovered, token);
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        using var model = new PrivateRoomLobbyViewModel(navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, true));

        // Act
        await model.WatchRoomAsync();

        // Assert
        Assert.AreEqual(client.Room.RoomId, client.LeftRoomId);
        Assert.HasCount(2, client.Observations);
        Assert.IsFalse(client.Observations[1].HasFromVersion);
        CollectionAssert.AreEqual(new[]
        {
            nameof(INavigationService.NavigateToMainMenu), nameof(INavigationService.OpenDialog)
        }, ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public async Task
        Dispose_PendingConfigurationConfirmation_DoesNotStartOrApplyLateResponseAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        var completion = new TaskCompletionSource<RoomSnapshot>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        client.UpdateHandler = _ => completion.Task;
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;
        Task starting = CommandExecution.ExecuteAsync(model.StartGameCommand, null);
        RoomSnapshot confirmed = client.Room.Clone();
        confirmed.Version++;
        confirmed.Configuration.CaptureGoal = 3;

        // Act
        model.Dispose();
        completion.SetResult(confirmed);
        await starting;

        // Assert
        Assert.AreEqual(1, model.TargetCaptures);
        Assert.IsNull(client.StartRequest);
    }

    [TestMethod]
    public async Task LeaveRoomCommand_ConfirmedByServer_ReturnsToMenuAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        using var model = new PrivateRoomLobbyViewModel(navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, true));

        // Act
        await CommandExecution.ExecuteAsync(model.LeaveRoomCommand, null);

        // Assert
        Assert.AreEqual(client.Room.RoomId, client.LeftRoomId);
        CollectionAssert.AreEqual(new[] { nameof(INavigationService.NavigateToMainMenu) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task LeaveRoomCommand_ServerUnavailable_ReturnsLocallyAsync(bool isHost)
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        client.LeaveHandler = _ => Task.FromException(new RpcException(
            new Status(StatusCode.Unavailable, "Server unavailable.")));
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using PrivateRoomLobbyViewModel model = new PrivateRoomLobbyViewModel(navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, isHost));

        // Act
        await CommandExecution.ExecuteAsync(model.LeaveRoomCommand, null);

        // Assert
        Assert.AreEqual(1, ((RecordingNavigationProxy)navigation).Calls.Count(
            call => call == nameof(INavigationService.NavigateToMainMenu)));
    }

    [TestMethod]
    public async Task WatchRoomAsync_Disconnected_ShowsWarningAndDisablesBothChannelsAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        client.Room.Participants.RemoveAt(1);
        client.WatchHandler = (_, _) => FailedStream();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        using var session = new PrivateRoomSession(client, client.Room, clock);
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        using var lobby = new PrivateRoomLobbyViewModel(navigation, session,
            new PrivateRoomNavigationContext(client.Room, true));
        var context = new RoomInvitationsNavigationContext(client.Room.RoomId)
        {
            InvitationRecipientUserId = 7
        };
        context.Friends.Add(new FriendItemViewModel(7, "Friend", true));
        var invitations = new RoomInvitationsViewModel(navigation,
            new StubRoomInvitationsClient(), context);
        lobby.AttachInvitations(invitations);
        bool couldSend = invitations.CanSend && invitations.CanSendEmail;

        // Act
        Task observing = lobby.WatchRoomAsync();
        await clock.RecoveryStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.IsTrue(couldSend);
        Assert.IsTrue(invitations.IsOpen);
        Assert.IsTrue(invitations.IsRoomDisconnected);
        Assert.IsFalse(invitations.CanSend);
        Assert.IsFalse(invitations.CanSendEmail);
        Assert.IsTrue(invitations.CanInteract);
        lobby.Dispose();
        await observing.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [TestMethod]
    public void AttachInvitations_FullRoom_DisablesInvitationsWithoutConnectionWarning()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel lobby = CreateLobby(client);
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var context = new RoomInvitationsNavigationContext(client.Room.RoomId);
        var invitations = new RoomInvitationsViewModel(navigation,
            new StubRoomInvitationsClient(), context);

        // Act
        lobby.AttachInvitations(invitations);

        // Assert
        Assert.IsFalse(invitations.CanSend);
        Assert.IsFalse(invitations.IsRoomDisconnected);
    }

    [TestMethod]
    public async Task LeaveRoomCommand_Disconnected_DoesNotWaitForAnotherRemoteLeaveAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        client.WatchHandler = (_, _) => FailedStream();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using PrivateRoomLobbyViewModel model = new PrivateRoomLobbyViewModel(navigation,
            session, new PrivateRoomNavigationContext(client.Room, true));
        TaskCompletionSource disconnected = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        session.Updated += update =>
        {
            if (!update.IsSynchronized)
            {
                disconnected.TrySetResult();
            }
        };
        Task observing = model.WatchRoomAsync();
        await disconnected.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Act
        await CommandExecution.ExecuteAsync(model.LeaveRoomCommand, null);
        await observing.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.AreEqual(0, client.LeftRoomId);
    }

    [TestMethod]
    public async Task WatchRoomAsync_RecoveryExpired_ReturnsToLobbyAsync()
    {
        // Arrange
        StubRoomsClient client = CreateWaitingClient();
        client.WatchHandler = (_, _) => FailedStream();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room, clock);
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using PrivateRoomLobbyViewModel model = new PrivateRoomLobbyViewModel(navigation,
            session, new PrivateRoomNavigationContext(client.Room, true));
        Task observing = model.WatchRoomAsync();
        await clock.RecoveryStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Act
        clock.Advance(TimeSpan.FromSeconds(30));
        await observing.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.AreEqual(1, ((RecordingNavigationProxy)navigation).Calls.Count(
            call => call == nameof(INavigationService.NavigateToMainMenu)));
    }

    private static StubRoomsClient CreateWaitingClient()
    {
        var client = new StubRoomsClient();
        client.Room.State = RoomState.Waiting;
        client.Room.Configuration = new RoomConfiguration
        {
            CaptureGoal = 1,
            GameTimeSeconds = 600,
            TurnTimeSeconds = 30
        };
        client.Room.Participants.Add(new RoomParticipant { UserName = "Host", IsHost = true });
        client.Room.Participants.Add(new RoomParticipant { UserName = "Guest" });
        return client;
    }

    private static PrivateRoomLobbyViewModel CreateLobby(StubRoomsClient client, bool host = true)
    {
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        return new PrivateRoomLobbyViewModel(navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, host));
    }

    private static async IAsyncEnumerable<RoomSnapshot> StreamRooms(
        IEnumerable<RoomSnapshot> rooms,
        [EnumeratorCancellation] CancellationToken token)
    {
        foreach (RoomSnapshot room in rooms)
        {
            yield return room;
        }

        await Task.Delay(Timeout.InfiniteTimeSpan, token);
    }

    private static async IAsyncEnumerable<RoomSnapshot> FailedStream()
    {
        await Task.FromException(new RpcException(
            new Status(StatusCode.Unavailable, "Disconnected")));
        yield break;
    }

    private static async IAsyncEnumerable<RoomSnapshot> StreamRoomUntilCancellationAsync(
        RoomSnapshot room, TaskCompletionSource processed,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        yield return room;
        processed.TrySetResult();
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
    }

    private static IAsyncEnumerable<RoomSnapshot> ObserveRecoveryAsync(
        StubRoomsClient client, RoomSnapshot recovered, CancellationToken cancellationToken)
    {
        if (client.Observations.Count == 1)
        {
            return FailedStream();
        }
        return StreamRooms(new[] { recovered }, cancellationToken);
    }
}
