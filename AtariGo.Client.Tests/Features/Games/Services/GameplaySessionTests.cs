using System.IO;

using Grpc.Core;

using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Games.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.Services;

[TestClass]
[TestCategory("Unit")]
public sealed partial class GameplaySessionTests
{
    private const long DefaultGameId = 1;
    private const long VersionOne = 1;
    private const long VersionTwo = 2;
    private const long VersionThree = 3;
    private const long VersionFour = 4;
    private const long LateSnapshotVersion = 9;
    private const int ZeroCount = 0;
    private const int SingleCount = 1;
    private const int TwoCount = 2;
    private const int OriginRow = 0;
    private const int OriginColumn = 0;
    private const int NextColumn = 1;
    private const int BeforeSnapshotRow = 4;
    private const int BeforeSnapshotColumn = 4;
    private const int BeforeSnapshotAttempts = 100;
    private const int TimeoutSeconds = 5;
    private const string PrivateSqlDetail = "PRIVATE_SQL_DETAIL";
    private const string NetworkStoppedDetail = "The network stopped.";
    private const string RejectedDetail = "Rejected.";
    private const string ChatMessage = "Hello";
    private const string AnotherActionId = "another-action";
    private const string WaitingStatus = "Waiting";

    [TestMethod]
    public async Task SubmitMoveAsync_DatabaseFailure_DoesNotReconnectAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, second);
        await RunDatabaseFailureAsync(context, first);

        Assert.AreEqual(SingleCount, context.Client.ConnectCount);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_DatabaseFailure_KeepsSingleSentEventAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, second);
        await RunDatabaseFailureAsync(context, first);

        Assert.AreEqual(SingleCount, first.Sent.Count);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_DatabaseFailure_DoesNotReplayOnSecondStreamAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, second);
        await RunDatabaseFailureAsync(context, first);

        Assert.IsTrue(second.Sent.IsEmpty);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_DatabaseFailure_ReportsServerUnavailableAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, second);
        await RunDatabaseFailureAsync(context, first);

        Assert.AreEqual(ClientFailureReason.ServerUnavailable, context.Updates.Last().Failure);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_BeforeInitialSnapshot_SendsNothingBeforeSnapshotAsync()
    {
        (int sentBeforeSnapshot, _, _, _) = await RunBeforeInitialSnapshotAsync();

        Assert.AreEqual(ZeroCount, sentBeforeSnapshot);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_BeforeInitialSnapshot_DoesNotReplayAfterSnapshotAsync()
    {
        (_, int sentAfterSnapshot, _, _) = await RunBeforeInitialSnapshotAsync();

        Assert.AreEqual(ZeroCount, sentAfterSnapshot);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_BeforeInitialSnapshot_ReachesConnectedStateAsync()
    {
        (_, _, GameplaySessionUpdate connected, _) = await RunBeforeInitialSnapshotAsync();

        Assert.AreEqual(GameplayConnectionState.Connected, connected.State);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_BeforeInitialSnapshot_HasNoPendingActionOnConnectAsync()
    {
        (_, _, GameplaySessionUpdate connected, _) = await RunBeforeInitialSnapshotAsync();

        Assert.IsFalse(connected.HasPendingAction);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_BeforeInitialSnapshot_SendsNextMoveRowAsync()
    {
        (_, _, _, GameSessionClientEvent sent) = await RunBeforeInitialSnapshotAsync();

        Assert.AreEqual(OriginRow, sent.SubmitMove.Row);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_BeforeInitialSnapshot_SendsNextMoveColumnAsync()
    {
        (_, _, _, GameSessionClientEvent sent) = await RunBeforeInitialSnapshotAsync();

        Assert.AreEqual(OriginColumn, sent.SubmitMove.Column);
    }

    [TestMethod]
    public async Task RunAsync_PendingOwnTurn_SendsAcknowledgementAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        GameSessionSnapshot pending = GameSessionTestData.Snapshot(VersionTwo);
        pending.TurnConfirmationPending = true;
        pending.TurnConfirmationVersion = VersionTwo;

        stream.Publish(new GameSessionServerEvent { Snapshot = pending });
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.Sent.Count == SingleCount);

        Assert.AreEqual(VersionTwo, stream.Sent.Single().AcknowledgeTurn.Version);
    }

    [TestMethod]
    public async Task RunAsync_EntryConfirmationRequested_ConnectsOnceAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunEntryConfirmationAsync(context, stream);

        Assert.AreEqual(SingleCount, context.Client.ConnectCount);
    }

    [TestMethod]
    public async Task RunAsync_EntryConfirmationRequested_ConfirmsOnceOnPreparedStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunEntryConfirmationAsync(context, stream);

        Assert.IsNotNull(stream.Sent.Single().ConfirmGameEntry);
    }

    [TestMethod]
    public async Task RunAsync_PendingOpponentTurn_DoesNotSendAcknowledgementAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        GameSessionSnapshot pending = GameSessionTestData.Snapshot(VersionTwo);
        pending.CurrentTurn = GameStoneState.White;
        pending.TurnConfirmationPending = true;
        pending.TurnConfirmationVersion = VersionTwo;

        stream.Publish(new GameSessionServerEvent { Snapshot = pending });
        await GameplaySessionTestContext.WaitUntilAsync(() => context.Updates.Any(update =>
            update.ServerEvent?.Snapshot?.Version == VersionTwo));

        Assert.IsTrue(stream.Sent.IsEmpty);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_ConcurrentActions_QueuesOnlyOneActionAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();

        await SubmitConcurrentMovesAsync(context);

        Assert.AreEqual(SingleCount, stream.Sent.Count);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_ConcurrentActions_MarksPendingActionAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();

        await SubmitConcurrentMovesAsync(context);

        Assert.IsTrue(context.Updates.Last().HasPendingAction);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_Reconnect_WaitsForValidSnapshotAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream { FailSend = true };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, second);
        bool waited = await RunReconnectValidationAsync(context, second);

        Assert.IsTrue(waited);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_Reconnect_PreservesOriginalActionAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream { FailSend = true };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, second);
        await RunReconnectValidationAsync(context, second);

        Assert.AreEqual(first.Sent.Single(), second.Sent.Single());
    }

    [TestMethod]
    public async Task SubmitMoveAsync_Reconnect_PreservesExpectedVersionAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream { FailSend = true };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, second);
        await RunReconnectValidationAsync(context, second);

        Assert.AreEqual(VersionThree, second.Sent.Single().SubmitMove.ExpectedVersion);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_ConnectionFailsDuringWrite_ReplaysSameActionIdAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream
        {
            SendCompletion = new TaskCompletionSource(
                TaskCreationOptions.RunContinuationsAsynchronously)
        };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, second);
        await RunWriteFailureReplayAsync(context, first, second);

        Assert.AreEqual(
            first.Sent.Single().SubmitMove.ActionId,
            second.Sent.Single().SubmitMove.ActionId);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_ConnectionFailsDuringWrite_EntersRecoveringStateAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream
        {
            SendCompletion = new TaskCompletionSource(
                TaskCreationOptions.RunContinuationsAsynchronously)
        };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, second);
        await RunWriteFailureReplayAsync(context, first, second);

        Assert.IsTrue(context.Updates.Any(update =>
            update.State == GameplayConnectionState.Recovering));
    }

    [TestMethod]
    public async Task SubmitMoveAsync_UnrelatedReceipt_BlocksSecondActionAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        (bool blocked, _) = await RunUnrelatedReceiptFlowAsync(context, stream);

        Assert.IsTrue(blocked);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_UnrelatedReceipt_SendsSecondActionAfterMatchAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunUnrelatedReceiptFlowAsync(context, stream);

        Assert.AreEqual(TwoCount, stream.Sent.Count);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_UnrelatedReceipt_AssignsNewActionIdAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        (_, GameSessionClientEvent firstSent) =
            await RunUnrelatedReceiptFlowAsync(context, stream);

        Assert.AreNotEqual(
            firstSent.SubmitMove.ActionId,
            stream.Sent.Last().SubmitMove.ActionId);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_DuplicateSnapshots_DoesNotResendAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunDuplicateSnapshotsAsync(context, stream);

        Assert.AreEqual(SingleCount, stream.Sent.Count);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_DuplicateSnapshots_KeepsPendingActionAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunDuplicateSnapshotsAsync(context, stream);

        Assert.IsTrue(context.Updates.Last().HasPendingAction);
    }

    [TestMethod]
    public async Task SendChatAsync_SendFails_ReturnsFalseAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream { FailSend = true };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, second);
        bool sent = await RunFailedChatAsync(context, second);

        Assert.IsFalse(sent);
    }

    [TestMethod]
    public async Task SendChatAsync_SendFails_AttemptsChatOnFirstStreamAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream { FailSend = true };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, second);
        await RunFailedChatAsync(context, second);

        Assert.IsNotNull(first.Sent.Single().SendChatMessage);
    }

    [TestMethod]
    public async Task SendChatAsync_SendFails_DoesNotReplayChatAfterReconnectAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream { FailSend = true };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, second);
        await RunFailedChatAsync(context, second);

        Assert.IsTrue(second.Sent.IsEmpty);
    }

    [TestMethod]
    public async Task SendChatAsync_SendFails_ReportsChatSendFailureAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream { FailSend = true };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, second);
        await RunFailedChatAsync(context, second);

        Assert.IsTrue(context.Updates.Any(update => update.ChatSendFailed));
    }

    [TestMethod]
    [DataRow(StatusCode.Unauthenticated, ClientFailureReason.SessionExpired, false)]
    [DataRow(StatusCode.PermissionDenied, ClientFailureReason.PermissionDenied, false)]
    [DataRow(StatusCode.InvalidArgument, ClientFailureReason.InvalidRequest, false)]
    [DataRow(StatusCode.AlreadyExists, ClientFailureReason.ConnectionReplaced, false)]
    [DataRow(StatusCode.Unauthenticated, ClientFailureReason.CredentialRevoked, true)]
    [DataRow(StatusCode.Unavailable, ClientFailureReason.ServerUnavailable, true)]
    [DataRow(StatusCode.FailedPrecondition, ClientFailureReason.ServerUnavailable, true)]
    [DataRow(StatusCode.FailedPrecondition, ClientFailureReason.ReconnectionExpired, false)]
    public async Task RunAsync_PermanentFailure_StopsRetryingAsync(
        StatusCode statusCode,
        ClientFailureReason expected,
        bool codedFailure)
    {
        (int connectCount, _) = await RunPermanentFailureAsync(statusCode, expected, codedFailure);

        Assert.AreEqual(SingleCount, connectCount);
    }

    [TestMethod]
    [DataRow(StatusCode.Unauthenticated, ClientFailureReason.SessionExpired, false)]
    [DataRow(StatusCode.PermissionDenied, ClientFailureReason.PermissionDenied, false)]
    [DataRow(StatusCode.InvalidArgument, ClientFailureReason.InvalidRequest, false)]
    [DataRow(StatusCode.AlreadyExists, ClientFailureReason.ConnectionReplaced, false)]
    [DataRow(StatusCode.Unauthenticated, ClientFailureReason.CredentialRevoked, true)]
    [DataRow(StatusCode.Unavailable, ClientFailureReason.ServerUnavailable, true)]
    [DataRow(StatusCode.FailedPrecondition, ClientFailureReason.ServerUnavailable, true)]
    [DataRow(StatusCode.FailedPrecondition, ClientFailureReason.ReconnectionExpired, false)]
    public async Task RunAsync_PermanentFailure_ClosesSessionAsync(
        StatusCode statusCode,
        ClientFailureReason expected,
        bool codedFailure)
    {
        (_, GameplaySessionUpdate last) =
            await RunPermanentFailureAsync(statusCode, expected, codedFailure);

        Assert.AreEqual(GameplayConnectionState.Closed, last.State);
    }

    [TestMethod]
    [DataRow(StatusCode.Unauthenticated, ClientFailureReason.SessionExpired, false)]
    [DataRow(StatusCode.PermissionDenied, ClientFailureReason.PermissionDenied, false)]
    [DataRow(StatusCode.InvalidArgument, ClientFailureReason.InvalidRequest, false)]
    [DataRow(StatusCode.AlreadyExists, ClientFailureReason.ConnectionReplaced, false)]
    [DataRow(StatusCode.Unauthenticated, ClientFailureReason.CredentialRevoked, true)]
    [DataRow(StatusCode.Unavailable, ClientFailureReason.ServerUnavailable, true)]
    [DataRow(StatusCode.FailedPrecondition, ClientFailureReason.ServerUnavailable, true)]
    [DataRow(StatusCode.FailedPrecondition, ClientFailureReason.ReconnectionExpired, false)]
    public async Task RunAsync_PermanentFailure_ReportsApplicationReasonAsync(
        StatusCode statusCode,
        ClientFailureReason expected,
        bool codedFailure)
    {
        (_, GameplaySessionUpdate last) =
            await RunPermanentFailureAsync(statusCode, expected, codedFailure);

        Assert.AreEqual(expected, last.Failure);
    }

    [TestMethod]
    public async Task Dispose_ActiveConnection_RejectsLateUpdatesAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        int before = await RunDisposeActiveConnectionAsync(context, stream);

        Assert.AreEqual(before, context.Updates.Count);
    }

    [TestMethod]
    public async Task Dispose_ActiveConnection_CancelsReadStreamAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunDisposeActiveConnectionAsync(context, stream);

        Assert.IsTrue(stream.ReadCancellation.IsCancellationRequested);
    }

    [TestMethod]
    public async Task Dispose_ActiveConnection_DoesNotReconnectAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await RunDisposeActiveConnectionAsync(context, stream);

        Assert.AreEqual(SingleCount, context.Client.ConnectCount);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_AlreadyCancelled_ThrowsOperationCanceledAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            context.Session.SubmitMoveAsync(OriginRow, OriginColumn, cancellation.Token));
    }

    [TestMethod]
    public async Task SubmitMoveAsync_AlreadyCancelled_LeavesStreamEmptyAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        try
        {
            await context.Session.SubmitMoveAsync(OriginRow, OriginColumn, cancellation.Token);
        }
        catch (OperationCanceledException)
        {
        }

        Assert.IsTrue(stream.Sent.IsEmpty);
    }

    [TestMethod]
    public async Task SubmitMoveAsync_AlreadyCancelled_DoesNotSetPendingActionAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        try
        {
            await context.Session.SubmitMoveAsync(OriginRow, OriginColumn, cancellation.Token);
        }
        catch (OperationCanceledException)
        {
        }

        Assert.IsFalse(context.Updates.Last().HasPendingAction);
    }

    private static async Task RunDatabaseFailureAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream first)
    {
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(OriginRow, NextColumn, CancellationToken.None);
        first.Fail(CreateDatabaseFailure());
        await GameplaySessionTestContext.WaitUntilAsync(() => context.Updates.Any(update =>
            update.State == GameplayConnectionState.Closed));
    }

    private static RpcException CreateDatabaseFailure()
    {
        return new RpcException(
            new Status(StatusCode.Unavailable, PrivateSqlDetail),
            new Metadata { { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable } });
    }

    private static async Task<(
        int SentBefore,
        int SentAfter,
        GameplaySessionUpdate Connected,
        GameSessionClientEvent Sent)> RunBeforeInitialSnapshotAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        StubGameSessionClient client = new StubGameSessionClient();
        client.Streams.Enqueue(stream);
        using GameplaySession session = new GameplaySession(client);
        TaskCompletionSource<GameplaySessionUpdate> ready =
            new TaskCompletionSource<GameplaySessionUpdate>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        void ObserveSnapshot(GameplaySessionUpdate update)
        {
            if (update.ServerEvent?.Snapshot is not null)
            {
                ready.TrySetResult(update);
            }
        }
        session.Updated += ObserveSnapshot;
        Task running = session.RunAsync(DefaultGameId, CancellationToken.None);
        try
        {
            for (int attempt = ZeroCount; attempt < BeforeSnapshotAttempts; attempt++)
            {
                await session.SubmitMoveAsync(
                    BeforeSnapshotRow,
                    BeforeSnapshotColumn,
                    CancellationToken.None);
            }
            int sentBeforeSnapshot = stream.Sent.Count;
            stream.Publish(new GameSessionServerEvent
            {
                Snapshot = GameSessionTestData.Snapshot(VersionOne)
            });
            GameplaySessionUpdate connected =
                await ready.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            int sentAfterSnapshot = stream.Sent.Count;
            await session.SubmitMoveAsync(OriginRow, OriginColumn, CancellationToken.None);
            return (sentBeforeSnapshot, sentAfterSnapshot, connected, stream.Sent.Single());
        }
        finally
        {
            session.Updated -= ObserveSnapshot;
            session.Dispose();
            await running.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }
    }

    private static async Task RunEntryConfirmationAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream stream)
    {
        await context.StartAsync();
        GameSessionSnapshot waiting = GameSessionTestData.Snapshot(VersionTwo);
        waiting.Status = WaitingStatus;
        waiting.EntryConfirmationRequired = true;

        stream.Publish(new GameSessionServerEvent { Snapshot = waiting });
        stream.Publish(new GameSessionServerEvent { Snapshot = waiting.Clone() });
        stream.Publish(new GameSessionServerEvent
        {
            Snapshot = GameSessionTestData.Snapshot(VersionThree)
        });
        await GameplaySessionTestContext.WaitUntilAsync(() =>
            context.Session.GetCurrentSnapshot()?.ServerEvent?.Snapshot.Version == VersionThree);
        _ = context.Session.RunAsync(DefaultGameId, CancellationToken.None);
    }

    private static Task SubmitConcurrentMovesAsync(GameplaySessionTestContext context)
    {
        return Task.WhenAll(
            Task.Run(() => context.Session.SubmitMoveAsync(
                OriginRow,
                OriginColumn,
                CancellationToken.None)),
            Task.Run(() => context.Session.SubmitMoveAsync(
                OriginRow,
                NextColumn,
                CancellationToken.None)));
    }

    private static async Task<bool> RunReconnectValidationAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream second)
    {
        await context.StartAsync(VersionThree);
        await context.Session.SubmitMoveAsync(OriginRow, NextColumn, CancellationToken.None);
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Client.ConnectCount == TwoCount);
        GameSessionSnapshot invalid = GameSessionTestData.Snapshot(VersionFour);
        invalid.Cells.RemoveAt(ZeroCount);
        second.Publish(new GameSessionServerEvent
        {
            Snapshot = GameSessionTestData.Snapshot(VersionTwo)
        });
        second.Publish(new GameSessionServerEvent { Snapshot = invalid });
        await GameplaySessionTestContext.WaitUntilAsync(() =>
            context.Updates.Any(update => update.InvalidSnapshot));
        bool waitedForValidSnapshot = second.Sent.IsEmpty;
        second.Publish(new GameSessionServerEvent
        {
            Snapshot = GameSessionTestData.Snapshot(VersionFour)
        });
        await GameplaySessionTestContext.WaitUntilAsync(() => second.Sent.Count == SingleCount);
        return waitedForValidSnapshot;
    }

    private static async Task RunWriteFailureReplayAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream first,
        StubGameSessionStream second)
    {
        await context.StartAsync();
        Task pendingWrite = context.Session.SubmitMoveAsync(
            OriginRow,
            NextColumn,
            CancellationToken.None);
        await GameplaySessionTestContext.WaitUntilAsync(() => first.Sent.Count == SingleCount);
        first.Fail(new IOException(NetworkStoppedDetail));
        await pendingWrite.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Client.ConnectCount == TwoCount);
        second.Publish(new GameSessionServerEvent
        {
            Snapshot = GameSessionTestData.Snapshot(VersionTwo)
        });
        await GameplaySessionTestContext.WaitUntilAsync(() => second.Sent.Count == SingleCount);
    }

    private static async Task<(bool Blocked, GameSessionClientEvent FirstSent)>
        RunUnrelatedReceiptFlowAsync(
            GameplaySessionTestContext context,
            StubGameSessionStream stream)
    {
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(OriginRow, OriginColumn, CancellationToken.None);
        GameSessionClientEvent sent = stream.Sent.Single();
        stream.Publish(ActionResult(AnotherActionId));
        await GameplaySessionTestContext.WaitUntilAsync(() => context.Updates.Any(update =>
            update.ServerEvent?.ActionResult?.ActionId == AnotherActionId));
        await context.Session.SubmitMoveAsync(OriginRow, NextColumn, CancellationToken.None);
        bool blockedSecondAction = stream.Sent.Count == SingleCount;
        stream.Publish(ActionResult(sent.SubmitMove.ActionId));
        await GameplaySessionTestContext.WaitUntilAsync(() =>
            !context.Updates.Last().HasPendingAction);
        await context.Session.SubmitMoveAsync(OriginRow, NextColumn, CancellationToken.None);
        return (blockedSecondAction, sent);
    }

    private static async Task RunDuplicateSnapshotsAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream stream)
    {
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(OriginRow, NextColumn, CancellationToken.None);
        stream.Publish(new GameSessionServerEvent
        {
            Snapshot = GameSessionTestData.Snapshot(VersionTwo)
        });
        stream.Publish(new GameSessionServerEvent
        {
            Snapshot = GameSessionTestData.Snapshot(VersionThree)
        });
        await GameplaySessionTestContext.WaitUntilAsync(() => context.Updates.Any(update =>
            update.ServerEvent?.Snapshot?.Version == VersionThree));
    }

    private static async Task<bool> RunFailedChatAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream second)
    {
        await context.StartAsync();
        second.Publish(new GameSessionServerEvent
        {
            Snapshot = GameSessionTestData.Snapshot(VersionTwo)
        });
        bool sent = await context.Session.SendChatAsync(ChatMessage, CancellationToken.None);
        await GameplaySessionTestContext.WaitUntilAsync(() => context.Updates.Any(update =>
            update.ServerEvent?.Snapshot?.Version == VersionTwo));
        return sent;
    }

    private static async Task<(int ConnectCount, GameplaySessionUpdate Last)>
        RunPermanentFailureAsync(
            StatusCode statusCode,
            ClientFailureReason expected,
            bool codedFailure)
    {
        Metadata trailers = new Metadata();
        if (codedFailure)
        {
            trailers.Add(
                GrpcFailureCodes.TrailerKey,
                expected == ClientFailureReason.CredentialRevoked
                    ? GrpcFailureCodes.CredentialRevoked
                    : GrpcFailureCodes.ServerUnavailable);
        }
        StubGameSessionClient client = new StubGameSessionClient
        {
            ConnectFailure = new RpcException(new Status(statusCode, RejectedDetail), trailers)
        };
        using GameplaySession session = new GameplaySession(client);
        GameplaySessionUpdate? last = null;
        session.Updated += update => last = update;
        await session.RunAsync(DefaultGameId, CancellationToken.None)
            .WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        return (client.ConnectCount, last!);
    }

    private static async Task<int> RunDisposeActiveConnectionAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream stream)
    {
        await context.StartAsync();
        int before = context.Updates.Count;
        context.Session.Dispose();
        stream.Publish(new GameSessionServerEvent
        {
            Snapshot = GameSessionTestData.Snapshot(LateSnapshotVersion)
        });
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsDisposed);
        return before;
    }

    private static GameSessionServerEvent ActionResult(string actionId)
    {
        return new GameSessionServerEvent
        {
            ActionResult = new GameActionResponse
            {
                ActionId = actionId,
                IsAccepted = true
            }
        };
    }
}