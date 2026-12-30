using System.Runtime.CompilerServices;
using System.Threading.Channels;

using Grpc.Core;

using AtariGo.Client.Features.Rooms.Models;
using AtariGo.Client.Features.Rooms.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Tests.Features.Rooms.Support;
using AtariGo.Client.Tests.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Rooms.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class PrivateRoomSessionTests
{
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    [DataRow(5)]
    public async Task StartGameAsync_AllowedCaptureGoal_ConfirmsSelectionAsync(int goal)
    {
        StubRoomsClient client = CreateClient();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);

        await session.StartGameAsync(goal, CancellationToken.None);

        Assert.AreEqual(goal, session.Room.Configuration.CaptureGoal);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(3)]
    [DataRow(5)]
    public async Task StartGameAsync_AllowedCaptureGoal_SendsStartRequestAsync(int goal)
    {
        StubRoomsClient client = CreateClient();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);

        await session.StartGameAsync(goal, CancellationToken.None);

        Assert.AreEqual(new StartGameRequest
        {
            RoomId = session.Room.RoomId,
            ExpectedRoomVersion = session.Room.Version
        }, client.StartRequest);
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(6)]
    [DataRow(int.MaxValue)]
    public async Task StartGameAsync_InvalidCaptureGoal_ThrowsArgumentOutOfRangeAsync(int goal)
    {
        StubRoomsClient client = CreateClient();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);

        Task starting = session.StartGameAsync(goal, CancellationToken.None);

        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => starting);
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(0)]
    [DataRow(2)]
    [DataRow(4)]
    [DataRow(6)]
    [DataRow(int.MaxValue)]
    public async Task StartGameAsync_InvalidCaptureGoal_DoesNotCallServerAsync(int goal)
    {
        StubRoomsClient client = CreateClient();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);

        Task starting = session.StartGameAsync(goal, CancellationToken.None);

        try
        {
            await starting;
        }
        catch (ArgumentOutOfRangeException)
        {
        }

        Assert.IsEmpty(client.Operations);
    }

    [TestMethod]
    public async Task WatchAsync_StartAttempts_ConfirmsEachCurrentAttemptAsync()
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

        Assert.AreSequenceEqual(
            new[]
            {
                new ConfirmRoomStartRequest
                {
                    RoomId = first.RoomId,
                    AttemptId = first.StartAttemptId
                },
                new ConfirmRoomStartRequest
                {
                    RoomId = second.RoomId, AttemptId = second.StartAttemptId
                }
            },
            client.Confirmations.ToArray());
    }

    [TestMethod]
    public async Task WatchAsync_ConcurrentCalls_SharesObservationTaskAsync()
    {
        StubRoomsClient client = CreateClient();
        Channel<RoomSnapshot> updates = Channel.CreateUnbounded<RoomSnapshot>();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        client.WatchHandler = (_, token) =>
        {
            entered.TrySetResult();
            return updates.Reader.ReadAllAsync(token);
        };
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);

        Task first = session.WatchAsync(CancellationToken.None);
        Task second = session.WatchAsync(CancellationToken.None);
        await entered.Task.WaitAsync(completionTimeout);
        session.Dispose();
        await Task.WhenAll(first, second).WaitAsync(completionTimeout);

        Assert.AreSame(first, second);
    }

    [TestMethod]
    public async Task WatchAsync_ConcurrentCalls_ObservesOnceAsync()
    {
        StubRoomsClient client = CreateClient();
        Channel<RoomSnapshot> updates = Channel.CreateUnbounded<RoomSnapshot>();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        client.WatchHandler = (_, token) =>
        {
            entered.TrySetResult();
            return updates.Reader.ReadAllAsync(token);
        };
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);

        Task first = session.WatchAsync(CancellationToken.None);
        Task second = session.WatchAsync(CancellationToken.None);
        await entered.Task.WaitAsync(completionTimeout);
        session.Dispose();
        await Task.WhenAll(first, second).WaitAsync(completionTimeout);

        Assert.HasCount(1, client.Observations);
    }

    [TestMethod]
    public async Task WatchAsync_StaleOrForeignSnapshots_KeepsLatestRoomAsync()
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

        Assert.AreEqual(closed, session.Room);
    }

    [TestMethod]
    public async Task WatchAsync_StaleOrForeignSnapshots_PublishesOnlyConfirmedVersionsAsync()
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

        Assert.AreSequenceEqual(new long[] { 1, 3, 4 }, versions);
    }

    [TestMethod]
    [DataRow(StatusCode.Unauthenticated, ClientFailureReason.SessionExpired)]
    [DataRow(StatusCode.PermissionDenied, ClientFailureReason.PermissionDenied)]
    [DataRow(StatusCode.NotFound, ClientFailureReason.NotFound)]
    public async Task WatchAsync_PermanentFailure_ReportsApplicationReasonAsync(
        StatusCode statusCode, ClientFailureReason expected)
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
    public async Task WatchAsync_PermanentFailure_DoesNotRetryAsync(
        StatusCode statusCode, ClientFailureReason expected)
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
    public async Task WatchAsync_DisposedOwner_IgnoresLateNotificationsAsync()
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

        Assert.AreEqual(before, notifications);
    }

    [TestMethod]
    public async Task WatchAsync_DisposedOwner_PreservesConfirmedRoomAsync()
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

        RoomSnapshot late = client.Room.Clone();
        late.Version++;
        late.Configuration.CaptureGoal = 5;

        session.Dispose();
        response.SetResult(late);
        await watching.WaitAsync(completionTimeout);

        Assert.AreEqual(client.Room, session.Room);
    }

    [TestMethod]
    public async Task StartGameAsync_StartReplyLost_DoesNotReplayStartAsync()
    {
        StubRoomsClient client = CreateClient();
        client.StartHandler = _ => Task.FromException(new RpcException(
            new Status(StatusCode.DeadlineExceeded, "Reply lost.")));
        RoomSnapshot started = client.Room.Clone();
        started.Version++;
        started.State = RoomState.Started;
        started.GameId = 42;
        client.Updates.Add(started);
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        PrivateRoomSessionUpdate? last = null;
        session.Updated += update => last = update;

        await session.StartGameAsync(1, CancellationToken.None);

        Assert.AreSequenceEqual(new[] { "Start" }, client.Operations);
    }

    [TestMethod]
    public async Task StartGameAsync_StartReplyLost_RecoversStartedRoomAsync()
    {
        StubRoomsClient client = CreateClient();
        client.StartHandler = _ => Task.FromException(new RpcException(
            new Status(StatusCode.DeadlineExceeded, "Reply lost.")));
        RoomSnapshot started = client.Room.Clone();
        started.Version++;
        started.State = RoomState.Started;
        started.GameId = 42;
        client.Updates.Add(started);
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        PrivateRoomSessionUpdate? last = null;
        session.Updated += update => last = update;

        await session.StartGameAsync(1, CancellationToken.None);

        Assert.AreEqual(started, session.Room);
    }

    [TestMethod]
    public async Task StartGameAsync_StartReplyLost_RequestsFullSnapshotAsync()
    {
        StubRoomsClient client = CreateClient();
        client.StartHandler = _ => Task.FromException(new RpcException(
            new Status(StatusCode.DeadlineExceeded, "Reply lost.")));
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
    public async Task StartGameAsync_StartReplyLost_RestoresSynchronizationAsync()
    {
        StubRoomsClient client = CreateClient();
        client.StartHandler = _ => Task.FromException(new RpcException(
            new Status(StatusCode.DeadlineExceeded, "Reply lost.")));
        RoomSnapshot started = client.Room.Clone();
        started.Version++;
        started.State = RoomState.Started;
        started.GameId = 42;
        client.Updates.Add(started);
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        PrivateRoomSessionUpdate? last = null;
        session.Updated += update => last = update;

        await session.StartGameAsync(1, CancellationToken.None);

        Assert.IsTrue(last!.IsSynchronized);
    }

    [TestMethod]
    public async Task StartGameAsync_StartReplyLost_MarksStartRecoveryAsync()
    {
        StubRoomsClient client = CreateClient();
        client.StartHandler = _ => Task.FromException(new RpcException(
            new Status(StatusCode.DeadlineExceeded, "Reply lost.")));
        RoomSnapshot started = client.Room.Clone();
        started.Version++;
        started.State = RoomState.Started;
        started.GameId = 42;
        client.Updates.Add(started);
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        PrivateRoomSessionUpdate? last = null;
        session.Updated += update => last = update;

        await session.StartGameAsync(1, CancellationToken.None);

        Assert.IsTrue(last?.IsStartRecovery);
    }

    [TestMethod]
    public async Task StartGameAsync_ConfirmationFails_RejectsStaleSnapshotAsync()
    {
        StubRoomsClient client = CreateClient();
        client.Room.Version = 3;
        client.UpdateHandler = _ => Task.FromException<RoomSnapshot>(new RpcException(
            new Status(StatusCode.Aborted, "Changed.")));
        RoomSnapshot stale = client.Room.Clone();
        stale.Version = 2;
        RoomSnapshot current = client.Room.Clone();
        current.Version = 4;
        current.Configuration.CaptureGoal = 3;
        client.Updates.AddRange(new[] { stale, current });
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);

        await session.StartGameAsync(3, CancellationToken.None);

        Assert.AreEqual(current, session.Room);
    }

    [TestMethod]
    public async Task StartGameAsync_ConfirmationFails_DoesNotReplayUpdateAsync()
    {
        StubRoomsClient client = CreateClient();
        client.Room.Version = 3;
        client.UpdateHandler = _ => Task.FromException<RoomSnapshot>(new RpcException(
            new Status(StatusCode.Aborted, "Changed.")));
        RoomSnapshot stale = client.Room.Clone();
        stale.Version = 2;
        RoomSnapshot current = client.Room.Clone();
        current.Version = 4;
        current.Configuration.CaptureGoal = 3;
        client.Updates.AddRange(new[] { stale, current });
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);

        await session.StartGameAsync(3, CancellationToken.None);

        Assert.AreSequenceEqual(new[] { "Update" }, client.Operations);
    }

    [TestMethod]
    public async Task StartGameAsync_ConfirmationFails_DoesNotStartGameAsync()
    {
        StubRoomsClient client = CreateClient();
        client.Room.Version = 3;
        client.UpdateHandler = _ => Task.FromException<RoomSnapshot>(new RpcException(
            new Status(StatusCode.Aborted, "Changed.")));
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
    public async Task LeaveAsync_RemoteFailure_ReturnsExpectedResultAsync(
        StatusCode statusCode, bool expectedLeft, ClientFailureReason expectedFailure)
    {
        StubRoomsClient client = CreateClient();
        client.LeaveHandler = _ => Task.FromException(new RpcException(
            new Status(statusCode, "Leave failed.")));
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        ClientFailureReason failure = ClientFailureReason.None;
        session.Updated += update => failure = update.Failure;

        bool left = await session.LeaveAsync(CancellationToken.None);

        Assert.AreEqual(expectedLeft, left);
    }

    [TestMethod]
    [DataRow(StatusCode.NotFound, true, ClientFailureReason.None)]
    [DataRow(StatusCode.Unavailable, false, ClientFailureReason.Unavailable)]
    public async Task LeaveAsync_RemoteFailure_ReportsExpectedFailureAsync(
        StatusCode statusCode, bool expectedLeft, ClientFailureReason expectedFailure)
    {
        StubRoomsClient client = CreateClient();
        client.LeaveHandler = _ => Task.FromException(new RpcException(
            new Status(statusCode, "Leave failed.")));
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room);
        ClientFailureReason failure = ClientFailureReason.None;
        session.Updated += update => failure = update.Failure;

        bool left = await session.LeaveAsync(CancellationToken.None);

        Assert.AreEqual(expectedFailure, failure);
    }

    [TestMethod]
    public async Task WatchAsync_CallerCancels_DoesNotReportFailureAsync()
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
    public async Task WatchAsync_CallerCancels_DoesNotRetryAsync()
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

    [TestMethod]
    public async Task WatchAsync_RecoveryExpires_CancelsBlockedRetryAndReturnsToLobbyAsync()
    {
        StubRoomsClient client = CreateClient();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        Channel<RoomSnapshot> snapshots = Channel.CreateUnbounded<RoomSnapshot>();
        TaskCompletionSource retryStarted = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        IAsyncEnumerable<RoomSnapshot> ObserveRecovery(
            WatchRoomRequest request,
            CancellationToken token)
        {
            if (client.Observations.Count == 1)
            {
                return FailedStream(StatusCode.Unavailable, token);
            }
            retryStarted.TrySetResult();
            return snapshots.Reader.ReadAllAsync(token);
        }
        client.WatchHandler = ObserveRecovery;
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room, clock);
        PrivateRoomSessionUpdate? last = null;
        session.Updated += update => last = update;
        Task observing = session.WatchAsync(CancellationToken.None);
        await retryStarted.Task.WaitAsync(completionTimeout);

        clock.Advance(TimeSpan.FromSeconds(30));
        await observing.WaitAsync(completionTimeout);

        Assert.IsTrue(last!.ReturnToLobby);
    }

    [TestMethod]
    public async Task WatchAsync_RecoveryBeforeDeadline_DoesNotReturnEarlyAsync()
    {
        StubRoomsClient client = CreateClient();
        client.WatchHandler = (_, token) => FailedStream(StatusCode.Unavailable, token);
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room, clock);
        bool returned = false;
        session.Updated += update => returned |= update.ReturnToLobby;
        Task observing = session.WatchAsync(CancellationToken.None);
        await clock.RecoveryStarted.Task.WaitAsync(completionTimeout);

        clock.Advance(TimeSpan.FromSeconds(29));
        bool returnedBeforeDeadline = returned;
        session.Dispose();
        await observing.WaitAsync(completionTimeout);

        Assert.IsFalse(returnedBeforeDeadline);
    }

    [TestMethod]
    public async Task WatchAsync_RepeatedFailures_DoesNotRestartRecoveryDeadlineAsync()
    {
        StubRoomsClient client = CreateClient();
        TaskCompletionSource retried = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        IAsyncEnumerable<RoomSnapshot> ObserveRetries(
            WatchRoomRequest request,
            CancellationToken token)
        {
            if (client.Observations.Count >= 3)
            {
                retried.TrySetResult();
            }
            return FailedStream(StatusCode.Unavailable, token);
        }
        client.WatchHandler = ObserveRetries;
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        using PrivateRoomSession session = new PrivateRoomSession(client, client.Room, clock);
        Task observing = session.WatchAsync(CancellationToken.None);
        await retried.Task.WaitAsync(completionTimeout);

        clock.Advance(TimeSpan.FromSeconds(30));
        await observing.WaitAsync(completionTimeout);

        Assert.AreEqual(1, clock.ScheduledTimers);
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

    private static async IAsyncEnumerable<RoomSnapshot> FailedStream(StatusCode statusCode,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await Task.FromException(new RpcException(new Status(statusCode, "Unavailable.")));
        yield break;
    }

    private static async IAsyncEnumerable<RoomSnapshot> LateSnapshotAsync(
        Task<RoomSnapshot> response,
        TaskCompletionSource entered, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        entered.SetResult();
        yield return await response;
        cancellationToken.ThrowIfCancellationRequested();
    }
}
