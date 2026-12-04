using System.IO;
using Grpc.Core;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Games;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class GameplaySessionTests
{
    [TestMethod]
    [DataRow("MatchesContextClientConnectCount")]
    [DataRow("MatchesFirstSentCount")]
    [DataRow("MatchesContextUpdatesLastFailure")]
    public async Task SubmitMoveAsync_DatabaseFailure_MatchesExpectedValuesAsync(
        string observationName)
    {
        var first = new StubGameSessionStream();
        var second = new StubGameSessionStream();
        await using var context = new GameplaySessionTestContext(first, second);
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        first.Fail(
            new RpcException(
                new Status(StatusCode.Unavailable, "PRIVATE_SQL_DETAIL"),
                new Metadata {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable } }));
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Any(update => update.State == GameplayConnectionState.Closed));
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesContextClientConnectCount" => (
                (object? )(1),
                (object? )(context.Client.ConnectCount)),
            "MatchesFirstSentCount" => ((object? )(1), (object? )(first.Sent.Count)),
            "MatchesContextUpdatesLastFailure" => (
                (object? )(ClientFailureReason.ServerUnavailable),
                (object? )(context.Updates.Last().Failure)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SubmitMoveAsync_DatabaseFailure_AcceptsSecondSentIsEmptyAsync()
    {
        var first = new StubGameSessionStream();
        var second = new StubGameSessionStream();
        await using var context = new GameplaySessionTestContext(first, second);
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        first.Fail(
            new RpcException(
                new Status(StatusCode.Unavailable, "PRIVATE_SQL_DETAIL"),
                new Metadata {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable } }));
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Any(update => update.State == GameplayConnectionState.Closed));
        Assert.IsTrue(second.Sent.IsEmpty);
    }


    [TestMethod]
    [DataRow("MatchesSentBeforeSnapshot")]
    [DataRow("MatchesSentAfterSnapshot")]
    [DataRow("MatchesConnectedState")]
    [DataRow("MatchesSentSubmitMoveRow")]
    [DataRow("MatchesSentSubmitMoveColumn")]
    public async Task SubmitMoveAsync_BeforeInitialSnapshot_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        StubGameSessionStream stream = new StubGameSessionStream();
        StubGameSessionClient client = new StubGameSessionClient();
        client.Streams.Enqueue(stream);
        using GameplaySession session = new GameplaySession(client);
        TaskCompletionSource<GameplaySessionUpdate> ready = new TaskCompletionSource<GameplaySessionUpdate>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        void ObserveSnapshot(GameplaySessionUpdate update)
        {
            if (update.ServerEvent?.Snapshot is not null)
            {
                ready.TrySetResult(update);
            }
        }

        session.Updated += ObserveSnapshot;
        Task running = session.RunAsync(1, CancellationToken.None);
        try
        {
            for (int attempt = 0; attempt < 100; attempt++)
            {
                await session.SubmitMoveAsync(4, 4, CancellationToken.None);
            }

            int sentBeforeSnapshot = stream.Sent.Count;
            stream.Publish(
                new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(1) });
            GameplaySessionUpdate connected = await ready.Task.WaitAsync(TimeSpan.FromSeconds(5));
            int sentAfterSnapshot = stream.Sent.Count;
            await session.SubmitMoveAsync(0, 0, CancellationToken.None);
            observations["MatchesSentBeforeSnapshot"] = (
                (object? )(0),
                (object? )(sentBeforeSnapshot));
            observations["MatchesSentAfterSnapshot"] = (
                (object? )(0),
                (object? )(sentAfterSnapshot));
            observations["MatchesConnectedState"] = (
                (object? )(GameplayConnectionState.Connected),
                (object? )(connected.State));
            GameSessionClientEvent sent = stream.Sent.Single();
            observations["MatchesSentSubmitMoveRow"] = (
                (object? )(0),
                (object? )(sent.SubmitMove.Row));
            observations["MatchesSentSubmitMoveColumn"] = (
                (object? )(0),
                (object? )(sent.SubmitMove.Column));
        }
        finally
        {
            session.Updated -= ObserveSnapshot;
            session.Dispose();
            await running.WaitAsync(TimeSpan.FromSeconds(5));
        }

        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task SubmitMoveAsync_BeforeInitialSnapshot_RejectsConnectedHasPendingActionAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        StubGameSessionClient client = new StubGameSessionClient();
        client.Streams.Enqueue(stream);
        using GameplaySession session = new GameplaySession(client);
        TaskCompletionSource<GameplaySessionUpdate> ready = new TaskCompletionSource<GameplaySessionUpdate>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        void ObserveSnapshot(GameplaySessionUpdate update)
        {
            if (update.ServerEvent?.Snapshot is not null)
            {
                ready.TrySetResult(update);
            }
        }

        session.Updated += ObserveSnapshot;
        Task running = session.RunAsync(1, CancellationToken.None);
        try
        {
            for (int attempt = 0; attempt < 100; attempt++)
            {
                await session.SubmitMoveAsync(4, 4, CancellationToken.None);
            }

            int sentBeforeSnapshot = stream.Sent.Count;
            stream.Publish(
                new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(1) });
            GameplaySessionUpdate connected = await ready.Task.WaitAsync(TimeSpan.FromSeconds(5));
            int sentAfterSnapshot = stream.Sent.Count;
            await session.SubmitMoveAsync(0, 0, CancellationToken.None);
            Assert.IsFalse(connected.HasPendingAction);
            GameSessionClientEvent sent = stream.Sent.Single();
        }
        finally
        {
            session.Updated -= ObserveSnapshot;
            session.Dispose();
            await running.WaitAsync(TimeSpan.FromSeconds(5));
        }
    }


    [TestMethod]
    public async Task RunAsync_PendingOwnTurn_SendsAcknowledgementAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        GameSessionSnapshot pending = GameSessionTestData.Snapshot(2);
        pending.TurnConfirmationPending = true;
        pending.TurnConfirmationVersion = 2;
        stream.Publish(new GameSessionServerEvent { Snapshot = pending });
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.Sent.Count == 1);
        Assert.AreEqual(2, stream.Sent.Single().AcknowledgeTurn.Version);
    }


    [TestMethod]
    public async Task RunAsync_EntryConfirmationRequested_MatchesContextClientConnectCountAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        GameSessionSnapshot waiting = GameSessionTestData.Snapshot(2);
        waiting.Status = "Waiting";
        waiting.EntryConfirmationRequired = true;
        stream.Publish(new GameSessionServerEvent { Snapshot = waiting });
        stream.Publish(new GameSessionServerEvent { Snapshot = waiting.Clone() });
        stream.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(3) });
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Session.GetCurrentSnapshot()?.ServerEvent?.Snapshot.Version == 3);
        _ = context.Session.RunAsync(1, CancellationToken.None);
        Assert.AreEqual(1, context.Client.ConnectCount);
    }


    [TestMethod]
    public async Task RunAsync_EntryConfirmationRequested_HasStreamSentSingleConfirmGameEntryAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        GameSessionSnapshot waiting = GameSessionTestData.Snapshot(2);
        waiting.Status = "Waiting";
        waiting.EntryConfirmationRequired = true;
        stream.Publish(new GameSessionServerEvent { Snapshot = waiting });
        stream.Publish(new GameSessionServerEvent { Snapshot = waiting.Clone() });
        stream.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(3) });
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Session.GetCurrentSnapshot()?.ServerEvent?.Snapshot.Version == 3);
        _ = context.Session.RunAsync(1, CancellationToken.None);
        Assert.IsNotNull(stream.Sent.Single().ConfirmGameEntry);
    }


    [TestMethod]
    public async Task RunAsync_PendingOpponentTurn_DoesNotSendAcknowledgementAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        GameSessionSnapshot pending = GameSessionTestData.Snapshot(2);
        pending.CurrentTurn = GameStoneState.White;
        pending.TurnConfirmationPending = true;
        pending.TurnConfirmationVersion = 2;
        stream.Publish(new GameSessionServerEvent { Snapshot = pending });
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Any(update => update.ServerEvent?.Snapshot?.Version == 2));
        Assert.IsTrue(stream.Sent.IsEmpty);
    }


    [TestMethod]
    public async Task SubmitMoveAsync_ConcurrentActions_MatchesStreamSentCountAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await Task.WhenAll(
            Task.Run(() => context.Session.SubmitMoveAsync(0, 0, CancellationToken.None)),
            Task.Run(() => context.Session.SubmitMoveAsync(0, 1, CancellationToken.None)));
        Assert.AreEqual(1, stream.Sent.Count);
    }


    [TestMethod]
    public async Task
        SubmitMoveAsync_ConcurrentActions_AcceptsContextUpdatesLastHasPendingActionAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await Task.WhenAll(
            Task.Run(() => context.Session.SubmitMoveAsync(0, 0, CancellationToken.None)),
            Task.Run(() => context.Session.SubmitMoveAsync(0, 1, CancellationToken.None)));
        Assert.IsTrue(context.Updates.Last().HasPendingAction);
    }


    [TestMethod]
    public async Task SubmitMoveAsync_Reconnect_AcceptsWaitedForValidSnapshotAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream
        {
            FailSend = true
        };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(
            first,
            second);
        await context.StartAsync(3);
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        await GameplaySessionTestContext.WaitUntilAsync(() => context.Client.ConnectCount == 2);
        GameSessionSnapshot invalid = GameSessionTestData.Snapshot(4);
        invalid.Cells.RemoveAt(0);
        second.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(2) });
        second.Publish(new GameSessionServerEvent { Snapshot = invalid });
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Any(update => update.InvalidSnapshot));
        bool waitedForValidSnapshot = second.Sent.IsEmpty;
        second.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(4) });
        await GameplaySessionTestContext.WaitUntilAsync(() => second.Sent.Count == 1);
        Assert.IsTrue(waitedForValidSnapshot);
        {
        }
    }


    [TestMethod]
    [DataRow("MatchesSecondSentSingle")]
    [DataRow("MatchesSentSingleSubmitMoveExpectedVersion")]
    public async Task SubmitMoveAsync_Reconnect_MatchesExpectedValuesAsync(string observationName)
    {
        StubGameSessionStream first = new StubGameSessionStream
        {
            FailSend = true
        };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(
            first,
            second);
        await context.StartAsync(3);
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        await GameplaySessionTestContext.WaitUntilAsync(() => context.Client.ConnectCount == 2);
        GameSessionSnapshot invalid = GameSessionTestData.Snapshot(4);
        invalid.Cells.RemoveAt(0);
        second.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(2) });
        second.Publish(new GameSessionServerEvent { Snapshot = invalid });
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Any(update => update.InvalidSnapshot));
        bool waitedForValidSnapshot = second.Sent.IsEmpty;
        second.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(4) });
        await GameplaySessionTestContext.WaitUntilAsync(() => second.Sent.Count == 1);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesSecondSentSingle" => (
                (object? )(first.Sent.Single()),
                (object? )(second.Sent.Single())),
            "MatchesSentSingleSubmitMoveExpectedVersion" => (
                (object? )(long)(3),
                (object? )(second.Sent.Single().SubmitMove.ExpectedVersion)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        SubmitMoveAsync_ConnectionFailsDuringWrite_MatchesSentSingleSubmitMoveActionIdAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream
        {
            SendCompletion = new TaskCompletionSource(
                TaskCreationOptions.RunContinuationsAsynchronously)
        };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(
            first,
            second);
        await context.StartAsync();
        Task pendingWrite = context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        await GameplaySessionTestContext.WaitUntilAsync(() => first.Sent.Count == 1);
        first.Fail(new IOException("The network stopped."));
        await pendingWrite.WaitAsync(TimeSpan.FromSeconds(5));
        await GameplaySessionTestContext.WaitUntilAsync(() => context.Client.ConnectCount == 2);
        second.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(2) });
        await GameplaySessionTestContext.WaitUntilAsync(() => second.Sent.Count == 1);
        Assert.AreEqual(
            first.Sent.Single().SubmitMove.ActionId,
            second.Sent.Single().SubmitMove.ActionId);
        _ = context.Updates.Any(update => update.State == GameplayConnectionState.Recovering);
    }


    [TestMethod]
    public async Task
        SubmitMoveAsync_ConnectionFailsDuringWrite_AcceptsUpdateStateGameplayConnectionStateRecoveringAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream
        {
            SendCompletion = new TaskCompletionSource(
                TaskCreationOptions.RunContinuationsAsynchronously)
        };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(
            first,
            second);
        await context.StartAsync();
        Task pendingWrite = context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        await GameplaySessionTestContext.WaitUntilAsync(() => first.Sent.Count == 1);
        first.Fail(new IOException("The network stopped."));
        await pendingWrite.WaitAsync(TimeSpan.FromSeconds(5));
        await GameplaySessionTestContext.WaitUntilAsync(() => context.Client.ConnectCount == 2);
        second.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(2) });
        await GameplaySessionTestContext.WaitUntilAsync(() => second.Sent.Count == 1);
        {
        }

        Assert.IsTrue(
            context.Updates.Any(update => update.State == GameplayConnectionState.Recovering));
    }


    [TestMethod]
    public async Task SubmitMoveAsync_UnrelatedReceipt_AcceptsBlockedSecondActionAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(0, 0, CancellationToken.None);
        GameSessionClientEvent sent = stream.Sent.Single();
        stream.Publish(ActionResult("another-action"));
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Any(
                update => update.ServerEvent?.ActionResult?.ActionId == "another-action"));
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        bool blockedSecondAction = stream.Sent.Count == 1;
        stream.Publish(ActionResult(sent.SubmitMove.ActionId));
        await GameplaySessionTestContext.WaitUntilAsync(
            () => !context.Updates.Last().HasPendingAction);
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        Assert.IsTrue(blockedSecondAction);
    }


    [TestMethod]
    public async Task SubmitMoveAsync_UnrelatedReceipt_MatchesStreamSentCountAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(0, 0, CancellationToken.None);
        GameSessionClientEvent sent = stream.Sent.Single();
        stream.Publish(ActionResult("another-action"));
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Any(
                update => update.ServerEvent?.ActionResult?.ActionId == "another-action"));
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        bool blockedSecondAction = stream.Sent.Count == 1;
        stream.Publish(ActionResult(sent.SubmitMove.ActionId));
        await GameplaySessionTestContext.WaitUntilAsync(
            () => !context.Updates.Last().HasPendingAction);
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        Assert.AreEqual(2, stream.Sent.Count);
    }


    [TestMethod]
    public async Task SubmitMoveAsync_UnrelatedReceipt_AreNotEqualSentLastSubmitMoveActionIdAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(0, 0, CancellationToken.None);
        GameSessionClientEvent sent = stream.Sent.Single();
        stream.Publish(ActionResult("another-action"));
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Any(
                update => update.ServerEvent?.ActionResult?.ActionId == "another-action"));
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        bool blockedSecondAction = stream.Sent.Count == 1;
        stream.Publish(ActionResult(sent.SubmitMove.ActionId));
        await GameplaySessionTestContext.WaitUntilAsync(
            () => !context.Updates.Last().HasPendingAction);
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        Assert.AreNotEqual(sent.SubmitMove.ActionId, stream.Sent.Last().SubmitMove.ActionId);
    }


    [TestMethod]
    public async Task SubmitMoveAsync_DuplicateSnapshots_MatchesStreamSentCountAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        stream.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(2) });
        stream.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(3) });
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Any(update => update.ServerEvent?.Snapshot?.Version == 3));
        Assert.AreEqual(1, stream.Sent.Count);
    }


    [TestMethod]
    public async Task
        SubmitMoveAsync_DuplicateSnapshots_AcceptsContextUpdatesLastHasPendingActionAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(0, 1, CancellationToken.None);
        stream.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(2) });
        stream.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(3) });
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Any(update => update.ServerEvent?.Snapshot?.Version == 3));
        Assert.IsTrue(context.Updates.Last().HasPendingAction);
    }


    [TestMethod]
    public async Task SendChatAsync_SendFails_RejectsSentAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream
        {
            FailSend = true
        };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(
            first,
            second);
        await context.StartAsync();
        second.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(2) });
        bool sent = await context.Session.SendChatAsync("Hello", CancellationToken.None);
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Any(update => update.ServerEvent?.Snapshot?.Version == 2));
        Assert.IsFalse(sent);
        _ = context.Updates.Any(update => update.ChatSendFailed);
    }


    [TestMethod]
    public async Task SendChatAsync_SendFails_HasFirstSentSingleSendChatMessageAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream
        {
            FailSend = true
        };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(
            first,
            second);
        await context.StartAsync();
        second.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(2) });
        bool sent = await context.Session.SendChatAsync("Hello", CancellationToken.None);
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Any(update => update.ServerEvent?.Snapshot?.Version == 2));
        Assert.IsNotNull(first.Sent.Single().SendChatMessage);
        _ = context.Updates.Any(update => update.ChatSendFailed);
    }


    [TestMethod]
    [DataRow("AcceptsSecondSentIsEmpty")]
    [DataRow("AcceptsAnyUpdateUpdateChatSendFailed")]
    public async Task SendChatAsync_SendFails_AcceptsExpectedConditionsAsync(string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        StubGameSessionStream first = new StubGameSessionStream
        {
            FailSend = true
        };
        StubGameSessionStream second = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(
            first,
            second);
        await context.StartAsync();
        second.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(2) });
        bool sent = await context.Session.SendChatAsync("Hello", CancellationToken.None);
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Updates.Any(update => update.ServerEvent?.Snapshot?.Version == 2));
        observations["AcceptsSecondSentIsEmpty"] = second.Sent.IsEmpty;
        observations["AcceptsAnyUpdateUpdateChatSendFailed"] = context.Updates.Any(
            update => update.ChatSendFailed);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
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
    public async Task RunAsync_PermanentFailure_MatchesClientConnectCountAsync(
        StatusCode statusCode,
        ClientFailureReason expected,
        bool codedFailure)
    {
        var trailers = new Metadata();
        if (codedFailure)
        {
            trailers.Add(
                GrpcFailureCodes.TrailerKey,
                expected == ClientFailureReason.CredentialRevoked ? GrpcFailureCodes.CredentialRevoked : GrpcFailureCodes.ServerUnavailable);
        }

        StubGameSessionClient client = new StubGameSessionClient
        {
            ConnectFailure = new RpcException(new Status(statusCode, "Rejected."), trailers)
        };
        using GameplaySession session = new GameplaySession(client);
        GameplaySessionUpdate? last = null;
        session.Updated += update => last = update;
        await session.RunAsync(1, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        (
            object? expectedObservation,
            object? actualObservation) = ((object? )(1), (object? )(client.ConnectCount));
        Assert.AreEqual(expectedObservation, actualObservation);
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
    public async Task RunAsync_PermanentFailure_MatchesLastStateAsync(
        StatusCode statusCode,
        ClientFailureReason expected,
        bool codedFailure)
    {
        var trailers = new Metadata();
        if (codedFailure)
        {
            trailers.Add(
                GrpcFailureCodes.TrailerKey,
                expected == ClientFailureReason.CredentialRevoked ? GrpcFailureCodes.CredentialRevoked : GrpcFailureCodes.ServerUnavailable);
        }

        StubGameSessionClient client = new StubGameSessionClient
        {
            ConnectFailure = new RpcException(new Status(statusCode, "Rejected."), trailers)
        };
        using GameplaySession session = new GameplaySession(client);
        GameplaySessionUpdate? last = null;
        session.Updated += update => last = update;
        await session.RunAsync(1, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        (object? expectedObservation, object? actualObservation) = (
            (object? )(GameplayConnectionState.Closed),
            (object? )(last!.State));
        Assert.AreEqual(expectedObservation, actualObservation);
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
    public async Task RunAsync_PermanentFailure_MatchesLastFailureAsync(
        StatusCode statusCode,
        ClientFailureReason expected,
        bool codedFailure)
    {
        var trailers = new Metadata();
        if (codedFailure)
        {
            trailers.Add(
                GrpcFailureCodes.TrailerKey,
                expected == ClientFailureReason.CredentialRevoked ? GrpcFailureCodes.CredentialRevoked : GrpcFailureCodes.ServerUnavailable);
        }

        StubGameSessionClient client = new StubGameSessionClient
        {
            ConnectFailure = new RpcException(new Status(statusCode, "Rejected."), trailers)
        };
        using GameplaySession session = new GameplaySession(client);
        GameplaySessionUpdate? last = null;
        session.Updated += update => last = update;
        await session.RunAsync(1, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));
        (
            object? expectedObservation,
            object? actualObservation) = ((object? )(expected), (object? )(last!.Failure));
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesContextUpdatesCount")]
    [DataRow("MatchesContextClientConnectCount")]
    public async Task Dispose_ActiveConnection_MatchesExpectedValuesAsync(string observationName)
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        int before = context.Updates.Count;
        context.Session.Dispose();
        stream.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(9) });
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsDisposed);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesContextUpdatesCount" => ((object? )(before), (object? )(context.Updates.Count)),
            "MatchesContextClientConnectCount" => (
                (object? )(1),
                (object? )(context.Client.ConnectCount)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        Dispose_ActiveConnection_AcceptsStreamReadCancellationIsCancellationRequestedAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        int before = context.Updates.Count;
        context.Session.Dispose();
        stream.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(9) });
        await GameplaySessionTestContext.WaitUntilAsync(() => stream.IsDisposed);
        Assert.IsTrue(stream.ReadCancellation.IsCancellationRequested);
    }


    [TestMethod]
    public async Task
        SubmitMoveAsync_AlreadyCancelled_ThrowsAsyncSessionSubmitMoveAsyncCancellationTokenAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => context.Session.SubmitMoveAsync(0, 0, cancellation.Token));
    }


    [TestMethod]
    public async Task SubmitMoveAsync_AlreadyCancelled_AcceptsStreamSentIsEmptyAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => context.Session.SubmitMoveAsync(0, 0, cancellation.Token));
        Assert.IsTrue(stream.Sent.IsEmpty);
    }


    [TestMethod]
    public async Task
        SubmitMoveAsync_AlreadyCancelled_RejectsContextUpdatesLastHasPendingActionAsync()
    {
        StubGameSessionStream stream = new StubGameSessionStream();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(stream);
        await context.StartAsync();
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await ExceptionRecorder.RecordAsync<OperationCanceledException>(
            () => context.Session.SubmitMoveAsync(0, 0, cancellation.Token));
        Assert.IsFalse(context.Updates.Last().HasPendingAction);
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