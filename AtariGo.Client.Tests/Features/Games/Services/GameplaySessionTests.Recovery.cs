using System.IO;

using Grpc.Core;

using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Tests.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.Services;

public sealed partial class GameplaySessionTests
{
    private const string ConnectionLostDetail = "Connection lost.";
    private const string ServerUnavailableDetail = "Server unavailable.";
    private const int RecoveryTimeoutSeconds = 30;
    private const int RecoveryWaitTimeoutSeconds = 5;
    private const long RecoverySnapshotVersion = 2;
    private const int InvalidBoardSize = 8;
    private const int FirstRetryConnectCount = 2;
    private const int SecondRetryConnectCount = 3;
    private const int SingleTimer = 1;
    private const int MoveRow = 0;
    private const int MoveColumn = 0;

    [TestMethod]
    public async Task RunAsync_RecoveryDeadline_CancelsBlockedAttemptAndStopsAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream retry = new StubGameSessionStream();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, retry, clock);
        await StartRecoveryAsync(context, first, clock);
        context.Session.RetryConnection();
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Client.ConnectCount == FirstRetryConnectCount);

        clock.Advance(TimeSpan.FromSeconds(RecoveryTimeoutSeconds));
        await context.Completion.WaitAsync(TimeSpan.FromSeconds(RecoveryWaitTimeoutSeconds));

        Assert.AreEqual(
            ClientFailureReason.ConnectionRecoveryTimeout,
            context.Updates.Last().Failure);
    }

    [TestMethod]
    public async Task RunAsync_RepeatedRetries_DoNotRestartRecoveryDeadlineAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, timeProvider: clock);
        await context.StartAsync();
        context.Client.ConnectFailure = new RpcException(
            new Status(StatusCode.Unavailable, ServerUnavailableDetail));
        first.Fail(new IOException(ConnectionLostDetail));
        await clock.RecoveryStarted.Task.WaitAsync(
            TimeSpan.FromSeconds(RecoveryWaitTimeoutSeconds));
        context.Session.RetryConnection();
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Client.ConnectCount >= FirstRetryConnectCount);
        context.Session.RetryConnection();
        await GameplaySessionTestContext.WaitUntilAsync(
            () => context.Client.ConnectCount >= SecondRetryConnectCount);

        clock.Advance(TimeSpan.FromSeconds(RecoveryTimeoutSeconds));
        await context.Completion.WaitAsync(TimeSpan.FromSeconds(RecoveryWaitTimeoutSeconds));

        Assert.AreEqual(SingleTimer, clock.ScheduledTimers);
    }

    [TestMethod]
    public async Task RunAsync_ValidRecoverySnapshot_ClearsPreviousDeadlineAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream retry = new StubGameSessionStream();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        retry.Publish(new GameSessionServerEvent
        {
            Snapshot = GameSessionTestData.Snapshot(RecoverySnapshotVersion)
        });
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, retry, clock);
        await StartRecoveryAsync(context, first, clock);
        context.Session.RetryConnection();
        await GameplaySessionTestContext.WaitUntilAsync(() =>
            context.Session.GetCurrentSnapshot()?.ServerEvent?.Snapshot.Version ==
            RecoverySnapshotVersion);

        clock.Advance(TimeSpan.FromSeconds(RecoveryTimeoutSeconds));

        Assert.AreEqual(
            GameplayConnectionState.Connected,
            context.Session.GetCurrentSnapshot()?.State);
    }

    [TestMethod]
    public async Task RunAsync_InvalidRecoverySnapshot_DoesNotClearDeadlineAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream retry = new StubGameSessionStream();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        GameSessionSnapshot invalid = GameSessionTestData.Snapshot(RecoverySnapshotVersion);
        invalid.BoardSize = InvalidBoardSize;
        retry.Publish(new GameSessionServerEvent { Snapshot = invalid });
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, retry, clock);
        await StartRecoveryAsync(context, first, clock);
        context.Session.RetryConnection();
        await GameplaySessionTestContext.WaitUntilAsync(() =>
            context.Updates.Any(update => update.InvalidSnapshot));

        clock.Advance(TimeSpan.FromSeconds(RecoveryTimeoutSeconds));
        await context.Completion.WaitAsync(TimeSpan.FromSeconds(RecoveryWaitTimeoutSeconds));

        Assert.AreEqual(
            ClientFailureReason.ConnectionRecoveryTimeout,
            context.Updates.Last().Failure);
    }

    [TestMethod]
    public async Task RunAsync_RecoveryDeadline_DiscardsPendingActionAsync()
    {
        StubGameSessionStream first = new StubGameSessionStream();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        await using GameplaySessionTestContext context =
            new GameplaySessionTestContext(first, timeProvider: clock);
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(MoveRow, MoveColumn, CancellationToken.None);
        first.Fail(new IOException(ConnectionLostDetail));
        await clock.RecoveryStarted.Task.WaitAsync(
            TimeSpan.FromSeconds(RecoveryWaitTimeoutSeconds));

        clock.Advance(TimeSpan.FromSeconds(RecoveryTimeoutSeconds));
        await context.Completion.WaitAsync(TimeSpan.FromSeconds(RecoveryWaitTimeoutSeconds));

        Assert.IsFalse(context.Updates.Last().HasPendingAction);
    }

    private static async Task StartRecoveryAsync(
        GameplaySessionTestContext context,
        StubGameSessionStream first,
        RecoveryTimeProvider clock)
    {
        await context.StartAsync();
        first.Fail(new IOException(ConnectionLostDetail));
        await clock.RecoveryStarted.Task.WaitAsync(
            TimeSpan.FromSeconds(RecoveryWaitTimeoutSeconds));
    }
}