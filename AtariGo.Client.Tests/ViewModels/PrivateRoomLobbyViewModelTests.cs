using System.Reflection;
using System.Runtime.CompilerServices;
using Grpc.Core;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Navigation;
using AtariGo.Client.Services.Rooms;
using AtariGo.Client.Tests.Services;
using AtariGo.Client.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.ViewModels;
[TestClass]
[TestCategory("Unit")]
public sealed class PrivateRoomLobbyViewModelTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void CaptureGoals_PrivateRoom_MatchesModelCaptureGoalsToArray(bool host)
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client, host);
        model.SelectedCaptureGoal = 5;
        bool canStartAllowed = model.CanStartGame;
        model.SelectedCaptureGoal = 2;
        CollectionAssert.AreEqual(new[] { 1, 3, 5 }, model.CaptureGoals.ToArray());
    }


    [TestMethod]
    [DataRow(true, "MatchesModelCanEditConfiguration")]
    [DataRow(false, "MatchesModelCanEditConfiguration")]
    [DataRow(true, "MatchesCanStartAllowed")]
    [DataRow(false, "MatchesCanStartAllowed")]
    public void CaptureGoals_PrivateRoom_MatchesExpectedValues2(bool host, string observationName)
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client, host);
        model.SelectedCaptureGoal = 5;
        bool canStartAllowed = model.CanStartGame;
        model.SelectedCaptureGoal = 2;
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesModelCanEditConfiguration" => (
                (object? )(host),
                (object? )(model.CanEditConfiguration)),
            "MatchesCanStartAllowed" => ((object? )(host), (object? )(canStartAllowed)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void CaptureGoals_PrivateRoom_RejectsModelCanStartGame(bool host)
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client, host);
        model.SelectedCaptureGoal = 5;
        bool canStartAllowed = model.CanStartGame;
        model.SelectedCaptureGoal = 2;
        Assert.IsFalse(model.CanStartGame);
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
            Assert.IsTrue(context.SendCount > 0);
        }
    }


    [TestMethod]
    public async Task StartGameCommand_PendingConfiguration_AcceptsCanStartWithDraftAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;
        int confirmedBeforeClick = model.TargetCaptures;
        bool canStartWithDraft = model.CanStartGame;
        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);
        Assert.IsTrue(canStartWithDraft);
    }


    [TestMethod]
    [DataRow("MatchesConfirmedBeforeClick")]
    [DataRow("MatchesClientUpdateRequestConfigurationCaptureGoal")]
    [DataRow("MatchesClientUpdateRequestConfigurationGameTimeSeconds")]
    [DataRow("MatchesClientUpdateRequestConfigurationTurnTimeSeconds")]
    [DataRow("MatchesClientUpdateRequestExpectedVersion")]
    [DataRow("MatchesClientStartRequestExpectedRoomVersion")]
    public async Task StartGameCommand_PendingConfiguration_MatchesExpectedValuesAsync(
        string observationName)
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;
        int confirmedBeforeClick = model.TargetCaptures;
        bool canStartWithDraft = model.CanStartGame;
        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesConfirmedBeforeClick" => ((object? )(1), (object? )(confirmedBeforeClick)),
            "MatchesClientUpdateRequestConfigurationCaptureGoal" => (
                (object? )(int? )(3),
                (object? )(client.UpdateRequest?.Configuration.CaptureGoal)),
            "MatchesClientUpdateRequestConfigurationGameTimeSeconds" => (
                (object? )(int? )(600),
                (object? )(client.UpdateRequest?.Configuration.GameTimeSeconds)),
            "MatchesClientUpdateRequestConfigurationTurnTimeSeconds" => (
                (object? )(int? )(30),
                (object? )(client.UpdateRequest?.Configuration.TurnTimeSeconds)),
            "MatchesClientUpdateRequestExpectedVersion" => (
                (object? )(int? )(1),
                (object? )(client.UpdateRequest?.ExpectedVersion)),
            "MatchesClientStartRequestExpectedRoomVersion" => (
                (object? )(int? )(2),
                (object? )(client.StartRequest?.ExpectedRoomVersion)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task StartGameCommand_PendingConfiguration_MatchesClientOperations3Async()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 3;
        int confirmedBeforeClick = model.TargetCaptures;
        bool canStartWithDraft = model.CanStartGame;
        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);
        CollectionAssert.AreEqual(new[] { "Update", "Start" }, client.Operations);
    }


    [TestMethod]
    public async Task StartGameCommand_UnchangedConfiguration_MatchesClientOperationsAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);
        CollectionAssert.AreEqual(new[] { "Start" }, client.Operations);
    }


    [TestMethod]
    public async Task StartGameCommand_UnchangedConfiguration_OmitsClientUpdateRequestAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);
        Assert.IsNull(client.UpdateRequest);
    }


    [TestMethod]
    public async Task
        StartGameCommand_UnchangedConfiguration_MatchesClientStartRequestExpectedRoomVersion3Async()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);
        Assert.AreEqual(1, client.StartRequest?.ExpectedRoomVersion);
    }


    [TestMethod]
    public async Task StartGameCommand_Opponent_RejectsModelCanEditConfigurationAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client, false);
        model.SelectedCaptureGoal = 5;
        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);
        Assert.IsFalse(model.CanEditConfiguration);
    }


    [TestMethod]
    public async Task StartGameCommand_Opponent_HasCountAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        using PrivateRoomLobbyViewModel model = CreateLobby(client, false);
        model.SelectedCaptureGoal = 5;
        await CommandExecution.ExecuteAsync(model.StartGameCommand, null);
        Assert.HasCount(0, client.Operations);
    }


    [TestMethod]
    [DataRow("MatchesModelSelectedCaptureGoal")]
    [DataRow("MatchesModelTargetCaptures")]
    public async Task WatchRoomAsync_ParticipantsChange_MatchesExpectedValuesAsync(
        string observationName)
    {
        StubRoomsClient client = CreateWaitingClient();
        RoomSnapshot joined = client.Room.Clone();
        joined.Version++;
        joined.Participants[1].UserName = "New opponent";
        client.WatchHandler = (_, token) => StreamRooms(new[] { joined }, token);
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 5;
        Task observing = model.WatchRoomAsync();
        await WaitUntilAsync(() => model.OpponentName == "New opponent");
        model.Dispose();
        await observing;
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesModelSelectedCaptureGoal" => (
                (object? )(5),
                (object? )(model.SelectedCaptureGoal)),
            "MatchesModelTargetCaptures" => ((object? )(1), (object? )(model.TargetCaptures)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task WatchRoomAsync_ParticipantsChange_OmitsClientUpdateRequestAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        RoomSnapshot joined = client.Room.Clone();
        joined.Version++;
        joined.Participants[1].UserName = "New opponent";
        client.WatchHandler = (_, token) => StreamRooms(new[] { joined }, token);
        using PrivateRoomLobbyViewModel model = CreateLobby(client);
        model.SelectedCaptureGoal = 5;
        Task observing = model.WatchRoomAsync();
        await WaitUntilAsync(() => model.OpponentName == "New opponent");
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
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new PrivateRoomLobbyViewModel(
            navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, false));
        await model.WatchRoomAsync();
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.NavigateToSharedGame) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }


    [TestMethod]
    public async Task StartGameCommand_UpdateUnconfirmed_MatchesClientOperationsAsync()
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
        CollectionAssert.AreEqual(new[] { "Update" }, client.Operations);
    }


    [TestMethod]
    public async Task
        StartGameCommand_UpdateUnconfirmed_RejectsClientObservationHasFromVersionAsync()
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
    public async Task StartGameCommand_UpdateUnconfirmed_MatchesModelTargetCaptures3Async()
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
    public async Task StartGameCommand_UpdateUnconfirmed_OmitsClientStartRequestAsync()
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
    public async Task StartGameCommand_UpdateUnconfirmed_AreNotEqualModelErrorMessageAsync()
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
    public async Task StartGameCommand_VersionConflict_MatchesClientOperationsAsync()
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
        CollectionAssert.AreEqual(new[] { "Update", "Start" }, client.Operations);
    }


    [TestMethod]
    public async Task StartGameCommand_VersionConflict_MatchesModelTargetCaptures2Async()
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
    public async Task StartGameCommand_VersionConflict_AreNotEqualModelErrorMessageAsync()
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
    public async Task WatchRoomAsync_TransportFailure_MatchesClientLeftRoomIdAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version++;
        recovered.Configuration.CaptureGoal = 5;
        client.WatchHandler = (
            _,
            token) => client.Observations.Count == 1 ? FailedStream() : StreamRooms(
            new[] { recovered },
            token);
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new PrivateRoomLobbyViewModel(
            navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, true));
        await model.WatchRoomAsync();
        Assert.AreEqual(client.Room.RoomId, client.LeftRoomId);
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToMainMenu),
                nameof(INavigationService.OpenDialog)
            };
        }
    }


    [TestMethod]
    public async Task WatchRoomAsync_TransportFailure_HasCountAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version++;
        recovered.Configuration.CaptureGoal = 5;
        client.WatchHandler = (
            _,
            token) => client.Observations.Count == 1 ? FailedStream() : StreamRooms(
            new[] { recovered },
            token);
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new PrivateRoomLobbyViewModel(
            navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, true));
        await model.WatchRoomAsync();
        Assert.HasCount(2, client.Observations);
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToMainMenu),
                nameof(INavigationService.OpenDialog)
            };
        }
    }


    [TestMethod]
    public async Task WatchRoomAsync_TransportFailure_RejectsClientObservationsHasFromVersionAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version++;
        recovered.Configuration.CaptureGoal = 5;
        client.WatchHandler = (
            _,
            token) => client.Observations.Count == 1 ? FailedStream() : StreamRooms(
            new[] { recovered },
            token);
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new PrivateRoomLobbyViewModel(
            navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, true));
        await model.WatchRoomAsync();
        Assert.IsFalse(client.Observations[1].HasFromVersion);
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToMainMenu),
                nameof(INavigationService.OpenDialog)
            };
        }
    }


    [TestMethod]
    public async Task
        WatchRoomAsync_TransportFailure_MatchesRecordingNavigationProxyNavigationCallsToArray4Async()
    {
        StubRoomsClient client = CreateWaitingClient();
        RoomSnapshot recovered = client.Room.Clone();
        recovered.Version++;
        recovered.Configuration.CaptureGoal = 5;
        client.WatchHandler = (
            _,
            token) => client.Observations.Count == 1 ? FailedStream() : StreamRooms(
            new[] { recovered },
            token);
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new PrivateRoomLobbyViewModel(
            navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, true));
        await model.WatchRoomAsync();
        CollectionAssert.AreEqual(
            new[] {
                nameof(INavigationService.NavigateToMainMenu),
                nameof(INavigationService.OpenDialog) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
    }


    [TestMethod]
    public async Task Dispose_PendingConfigurationConfirmation_MatchesModelTargetCapturesAsync()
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
    public async Task Dispose_PendingConfigurationConfirmation_OmitsClientStartRequestAsync()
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
    public async Task LeaveRoomCommand_ConfirmedByServer_MatchesClientLeftRoomIdAsync()
    {
        StubRoomsClient client = CreateWaitingClient();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new PrivateRoomLobbyViewModel(
            navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, true));
        await CommandExecution.ExecuteAsync(model.LeaveRoomCommand, null);
        Assert.AreEqual(client.Room.RoomId, client.LeftRoomId);
        {
            _ = new[]
            {
                nameof(INavigationService.NavigateToMainMenu)
            };
        }
    }


    [TestMethod]
    public async Task
        LeaveRoomCommand_ConfirmedByServer_MatchesRecordingNavigationProxyNavigationCallsToArray2Async()
    {
        StubRoomsClient client = CreateWaitingClient();
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        using var model = new PrivateRoomLobbyViewModel(
            navigation,
            new PrivateRoomSession(client, client.Room),
            new PrivateRoomNavigationContext(client.Room, true));
        await CommandExecution.ExecuteAsync(model.LeaveRoomCommand, null);
        CollectionAssert.AreEqual(
            new[] { nameof(INavigationService.NavigateToMainMenu) },
            ((RecordingNavigationProxy)navigation).Calls.ToArray());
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
        INavigationService navigation = DispatchProxy.Create<INavigationService, RecordingNavigationProxy>(
            );
        return new PrivateRoomLobbyViewModel(
            navigation,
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
        await Task.FromException(
            new RpcException(new Status(StatusCode.Unavailable, "Disconnected")));
        yield break;
    }


    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }
}