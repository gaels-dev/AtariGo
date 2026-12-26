using AtariGo.Client.Features.Sessions.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Sessions.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class SessionConnectionControllerTests
{
    private static readonly TimeSpan completionTimeout = TimeSpan.FromSeconds(5);

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Start_PreviousExecutionStillActive_DoesNotOpenAnotherStreamAsync(
        bool stopping)
    {
        // Arrange
        ControlledSessionConnectionClient client = new ControlledSessionConnectionClient();
        using SessionConnectionController controller = new SessionConnectionController(client);
        SessionRealtimeCallbacks callbacks = CreateCallbacks();
        controller.Start(callbacks, ApplyImmediately);
        if (stopping)
        {
            controller.Cancel();
        }

        // Act
        controller.Start(callbacks, ApplyImmediately);
        Task stopped = controller.StopAsync();
        client.Completion.SetResult();
        await stopped.WaitAsync(completionTimeout);

        // Assert
        Assert.AreEqual(1, client.StartCalls);
    }

    [TestMethod]
    public async Task StopAsync_StreamStillReleasing_WaitsForCompletionAsync()
    {
        // Arrange
        ControlledSessionConnectionClient client = new ControlledSessionConnectionClient();
        using SessionConnectionController controller = new SessionConnectionController(client);
        controller.Start(CreateCallbacks(), ApplyImmediately);

        // Act
        Task stopped = controller.StopAsync();
        bool completedBeforeStream = stopped.IsCompleted;
        client.Completion.SetResult();
        await stopped.WaitAsync(completionTimeout);

        // Assert
        Assert.IsFalse(completedBeforeStream);
    }

    [TestMethod]
    public async Task Start_NewExecution_DiscardsPreviousQueuedEventsAsync()
    {
        // Arrange
        ControlledSessionConnectionClient client = new ControlledSessionConnectionClient();
        using SessionConnectionController controller = new SessionConnectionController(client);
        Queue<Action> pending = new Queue<Action>();
        List<int> applied = new List<int>();
        SessionRealtimeCallbacks callbacks = new SessionRealtimeCallbacks(
            serverEvent => applied.Add(serverEvent.FriendshipRemoved.FriendUserId), _ => { },
            _ => { });
        controller.Start(callbacks, pending.Enqueue);
        client.Callbacks.EventReceived(CreateRemoval(1));
        Task stopped = controller.StopAsync();
        client.Completion.SetResult();
        await stopped.WaitAsync(completionTimeout);
        client.PrepareNextExecution();

        // Act
        controller.Start(callbacks, pending.Enqueue);
        client.Callbacks.EventReceived(CreateRemoval(2));
        while (pending.TryDequeue(out Action? update))
        {
            update();
        }
        stopped = controller.StopAsync();
        client.Completion.SetResult();
        await stopped.WaitAsync(completionTimeout);

        // Assert
        CollectionAssert.AreEqual(new[] { 2 }, applied);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Run_UnexpectedFailure_ReportsControlledFailureAsync(bool callbackFails)
    {
        // Arrange
        ControlledSessionConnectionClient client = new ControlledSessionConnectionClient();
        using SessionConnectionController controller = new SessionConnectionController(client);
        TaskCompletionSource<ClientFailureReason> reported = new TaskCompletionSource<
            ClientFailureReason>(TaskCreationOptions.RunContinuationsAsynchronously);
        SessionRealtimeCallbacks callbacks = new SessionRealtimeCallbacks(
            _ => throw new InvalidOperationException("PRIVATE_CALLBACK_VALUE"),
            reason => reported.TrySetResult(reason), _ => { });
        controller.Start(callbacks, ApplyImmediately);

        // Act
        if (callbackFails)
        {
            client.FinalEvent = new SessionServerEvent();
            client.Completion.SetResult();
        }
        else
        {
            client.Completion.SetException(new InvalidOperationException("PRIVATE_STREAM_VALUE"));
        }
        ClientFailureReason reason = await reported.Task.WaitAsync(completionTimeout);
        await controller.StopAsync().WaitAsync(completionTimeout);

        // Assert
        Assert.AreEqual(ClientFailureReason.RequestFailed, reason);
    }

    [TestMethod]
    public async Task LogoutAsync_PreviousExecutionFaulted_StillClosesRemoteSessionAsync()
    {
        // Arrange
        ControlledSessionConnectionClient client = new ControlledSessionConnectionClient();
        using SessionConnectionController controller = new SessionConnectionController(client);
        controller.Start(CreateCallbacks(), ApplyImmediately);
        client.Completion.SetException(new InvalidOperationException("PRIVATE_STREAM_VALUE"));

        // Act
        await controller.LogoutAsync(CancellationToken.None).WaitAsync(completionTimeout);

        // Assert
        Assert.AreEqual(1, client.LogoutCalls);
    }

    [TestMethod]
    public async Task Start_ExpiredSession_DoesNotRestartAsync()
    {
        // Arrange
        ControlledSessionConnectionClient client = new ControlledSessionConnectionClient();
        using SessionConnectionController controller = new SessionConnectionController(client);
        SessionRealtimeCallbacks callbacks = CreateCallbacks();
        controller.Start(callbacks, ApplyImmediately);
        client.Callbacks.SessionExpired(ClientFailureReason.SessionExpired);
        client.Completion.SetResult();
        await controller.StopAsync().WaitAsync(completionTimeout);

        // Act
        controller.Start(callbacks, ApplyImmediately);

        // Assert
        Assert.AreEqual(1, client.StartCalls);
    }

    [TestMethod]
    public async Task Start_DisposedController_RejectsNewExecutionAsync()
    {
        // Arrange
        ControlledSessionConnectionClient client = new ControlledSessionConnectionClient();
        using SessionConnectionController controller = new SessionConnectionController(client);
        controller.Start(CreateCallbacks(), ApplyImmediately);
        controller.Dispose();
        client.Completion.SetResult();
        await controller.StopAsync().WaitAsync(completionTimeout);

        // Act
        Action restart = () => controller.Start(CreateCallbacks(), ApplyImmediately);

        // Assert
        Assert.ThrowsExactly<ObjectDisposedException>(restart);
    }

    private static SessionRealtimeCallbacks CreateCallbacks()
    {
        return new SessionRealtimeCallbacks(_ => { }, _ => { }, _ => { });
    }

    private static void ApplyImmediately(Action update)
    {
        update();
    }

    private static SessionServerEvent CreateRemoval(int userId)
    {
        return new SessionServerEvent
        {
            FriendshipRemoved = new FriendshipRemoved { FriendUserId = userId }
        };
    }
}
