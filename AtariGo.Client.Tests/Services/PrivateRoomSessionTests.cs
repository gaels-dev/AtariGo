using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Grpc.Core;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Rooms;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class PrivateRoomSessionTests
{
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    [DataRow(1, "MatchesSessionRoomConfigurationCaptureGoal")]
    [DataRow(3, "MatchesSessionRoomConfigurationCaptureGoal")]
    [DataRow(5, "MatchesSessionRoomConfigurationCaptureGoal")]
    [DataRow(1, "MatchesClientStartRequestRoomId")]
    [DataRow(3, "MatchesClientStartRequestRoomId")]
    [DataRow(5, "MatchesClientStartRequestRoomId")]
    public async Task StartGameAsync_AllowedCaptureGoal_MatchesExpectedValuesAsync(
        int goal,
        string observationName)
    {
        StubRoomsClient client = CreateClient();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        await session.StartGameAsync(goal, CancellationToken.None);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesSessionRoomConfigurationCaptureGoal" => (
                (object? )(goal),
                (object? )(session.Room.Configuration.CaptureGoal)),
            "MatchesClientStartRequestRoomId" => (
                (object? )(client.Room.RoomId),
                (object? )(client.StartRequest!.RoomId)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    [DataRow(5)]
    public async Task StartGameAsync_AllowedCaptureGoal_HasClientStartRequestAsync(int goal)
    {
        StubRoomsClient client = CreateClient();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        await session.StartGameAsync(goal, CancellationToken.None);
        Assert.IsNotNull(client.StartRequest);
    }


    [TestMethod]
    [DataRow(-1)]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(6)]
    [DataRow(int.MaxValue)]
    public async Task
        StartGameAsync_InvalidCaptureGoal_ThrowsAsyncStartGameAsyncGoalCancellationTokenNoneAsync(
        int goal)
    {
        StubRoomsClient client = CreateClient();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => session.StartGameAsync(goal, CancellationToken.None));
    }


    [TestMethod]
    [DataRow(-1)]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(6)]
    [DataRow(int.MaxValue)]
    public async Task StartGameAsync_InvalidCaptureGoal_HasCountAsync(int goal)
    {
        StubRoomsClient client = CreateClient();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        await ExceptionRecorder.RecordAsync<ArgumentOutOfRangeException>(
            () => session.StartGameAsync(goal, CancellationToken.None));
        Assert.HasCount(0, client.Operations);
    }


    [TestMethod]
    [DataRow(-1)]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(6)]
    [DataRow(int.MaxValue)]
    public async Task StartGameAsync_InvalidCaptureGoal_OmitsClientStartRequestAsync(int goal)
    {
        StubRoomsClient client = CreateClient();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        await ExceptionRecorder.RecordAsync<ArgumentOutOfRangeException>(
            () => session.StartGameAsync(goal, CancellationToken.None));
        Assert.IsNull(client.StartRequest);
    }


    [TestMethod]
    public async Task
        WatchAsync_StartAttempts_MatchesConfirmationConfirmationAttemptIdToArrayAsync()
    {
        StubRoomsClient client = CreateClient();
        RoomSnapshot first = client.Room.Clone();
        first.Version++;
        first.StartAttemptId = Guid.NewGuid().ToString("N");
        RoomSnapshot second = first.Clone();
        second.Version++;
        second.StartAttemptId = Guid.NewGuid().ToString("N");
        RoomSnapshot closed = second.Clone();
        closed.Version++;
        closed.StartAttemptId = string.Empty;
        closed.State = RoomState.Closed;
        client.Updates.AddRange(new[] { first, second, first, closed });
        using var session = new PrivateRoomSession(client, client.Room);
        await session.WatchAsync(CancellationToken.None).WaitAsync(completionTimeout);
        CollectionAssert.AreEqual(
            new[] { first.StartAttemptId, second.StartAttemptId },
            client.Confirmations.Select(confirmation => confirmation.AttemptId).ToArray());
        _ = client.Confirmations.All(confirmation => confirmation.RoomId == first.RoomId);
    }


    [TestMethod]
    public async Task WatchAsync_StartAttempts_AcceptsConfirmationRoomIdFirstRoomIdAsync()
    {
        StubRoomsClient client = CreateClient();
        RoomSnapshot first = client.Room.Clone();
        first.Version++;
        first.StartAttemptId = Guid.NewGuid().ToString("N");
        RoomSnapshot second = first.Clone();
        second.Version++;
        second.StartAttemptId = Guid.NewGuid().ToString("N");
        RoomSnapshot closed = second.Clone();
        closed.Version++;
        closed.StartAttemptId = string.Empty;
        closed.State = RoomState.Closed;
        client.Updates.AddRange(new[] { first, second, first, closed });
        using var session = new PrivateRoomSession(client, client.Room);
        await session.WatchAsync(CancellationToken.None).WaitAsync(completionTimeout);
        _ = client.Confirmations.Select(confirmation => confirmation.AttemptId).ToArray();
        Assert.IsTrue(
            client.Confirmations.All(confirmation => confirmation.RoomId == first.RoomId));
    }


    [TestMethod]
    public async Task WatchAsync_ConcurrentCalls_KeepsSecondAsync()
    {
        StubRoomsClient client = CreateClient();
        Channel<RoomSnapshot> updates = Channel.CreateUnbounded<RoomSnapshot>();
        client.WatchHandler = (_, token) => updates.Reader.ReadAllAsync(token);
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        Task first = session.WatchAsync(CancellationToken.None);
        Task second = session.WatchAsync(CancellationToken.None);
        session.Dispose();
        await Task.WhenAll(first, second).WaitAsync(completionTimeout);
        Assert.AreSame(first, second);
    }


    [TestMethod]
    public async Task WatchAsync_ConcurrentCalls_AcceptsClientObservationsCountAsync()
    {
        StubRoomsClient client = CreateClient();
        Channel<RoomSnapshot> updates = Channel.CreateUnbounded<RoomSnapshot>();
        client.WatchHandler = (_, token) => updates.Reader.ReadAllAsync(token);
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        Task first = session.WatchAsync(CancellationToken.None);
        Task second = session.WatchAsync(CancellationToken.None);
        session.Dispose();
        await Task.WhenAll(first, second).WaitAsync(completionTimeout);
        Assert.IsTrue(client.Observations.Count <= 1);
    }


    [TestMethod]
    [DataRow("MatchesSessionRoomRoomId")]
    [DataRow("MatchesSessionRoomConfigurationCaptureGoal")]
    public async Task WatchAsync_StaleOrForeignSnapshots_MatchesExpectedValuesAsync(
        string observationName)
    {
        StubRoomsClient client = CreateClient();
        RoomSnapshot latest = client.Room.Clone();
        latest.Version = 3;
        latest.Configuration.CaptureGoal = 5;
        RoomSnapshot stale = client.Room.Clone();
        stale.Version = 2;
        RoomSnapshot foreign = latest.Clone();
        foreign.RoomId++;
        foreign.Version = 4;
        RoomSnapshot closed = latest.Clone();
        closed.State = RoomState.Closed;
        closed.Version = 4;
        client.Updates.AddRange(new[] { latest, stale, foreign, closed });
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        List<long> versions = new List<long>();
        session.Updated += update => versions.Add(update.Room.Version);
        await session.WatchAsync(CancellationToken.None).WaitAsync(completionTimeout);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesSessionRoomRoomId" => (
                (object? )(client.Room.RoomId),
                (object? )(session.Room.RoomId)),
            "MatchesSessionRoomConfigurationCaptureGoal" => (
                (object? )(5),
                (object? )(session.Room.Configuration.CaptureGoal)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task WatchAsync_StaleOrForeignSnapshots_MatchesVersions2Async()
    {
        StubRoomsClient client = CreateClient();
        RoomSnapshot latest = client.Room.Clone();
        latest.Version = 3;
        latest.Configuration.CaptureGoal = 5;
        RoomSnapshot stale = client.Room.Clone();
        stale.Version = 2;
        RoomSnapshot foreign = latest.Clone();
        foreign.RoomId++;
        foreign.Version = 4;
        RoomSnapshot closed = latest.Clone();
        closed.State = RoomState.Closed;
        closed.Version = 4;
        client.Updates.AddRange(new[] { latest, stale, foreign, closed });
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        List<long> versions = new List<long>();
        session.Updated += update => versions.Add(update.Room.Version);
        await session.WatchAsync(CancellationToken.None).WaitAsync(completionTimeout);
        CollectionAssert.AreEqual(new long[] { 1, 3, 4 }, versions);
    }


    [TestMethod]
    [DataRow(StatusCode.Unauthenticated, ClientFailureReason.SessionExpired)]
    [DataRow(StatusCode.PermissionDenied, ClientFailureReason.PermissionDenied)]
    [DataRow(StatusCode.NotFound, ClientFailureReason.NotFound)]
    public async Task WatchAsync_PermanentFailure_MatchesLastFailureAsync(
        StatusCode statusCode,
        ClientFailureReason expected)
    {
        StubRoomsClient client = CreateClient();
        client.WatchHandler = (_, token) => FailedStream(statusCode, token);
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        PrivateRoomSessionUpdate? last = null;
        session.Updated += update => last = update;
        await session.WatchAsync(CancellationToken.None).WaitAsync(completionTimeout);
        Assert.AreEqual(expected, last!.Failure);
    }


    [TestMethod]
    [DataRow(StatusCode.Unauthenticated, ClientFailureReason.SessionExpired)]
    [DataRow(StatusCode.PermissionDenied, ClientFailureReason.PermissionDenied)]
    [DataRow(StatusCode.NotFound, ClientFailureReason.NotFound)]
    public async Task WatchAsync_PermanentFailure_RejectsLastIsSynchronizedAsync(
        StatusCode statusCode,
        ClientFailureReason expected)
    {
        StubRoomsClient client = CreateClient();
        client.WatchHandler = (_, token) => FailedStream(statusCode, token);
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        PrivateRoomSessionUpdate? last = null;
        session.Updated += update => last = update;
        await session.WatchAsync(CancellationToken.None).WaitAsync(completionTimeout);
        Assert.IsFalse(last!.IsSynchronized);
    }


    [TestMethod]
    [DataRow(StatusCode.Unauthenticated, ClientFailureReason.SessionExpired)]
    [DataRow(StatusCode.PermissionDenied, ClientFailureReason.PermissionDenied)]
    [DataRow(StatusCode.NotFound, ClientFailureReason.NotFound)]
    public async Task WatchAsync_PermanentFailure_HasCountAsync(
        StatusCode statusCode,
        ClientFailureReason expected)
    {
        StubRoomsClient client = CreateClient();
        client.WatchHandler = (_, token) => FailedStream(statusCode, token);
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        PrivateRoomSessionUpdate? last = null;
        session.Updated += update => last = update;
        await session.WatchAsync(CancellationToken.None).WaitAsync(completionTimeout);
        Assert.HasCount(1, client.Observations);
    }


    [TestMethod]
    [DataRow("MatchesNotifications")]
    [DataRow("MatchesSessionRoomConfigurationCaptureGoal")]
    [DataRow("MatchesSessionRoomVersion")]
    public async Task WatchAsync_DisposedOwner_MatchesExpectedValuesAsync(string observationName)
    {
        StubRoomsClient client = CreateClient();
        TaskCompletionSource<RoomSnapshot> response = new TaskCompletionSource<RoomSnapshot>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource entered = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        client.WatchHandler = (_, token) => LateSnapshotAsync(response.Task, entered, token);
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        int notifications = 0;
        session.Updated += _ => notifications++;
        Task watching = session.WatchAsync(CancellationToken.None);
        await entered.Task.WaitAsync(completionTimeout);
        int before = notifications;
        RoomSnapshot late = client.Room.Clone();
        late.Version++;
        late.Configuration.CaptureGoal = 5;
        session.Dispose();
        response.SetResult(late);
        await watching.WaitAsync(completionTimeout);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesNotifications" => ((object? )(before), (object? )(notifications)),
            "MatchesSessionRoomConfigurationCaptureGoal" => (
                (object? )(1),
                (object? )(session.Room.Configuration.CaptureGoal)),
            "MatchesSessionRoomVersion" => ((object? )(1), (object? )(session.Room.Version)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task StartGameAsync_StartReplyLost_MatchesClientOperationsAsync()
    {
        StubRoomsClient client = CreateClient();
        client.StartHandler = _ => Task.FromException(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Reply lost.")));
        RoomSnapshot started = client.Room.Clone();
        started.Version++;
        started.State = RoomState.Started;
        started.GameId = 42;
        client.Updates.Add(started);
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        PrivateRoomSessionUpdate? last = null;
        session.Updated += update => last = update;
        await session.StartGameAsync(1, CancellationToken.None);
        CollectionAssert.AreEqual(new[] { "Start" }, client.Operations);
    }


    [TestMethod]
    [DataRow("MatchesSessionRoomGameId")]
    [DataRow("MatchesSessionRoomState")]
    public async Task StartGameAsync_StartReplyLost_MatchesExpectedValues2Async(
        string observationName)
    {
        StubRoomsClient client = CreateClient();
        client.StartHandler = _ => Task.FromException(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Reply lost.")));
        RoomSnapshot started = client.Room.Clone();
        started.Version++;
        started.State = RoomState.Started;
        started.GameId = 42;
        client.Updates.Add(started);
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        PrivateRoomSessionUpdate? last = null;
        session.Updated += update => last = update;
        await session.StartGameAsync(1, CancellationToken.None);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesSessionRoomGameId" => ((object? )(long)(42), (object? )(session.Room.GameId)),
            "MatchesSessionRoomState" => (
                (object? )(RoomState.Started),
                (object? )(session.Room.State)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task StartGameAsync_StartReplyLost_RejectsClientObservationHasFromVersionAsync()
    {
        StubRoomsClient client = CreateClient();
        client.StartHandler = _ => Task.FromException(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Reply lost.")));
        RoomSnapshot started = client.Room.Clone();
        started.Version++;
        started.State = RoomState.Started;
        started.GameId = 42;
        client.Updates.Add(started);
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        PrivateRoomSessionUpdate? last = null;
        session.Updated += update => last = update;
        await session.StartGameAsync(1, CancellationToken.None);
        Assert.IsFalse(client.Observation!.HasFromVersion);
    }


    [TestMethod]
    [DataRow("AcceptsLastIsSynchronized")]
    [DataRow("AcceptsLastIsStartRecovery")]
    public async Task StartGameAsync_StartReplyLost_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        StubRoomsClient client = CreateClient();
        client.StartHandler = _ => Task.FromException(
            new RpcException(new Status(StatusCode.DeadlineExceeded, "Reply lost.")));
        RoomSnapshot started = client.Room.Clone();
        started.Version++;
        started.State = RoomState.Started;
        started.GameId = 42;
        client.Updates.Add(started);
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        PrivateRoomSessionUpdate? last = null;
        session.Updated += update => last = update;
        await session.StartGameAsync(1, CancellationToken.None);
        bool? actualObservation = observationName switch
        {
            "AcceptsLastIsSynchronized" => last!.IsSynchronized,
            "AcceptsLastIsStartRecovery" => last!.IsStartRecovery,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesSessionRoomVersion")]
    [DataRow("MatchesSessionRoomConfigurationCaptureGoal")]
    public async Task StartGameAsync_ConfirmationFails_MatchesExpectedValuesAsync(
        string observationName)
    {
        StubRoomsClient client = CreateClient();
        client.Room.Version = 3;
        client.UpdateHandler = _ => Task.FromException<RoomSnapshot>(
            new RpcException(new Status(StatusCode.Aborted, "Changed.")));
        RoomSnapshot stale = client.Room.Clone();
        stale.Version = 2;
        RoomSnapshot current = client.Room.Clone();
        current.Version = 4;
        current.Configuration.CaptureGoal = 3;
        client.Updates.AddRange(new[] { stale, current });
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        await session.StartGameAsync(3, CancellationToken.None);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesSessionRoomVersion" => ((object? )(4), (object? )(session.Room.Version)),
            "MatchesSessionRoomConfigurationCaptureGoal" => (
                (object? )(3),
                (object? )(session.Room.Configuration.CaptureGoal)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task StartGameAsync_ConfirmationFails_MatchesClientOperations2Async()
    {
        StubRoomsClient client = CreateClient();
        client.Room.Version = 3;
        client.UpdateHandler = _ => Task.FromException<RoomSnapshot>(
            new RpcException(new Status(StatusCode.Aborted, "Changed.")));
        RoomSnapshot stale = client.Room.Clone();
        stale.Version = 2;
        RoomSnapshot current = client.Room.Clone();
        current.Version = 4;
        current.Configuration.CaptureGoal = 3;
        client.Updates.AddRange(new[] { stale, current });
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        await session.StartGameAsync(3, CancellationToken.None);
        CollectionAssert.AreEqual(new[] { "Update" }, client.Operations);
    }


    [TestMethod]
    public async Task StartGameAsync_ConfirmationFails_OmitsClientStartRequestAsync()
    {
        StubRoomsClient client = CreateClient();
        client.Room.Version = 3;
        client.UpdateHandler = _ => Task.FromException<RoomSnapshot>(
            new RpcException(new Status(StatusCode.Aborted, "Changed.")));
        RoomSnapshot stale = client.Room.Clone();
        stale.Version = 2;
        RoomSnapshot current = client.Room.Clone();
        current.Version = 4;
        current.Configuration.CaptureGoal = 3;
        client.Updates.AddRange(new[] { stale, current });
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        await session.StartGameAsync(3, CancellationToken.None);
        Assert.IsNull(client.StartRequest);
    }


    [TestMethod]
    public void Room_ExternalSnapshotIsModified_DoesNotChangeConfirmedState()
    {
        StubRoomsClient client = CreateClient();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        RoomSnapshot snapshot = session.Room;
        snapshot.Configuration.CaptureGoal = 5;
        client.Room.Configuration.CaptureGoal = 3;
        Assert.AreEqual(1, session.Room.Configuration.CaptureGoal);
    }


    [TestMethod]
    [DataRow(StatusCode.NotFound, true, ClientFailureReason.None)]
    [DataRow(StatusCode.Unavailable, false, ClientFailureReason.Unavailable)]
    public async Task LeaveAsync_RemoteFailure_MatchesLeftAsync(
        StatusCode statusCode,
        bool expectedLeft,
        ClientFailureReason expectedFailure)
    {
        StubRoomsClient client = CreateClient();
        client.LeaveHandler = _ => Task.FromException(
            new RpcException(new Status(statusCode, "Leave failed.")));
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        ClientFailureReason failure = ClientFailureReason.None;
        session.Updated += update => failure = update.Failure;
        bool left = await session.LeaveAsync(CancellationToken.None);
        (
            object? expectedObservation,
            object? actualObservation) = ((object? )(expectedLeft), (object? )(left));
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(StatusCode.NotFound, true, ClientFailureReason.None)]
    [DataRow(StatusCode.Unavailable, false, ClientFailureReason.Unavailable)]
    public async Task LeaveAsync_RemoteFailure_MatchesFailureAsync(
        StatusCode statusCode,
        bool expectedLeft,
        ClientFailureReason expectedFailure)
    {
        StubRoomsClient client = CreateClient();
        client.LeaveHandler = _ => Task.FromException(
            new RpcException(new Status(statusCode, "Leave failed.")));
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        ClientFailureReason failure = ClientFailureReason.None;
        session.Updated += update => failure = update.Failure;
        bool left = await session.LeaveAsync(CancellationToken.None);
        (
            object? expectedObservation,
            object? actualObservation) = ((object? )(expectedFailure), (object? )(failure));
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task WatchAsync_CallerCancels_MatchesFailureAsync()
    {
        StubRoomsClient client = CreateClient();
        Channel<RoomSnapshot> updates = Channel.CreateUnbounded<RoomSnapshot>();
        TaskCompletionSource entered = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        client.WatchHandler = (_, token) =>
        {
            entered.SetResult();
            return updates.Reader.ReadAllAsync(token);
        };
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        ClientFailureReason failure = ClientFailureReason.None;
        session.Updated += update => failure = update.Failure;
        Task watching = session.WatchAsync(cancellation.Token);
        await entered.Task.WaitAsync(completionTimeout);
        cancellation.Cancel();
        await watching.WaitAsync(completionTimeout);
        Assert.AreEqual(ClientFailureReason.None, failure);
    }


    [TestMethod]
    public async Task WatchAsync_CallerCancels_HasCountAsync()
    {
        StubRoomsClient client = CreateClient();
        Channel<RoomSnapshot> updates = Channel.CreateUnbounded<RoomSnapshot>();
        TaskCompletionSource entered = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        client.WatchHandler = (_, token) =>
        {
            entered.SetResult();
            return updates.Reader.ReadAllAsync(token);
        };
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        ClientFailureReason failure = ClientFailureReason.None;
        session.Updated += update => failure = update.Failure;
        Task watching = session.WatchAsync(cancellation.Token);
        await entered.Task.WaitAsync(completionTimeout);
        cancellation.Cancel();
        await watching.WaitAsync(completionTimeout);
        Assert.HasCount(1, client.Observations);
    }


    private static StubRoomsClient CreateClient()
    {
        StubRoomsClient client = new StubRoomsClient();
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


    private static async IAsyncEnumerable<RoomSnapshot> FailedStream(
        StatusCode statusCode,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await Task.FromException(new RpcException(new Status(statusCode, "Unavailable.")));
        yield break;
    }


    private static async IAsyncEnumerable<RoomSnapshot> LateSnapshotAsync(
        Task<RoomSnapshot> response,
        TaskCompletionSource entered,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        entered.SetResult();
        yield return await response;
        cancellationToken.ThrowIfCancellationRequested();
    }
}