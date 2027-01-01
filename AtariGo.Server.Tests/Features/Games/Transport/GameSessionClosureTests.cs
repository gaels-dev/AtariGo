using AtariGo.Contracts;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Transport;

[TestClass]
[TestCategory("Integration")]
public sealed class GameSessionClosureTests
{
    [TestMethod]
    public async Task Connect_CompletedGame_ClosesGracefullyAsync()
    {
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync();
        await FinishGameAsync(test);

        Exception? failure = await TestExceptionCapture.CaptureAsync<Exception>(
            test.CompleteRequestsAsync);

        Assert.IsNull(failure);
    }

    [TestMethod]
    public async Task Connect_RepeatedSurrender_PreservesCompletedVersionAsync()
    {
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync();
        GameSessionClientEvent surrender = await FinishGameAsync(test);
        long version = (await test.Database.ReadAsync()).StateVersion;

        await test.Black.SendAsync(surrender, test.Token);
        await test.CompleteRequestsAsync();
        Game stored = await test.Database.ReadAsync();

        Assert.AreEqual(version, stored.StateVersion);
    }

    [TestMethod]
    public async Task Connect_CancelledStreams_DoesNotFinishActiveGameAsync()
    {
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync();

        await test.CancelStreamsAsync();
        Game stored = await test.Database.ReadAsync();

        Assert.AreEqual(GameRuntimeState.Playing, stored.State);
    }

    private static async Task<GameSessionClientEvent> FinishGameAsync(
        GameSessionActionTestContext test)
    {
        GameSessionClientEvent surrender = new GameSessionClientEvent
        {
            Surrender = new SurrenderGame { ActionId = Guid.NewGuid().ToString("N") }
        };
        await test.Black.SendAsync(surrender, test.Token);
        await test.ReadSnapshotAsync(test.Black,
            snapshot => snapshot.Status == GameRuntimeState.Completed);
        await test.ReadSnapshotAsync(test.White,
            snapshot => snapshot.Status == GameRuntimeState.Completed);
        return surrender;
    }
}
