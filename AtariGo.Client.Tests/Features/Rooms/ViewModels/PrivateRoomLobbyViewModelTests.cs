using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;

using Grpc.Core;

using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.Services;
using AtariGo.Client.Features.Rooms.ViewModels;
using AtariGo.Client.Features.Social.ViewModels;
using AtariGo.Client.Properties;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Navigation;
using AtariGo.Client.Tests.Features.Rooms.Support;
using AtariGo.Client.Tests.Shared.Commands;
using AtariGo.Client.Tests.Shared.Services.Navigation;
using AtariGo.Client.Tests.Shared.Services.Transport;
using AtariGo.Client.Tests.Shared.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Rooms.ViewModels;

[TestClass]
[TestCategory("Unit")]
public sealed class PrivateRoomLobbyViewModelTests
{
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    public async Task WatchRoomAsync_BlockedStart_NotifiesGuestOnlyOnceAsync()
    {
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

        await model.WatchRoomAsync();

        Assert.ContainsSingle(
            call => call == nameof(INavigationService.OpenDialog),
            ((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    public async Task StartGameCommand_SuspendedAccount_ShowsNoticeWithoutSigningOutAsync()
    {
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var failure = new RpcException(new Status(StatusCode.PermissionDenied, "Suspended"),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.AccountSuspended } });
        StubRoomsClient client = CreateWaitingClient();
        client.StartHandler = _ => Task.FromException(failure);
        using var model = new PrivateRoomLobbyViewModel(navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, true));

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.AreSequenceEqual(
            new[] { nameof(INavigationService.OpenDialog) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public void CaptureGoals_PrivateRoom_OffersAllowedSelections()
    {
        StubRoomsClient client = CreateWaitingClient();

        using PrivateRoomLobbyViewModel model = CreateLobby(client);

        Assert.AreSequenceEqual(new[] { 1, 3, 5 }, model.CaptureGoals.ToArray());
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void CanEditConfiguration_PrivateRoom_RequiresHost(bool host)
    {
        StubRoomsClient client = CreateWaitingClient();

        using PrivateRoomLobbyViewModel model = CreateLobby(client, host);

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
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client, host);

        model.SelectedCaptureGoal = captureGoal;

        Assert.AreEqual(expectedCanStart, model.CanStartGame);
    }

    [TestMethod]
    public async Task WatchRoomAsync_BackgroundUpdate_UsesCapturedUiContextAsync()
    {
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
            await model.WatchRoomAsync();

            Assert.IsGreaterThan(0, context.SendCount);
        }
    }

    [TestMethod]
    public async Task StartGameCommand_PendingConfiguration_ConfirmsBeforeStartingAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.AreSequenceEqual(new[] { "Update", "Start" }, client.Operations);
    }

    [TestMethod]
    public async Task StartGameCommand_PendingConfiguration_SendsConfigurationAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.AreEqual(new UpdateRoomConfigurationRequest
        {
            RoomId = client.Room.RoomId,
            ExpectedVersion = client.Room.Version,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = 3,
                GameTimeSeconds = 600,
                TurnTimeSeconds = 30
            }
        }, client.UpdateRequest);
    }

