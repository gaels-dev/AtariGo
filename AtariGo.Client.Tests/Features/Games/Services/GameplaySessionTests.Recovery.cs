using System.IO;

using Grpc.Core;

using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Tests.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.Services;

public sealed partial class GameplaySessionTests
{
    [TestMethod]
    public async Task RunAsync_RecoveryDeadline_CancelsBlockedAttemptAndStopsAsync()
    {
        // Arrange
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream retry = new StubGameSessionStream();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(
            first, retry, clock);
        await context.StartAsync();
        first.Fail(new IOException("Connection lost."));
        await clock.RecoveryStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        context.Session.RetryConnection();
        await GameplaySessionTestContext.WaitUntilAsync(() => context.Client.ConnectCount == 2);

        // Act
        clock.Advance(TimeSpan.FromSeconds(30));
        await context.Completion.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.AreEqual(ClientFailureReason.ConnectionRecoveryTimeout,
            context.Updates.Last().Failure);
    }

    [TestMethod]
    public async Task RunAsync_RepeatedRetries_DoNotRestartRecoveryDeadlineAsync()
    {
        // Arrange
        StubGameSessionStream first = new StubGameSessionStream();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(
            first, timeProvider: clock);
        await context.StartAsync();
        context.Client.ConnectFailure = new RpcException(
            new Status(StatusCode.Unavailable, "Server unavailable."));
        first.Fail(new IOException("Connection lost."));
        await clock.RecoveryStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        context.Session.RetryConnection();
        await GameplaySessionTestContext.WaitUntilAsync(() => context.Client.ConnectCount >= 2);
        context.Session.RetryConnection();
        await GameplaySessionTestContext.WaitUntilAsync(() => context.Client.ConnectCount >= 3);

        // Act
        clock.Advance(TimeSpan.FromSeconds(30));
        await context.Completion.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.AreEqual(1, clock.ScheduledTimers);
    }

    [TestMethod]
    public async Task RunAsync_ValidRecoverySnapshot_ClearsPreviousDeadlineAsync()
    {
        // Arrange
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream retry = new StubGameSessionStream();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        retry.Publish(new GameSessionServerEvent { Snapshot = GameSessionTestData.Snapshot(2) });
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(
            first, retry, clock);
        await context.StartAsync();
        first.Fail(new IOException("Connection lost."));
        await clock.RecoveryStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        context.Session.RetryConnection();
        await GameplaySessionTestContext.WaitUntilAsync(() =>
            context.Session.GetCurrentSnapshot()?.ServerEvent?.Snapshot.Version == 2);

        // Act
        clock.Advance(TimeSpan.FromSeconds(30));

        // Assert
        Assert.AreEqual(GameplayConnectionState.Connected,
            context.Session.GetCurrentSnapshot()?.State);
    }

    [TestMethod]
    public async Task RunAsync_InvalidRecoverySnapshot_DoesNotClearDeadlineAsync()
    {
        // Arrange
        StubGameSessionStream first = new StubGameSessionStream();
        StubGameSessionStream retry = new StubGameSessionStream();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        GameSessionSnapshot invalid = GameSessionTestData.Snapshot(2);
        invalid.BoardSize = 8;
        retry.Publish(new GameSessionServerEvent { Snapshot = invalid });
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(
            first, retry, clock);
        await context.StartAsync();
        first.Fail(new IOException("Connection lost."));
        await clock.RecoveryStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        context.Session.RetryConnection();
        await GameplaySessionTestContext.WaitUntilAsync(() =>
            context.Updates.Any(update => update.InvalidSnapshot));

        // Act
        clock.Advance(TimeSpan.FromSeconds(30));
        await context.Completion.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.AreEqual(ClientFailureReason.ConnectionRecoveryTimeout,
            context.Updates.Last().Failure);
    }

    [TestMethod]
    public async Task RunAsync_RecoveryDeadline_DiscardsPendingActionAsync()
    {
        // Arrange
        StubGameSessionStream first = new StubGameSessionStream();
        RecoveryTimeProvider clock = new RecoveryTimeProvider();
        await using GameplaySessionTestContext context = new GameplaySessionTestContext(
            first, timeProvider: clock);
        await context.StartAsync();
        await context.Session.SubmitMoveAsync(0, 0, CancellationToken.None);
        first.Fail(new IOException("Connection lost."));
        await clock.RecoveryStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // Act
        clock.Advance(TimeSpan.FromSeconds(30));
        await context.Completion.WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        Assert.IsFalse(context.Updates.Last().HasPendingAction);
    }
}
