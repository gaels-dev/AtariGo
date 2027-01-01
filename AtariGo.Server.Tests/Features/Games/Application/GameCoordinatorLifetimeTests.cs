
using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.GameLogic.Models;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;

namespace AtariGo.Server.Tests.Features.Games.Application;

[TestClass]
[TestCategory("Integration")]
public sealed class GameCoordinatorLifetimeTests
{
    private const int CompletionTimeoutSeconds = 5;
    private static readonly TimeSpan completionTimeout =
        TimeSpan.FromSeconds(CompletionTimeoutSeconds);

    [TestMethod]
    public async Task DisposeAsync_ActiveOperation_WaitsForCompletionAsync()
    {
        GameActionLookupInterceptor interceptor = new GameActionLookupInterceptor();
        await using GameplayTestDatabase database =
            await GameplayTestDatabase.CreateAsync(interceptor);
        GameSessionConnection black = await database.ConnectAsync("Black");
        await database.ConnectAsync("White");
        GameActionCommand move = await database.CreateMoveAsync(new BoardPosition(0, 0));
        TaskCompletionSource entered = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        interceptor.LookupAsyncCallback = () => PauseAsync(entered, release.Task);
        Task active = database.Coordinator.ProcessAsync(black, move, CancellationToken.None);
        await entered.Task.WaitAsync(completionTimeout);

        Task closing = database.Coordinator.DisposeAsync().AsTask();
        bool waitedForOperation = !closing.IsCompleted;
        release.TrySetResult();
        await Task.WhenAll(active, closing).WaitAsync(completionTimeout);

        Assert.IsTrue(waitedForOperation);
    }

    private static Task PauseAsync(TaskCompletionSource entered, Task release)
    {
        entered.TrySetResult();
        return release;
    }
}