    [TestMethod]
    public async Task StartGameCommand_PendingConfiguration_StartsConfirmedVersionAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.AreEqual(new StartGameRequest
        {
            RoomId = client.Room.RoomId,
            ExpectedRoomVersion = client.Room.Version + 1
        }, client.StartRequest);
    }

    [TestMethod]
    public async Task StartGameCommand_UnchangedConfiguration_DoesNotSendRedundantUpdateAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client);

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.AreSequenceEqual(new[] { "Start" }, client.Operations);
    }

    [TestMethod]
    public async Task StartGameCommand_UnchangedConfiguration_StartsCurrentVersionAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client);

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.AreEqual(client.Room.Version, client.StartRequest?.ExpectedRoomVersion);
    }

    [TestMethod]
    public async Task StartGameCommand_Opponent_DoesNotModifyOrStartRoomAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client, false);
        model.SelectedCaptureGoal = 5;

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.IsEmpty(client.Operations);
    }

    [TestMethod]
    public async Task WatchRoomAsync_ParticipantsChange_PreservesSelectionAsync()
    {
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

        Task observing = model.WatchRoomAsync();
        await processed.Task.WaitAsync(completionTimeout);
        model.Dispose();
        await observing;

        Assert.AreEqual(5, model.SelectedCaptureGoal);
    }

    [TestMethod]
    public async Task WatchRoomAsync_ParticipantsChange_PreservesConfirmedGoalAsync()
    {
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

        Task observing = model.WatchRoomAsync();
        await processed.Task.WaitAsync(completionTimeout);
        model.Dispose();
        await observing;

        Assert.AreEqual(1, model.TargetCaptures);
    }

    [TestMethod]
    public async Task WatchRoomAsync_ParticipantsChange_DoesNotUpdateConfigurationAsync()
    {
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

        Task observing = model.WatchRoomAsync();
        await processed.Task.WaitAsync(completionTimeout);
        model.Dispose();
        await observing;

        Assert.IsNull(client.UpdateRequest);
    }

    [TestMethod]
    public async Task WatchRoomAsync_StartReceived_OpensSharedBoardAsync()
    {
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

        await model.WatchRoomAsync();

        Assert.AreSequenceEqual(
            new[] { nameof(INavigationService.NavigateToSharedGame) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public async Task StartGameCommand_UpdateUnconfirmed_DoesNotReplayUpdateAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        client.UpdateHandler = _ => Task.FromException<RoomSnapshot>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Unconfirmed")));
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version++;
        recovered.Configuration.CaptureGoal = 3;
        client.Updates.Add(recovered);
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.AreSequenceEqual(new[] { "Update" }, client.Operations);
    }

    [TestMethod]
    public async Task StartGameCommand_UpdateUnconfirmed_RequestsFullSnapshotAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        client.UpdateHandler = _ => Task.FromException<RoomSnapshot>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Unconfirmed")));
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version++;
        recovered.Configuration.CaptureGoal = 3;
        client.Updates.Add(recovered);
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.IsFalse(client.Observation!.HasFromVersion);
    }

    [TestMethod]
    public async Task StartGameCommand_UpdateUnconfirmed_AppliesRecoveredGoalAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        client.UpdateHandler = _ => Task.FromException<RoomSnapshot>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Unconfirmed")));
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version++;
        recovered.Configuration.CaptureGoal = 3;
        client.Updates.Add(recovered);
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.AreEqual(3, model.TargetCaptures);
    }

    [TestMethod]
    public async Task StartGameCommand_UpdateUnconfirmed_DoesNotStartGameAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        client.UpdateHandler = _ => Task.FromException<RoomSnapshot>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Unconfirmed")));
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version++;
        recovered.Configuration.CaptureGoal = 3;
        client.Updates.Add(recovered);
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.IsNull(client.StartRequest);
    }

    [TestMethod]
    public async Task StartGameCommand_UpdateUnconfirmed_ShowsErrorAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        client.UpdateHandler = _ => Task.FromException<RoomSnapshot>(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Unconfirmed")));
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version++;
        recovered.Configuration.CaptureGoal = 3;
        client.Updates.Add(recovered);
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.AreNotEqual(string.Empty, model.ErrorMessage);
    }

    [TestMethod]
    public async Task StartGameCommand_VersionConflict_StartsOnlyAfterAnotherClickAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        client.StartHandler = _ => Task.FromException(
            new RpcException(new Status(StatusCode.Aborted, "Changed")));
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version = 3;
        recovered.Configuration.CaptureGoal = 3;
        client.Updates.Add(recovered);
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.AreSequenceEqual(new[] { "Update", "Start" }, client.Operations);
    }

    [TestMethod]
    public async Task StartGameCommand_VersionConflict_AppliesRecoveredGoalAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        client.StartHandler = _ => Task.FromException(
            new RpcException(new Status(StatusCode.Aborted, "Changed")));
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version = 3;
        recovered.Configuration.CaptureGoal = 3;
        client.Updates.Add(recovered);
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.AreEqual(3, model.TargetCaptures);
    }

    [TestMethod]
    public async Task StartGameCommand_VersionConflict_ShowsErrorAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        client.StartHandler = _ => Task.FromException(
            new RpcException(new Status(StatusCode.Aborted, "Changed")));
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version = 3;
        recovered.Configuration.CaptureGoal = 3;
        client.Updates.Add(recovered);
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;

        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);

        Assert.AreNotEqual(string.Empty, model.ErrorMessage);
    }

    [TestMethod]
    [DataRow(false, RoomNotice.HostClosedRoom, "PrivateRoom_Msg_HostClosedRoom")]
    [DataRow(false, RoomNotice.None, "PrivateRoom_Msg_NoLongerAvailable")]
    [DataRow(false, RoomNotice.RoomExpired, "PrivateRoom_Msg_RoomExpired")]
    [DataRow(true, RoomNotice.RoomExpired, "PrivateRoom_Msg_RoomExpired")]
    [DataRow(true, RoomNotice.StartExpired, "PrivateRoom_Msg_StartExpired")]
    public async Task WatchRoomAsync_ClosedRoom_ReturnsToMenuBeforeNoticeAsync(
        bool isHost, RoomNotice notice, string messageKey)
    {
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

        await model.WatchRoomAsync();

        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;
        Assert.AreSequenceEqual(
            new[]
            {
                nameof(INavigationService.NavigateToMainMenu), nameof(INavigationService.OpenDialog)
            },
            recorded.Calls.ToArray());
    }

    [TestMethod]
    [DataRow(false, RoomNotice.HostClosedRoom, "PrivateRoom_Msg_HostClosedRoom")]
    [DataRow(false, RoomNotice.None, "PrivateRoom_Msg_NoLongerAvailable")]
    [DataRow(false, RoomNotice.RoomExpired, "PrivateRoom_Msg_RoomExpired")]
    [DataRow(true, RoomNotice.RoomExpired, "PrivateRoom_Msg_RoomExpired")]
    [DataRow(true, RoomNotice.StartExpired, "PrivateRoom_Msg_StartExpired")]
    public async Task WatchRoomAsync_ClosedRoom_ShowsLocalizedNoticeAsync(
        bool isHost, RoomNotice notice, string messageKey)
    {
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

        await model.WatchRoomAsync();

        RecordingNavigationProxy recorded = (RecordingNavigationProxy)navigation;

        GameOverDialogViewModel dialog = (GameOverDialogViewModel)recorded.OpenedDialog!;
        Assert.AreEqual(Resources.ResourceManager.GetString(messageKey,
            CultureInfo.CurrentUICulture), dialog.Message);
    }

    [TestMethod]
    public async Task WatchRoomAsync_TransportFailure_LeavesCurrentRoomAsync()
    {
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

        await model.WatchRoomAsync();

        Assert.AreEqual(client.Room.RoomId, client.LeftRoomId);
    }

    [TestMethod]
    public async Task WatchRoomAsync_TransportFailure_RetriesObservationOnceAsync()
    {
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

        await model.WatchRoomAsync();

        Assert.HasCount(2, client.Observations);
    }

    [TestMethod]
    public async Task WatchRoomAsync_TransportFailure_RequestsFullSnapshotAsync()
    {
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

        await model.WatchRoomAsync();

        Assert.IsFalse(client.Observations[1].HasFromVersion);
    }

    [TestMethod]
    public async Task WatchRoomAsync_TransportFailure_ReturnsToMenuBeforeNoticeAsync()
    {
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

        await model.WatchRoomAsync();

        Assert.AreSequenceEqual(
            new[]
            {
                nameof(INavigationService.NavigateToMainMenu), nameof(INavigationService.OpenDialog)
            },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    public async Task
        Dispose_PendingConfigurationConfirmation_IgnoresLateGoalAsync()
    {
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

        model.Dispose();
        completion.SetResult(confirmed);
        await starting;

        Assert.AreEqual(1, model.TargetCaptures);
    }

    [TestMethod]
    public async Task
        Dispose_PendingConfigurationConfirmation_DoesNotStartGameAsync()
    {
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

        model.Dispose();
        completion.SetResult(confirmed);
        await starting;

        Assert.IsNull(client.StartRequest);
    }

    [TestMethod]
    public async Task LeaveRoomCommand_ConfirmedByServer_LeavesCurrentRoomAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        using var model = new PrivateRoomLobbyViewModel(navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, true));

        await CommandExecution.ExecuteAsync(model.LeaveRoomCommand, null);

        Assert.AreEqual(client.Room.RoomId, client.LeftRoomId);
    }

    [TestMethod]
    public async Task LeaveRoomCommand_ConfirmedByServer_ReturnsToMenuAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        using var model = new PrivateRoomLobbyViewModel(navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, true));

        await CommandExecution.ExecuteAsync(model.LeaveRoomCommand, null);

        Assert.AreSequenceEqual(
            new[] { nameof(INavigationService.NavigateToMainMenu) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task LeaveRoomCommand_ServerUnavailable_ReturnsLocallyAsync(bool isHost)
    {
        StubRoomsClient client = CreateWaitingClient();
        client.LeaveHandler = _ => Task.FromException(new RpcException(
            new Status(StatusCode.Unavailable, "Server unavailable.")));
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using PrivateRoomLobbyViewModel model = new PrivateRoomLobbyViewModel(navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, isHost));

        await CommandExecution.ExecuteAsync(model.LeaveRoomCommand, null);

        Assert.ContainsSingle(
            call => call == nameof(INavigationService.NavigateToMainMenu),
            ((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    public async Task WatchRoomAsync_Disconnected_InitiallyAllowsInvitationsAsync()
    {
        DisconnectedInvitationResult result = await RunDisconnectedInvitationsAsync();

        Assert.IsTrue(result.InitiallyCanSend);
    }

    [TestMethod]
    public async Task WatchRoomAsync_Disconnected_KeepsInvitationsOpenAsync()
    {
        DisconnectedInvitationResult result = await RunDisconnectedInvitationsAsync();

        Assert.IsTrue(result.IsOpen);
    }

    [TestMethod]
    public async Task WatchRoomAsync_Disconnected_ShowsDisconnectionWarningAsync()
    {
        DisconnectedInvitationResult result = await RunDisconnectedInvitationsAsync();

        Assert.IsTrue(result.IsDisconnected);
    }

    [TestMethod]
    public async Task WatchRoomAsync_Disconnected_DisablesOnlineInvitationsAsync()
    {
        DisconnectedInvitationResult result = await RunDisconnectedInvitationsAsync();

        Assert.IsFalse(result.CanSend);
    }

    [TestMethod]
    public async Task WatchRoomAsync_Disconnected_DisablesEmailInvitationsAsync()
    {
        DisconnectedInvitationResult result = await RunDisconnectedInvitationsAsync();

        Assert.IsFalse(result.CanSendEmail);
    }

    [TestMethod]
    public async Task WatchRoomAsync_Disconnected_KeepsLocalInteractionEnabledAsync()
    {
        DisconnectedInvitationResult result = await RunDisconnectedInvitationsAsync();

        Assert.IsTrue(result.CanInteract);
    }

    [TestMethod]
    public void AttachInvitations_FullRoom_DisablesInvitations()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel lobby = CreateLobby(client);
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var context = new RoomInvitationsNavigationContext(client.Room.RoomId);
        var invitations = new RoomInvitationsViewModel(navigation,
            new StubRoomInvitationsClient(), context);

        lobby.AttachInvitations(invitations);

        Assert.IsFalse(invitations.CanSend);
    }

    [TestMethod]
    public void AttachInvitations_FullRoom_DoesNotShowConnectionWarning()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel lobby = CreateLobby(client);
        INavigationService navigation =
            DispatchProxy.Create<INavigationService, RecordingNavigationProxy>();
        var context = new RoomInvitationsNavigationContext(client.Room.RoomId);
        var invitations = new RoomInvitationsViewModel(navigation,
            new StubRoomInvitationsClient(), context);

        lobby.AttachInvitations(invitations);

        Assert.IsFalse(invitations.IsRoomDisconnected);
    }

    [TestMethod]
    public async Task LeaveRoomCommand_Disconnected_DoesNotWaitForAnotherRemoteLeaveAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        client.WatchHandler = (_, _) => FailedStream();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using PrivateRoomLobbyViewModel model = new PrivateRoomLobbyViewModel(navigation,
            session, new PrivateRoomNavigationContext(client.Room, true));
        TaskCompletionSource disconnected = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        void ObserveConnection(PrivateRoomSessionUpdate update)
        {
            if (!update.IsSynchronized)
            {
                disconnected.TrySetResult();
            }
        }
        session.Updated += ObserveConnection;
        Task observing = model.WatchRoomAsync();
        await disconnected.Task.WaitAsync(completionTimeout);

        await CommandExecution.ExecuteAsync(model.LeaveRoomCommand, null);
        await observing.WaitAsync(completionTimeout);

        Assert.AreEqual(0, client.LeftRoomId);
    }

    [TestMethod]
    public async Task WatchRoomAsync_RecoveryExpired_ReturnsToLobbyAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        client.WatchHandler = (_, _) => FailedStream();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room, clock);
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using PrivateRoomLobbyViewModel model = new PrivateRoomLobbyViewModel(navigation,
            session, new PrivateRoomNavigationContext(client.Room, true));
        Task observing = model.WatchRoomAsync();
        await clock.RecoveryStarted.Task.WaitAsync(completionTimeout);

        clock.Advance(TimeSpan.FromSeconds(30));
        await observing.WaitAsync(completionTimeout);

        Assert.ContainsSingle(
            call => call == nameof(INavigationService.NavigateToMainMenu),
            ((RecordingNavigationProxy)navigation).Calls);
    }

    [TestMethod]
    public async Task WatchRoomAsync_Disconnected_InitiallyAllowsEmailInvitationsAsync()
    {
        DisconnectedInvitationResult result = await RunDisconnectedInvitationsAsync();

        Assert.IsTrue(result.InitiallyCanSendEmail);
    }

    private static async Task<DisconnectedInvitationResult> RunDisconnectedInvitationsAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        client.Room.Participants.RemoveAt(1);
        client.WatchHandler = (_, _) => FailedStream();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room, clock);
        INavigationService navigation = DispatchProxy.Create<INavigationService,
            RecordingNavigationProxy>();
        using PrivateRoomLobbyViewModel lobby = new PrivateRoomLobbyViewModel(navigation, session,
            new PrivateRoomNavigationContext(client.Room, true));
        RoomInvitationsNavigationContext context = new RoomInvitationsNavigationContext(
            client.Room.RoomId)
        {
            InvitationRecipientUserId = 7
        };
        context.Friends.Add(new FriendItemViewModel(7, "Friend", true));
        RoomInvitationsViewModel invitations = new RoomInvitationsViewModel(navigation,
            new StubRoomInvitationsClient(), context);
        lobby.AttachInvitations(invitations);
        bool initiallyCanSend = invitations.CanSend;
        bool initiallyCanSendEmail = invitations.CanSendEmail;
        Task observing = lobby.WatchRoomAsync();
        try
        {
            await clock.RecoveryStarted.Task.WaitAsync(completionTimeout);
            return new DisconnectedInvitationResult
            {
                InitiallyCanSend = initiallyCanSend,
                InitiallyCanSendEmail = initiallyCanSendEmail,
                IsOpen = invitations.IsOpen,
                IsDisconnected = invitations.IsRoomDisconnected,
                CanSend = invitations.CanSend,
                CanSendEmail = invitations.CanSendEmail,
                CanInteract = invitations.CanInteract
            };
        }
        finally
        {
            lobby.Dispose();
            await observing.WaitAsync(completionTimeout);
        }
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
    private sealed class DisconnectedInvitationResult
    {
        public bool InitiallyCanSend
        {
            get; init;
        }

        public bool InitiallyCanSendEmail
        {
            get; init;
        }

        public bool IsOpen
        {
            get; init;
        }

        public bool IsDisconnected
        {
            get; init;
        }

        public bool CanSend
        {
            get; init;
        }

        public bool CanSendEmail
        {
            get; init;
        }

        public bool CanInteract
        {
            get; init;
        }
    }
}
