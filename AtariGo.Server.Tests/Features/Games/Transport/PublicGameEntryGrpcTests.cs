using AtariGo.Contracts;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Tests.Features.Games.Support;

namespace AtariGo.Server.Tests.Features.Games.Transport;

[TestClass]
[TestCategory("Integration")]
public sealed class PublicGameEntryGrpcTests
{
    [TestMethod]
    public async Task Connect_BothPlayersConfirm_StartsPublicGameAsync()
    {
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync(connectOpponent: false);
        PublicGameEntry entry = await PrepareEntryAsync(test);

        await ConfirmAsync(test.Black, test.Token);
        await ConfirmAsync(test.White, test.Token);
        PublicGameEntryResult result = await entry.Completion.WaitAsync(test.Token);

        Assert.IsTrue(result.Started);
    }

    [TestMethod]
    public async Task Connect_OnlyFirstPlayerConfirms_WaitsForOpponentAsync()
    {
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync(connectOpponent: false);
        PublicGameEntry entry = await PrepareEntryAsync(test);

        await ConfirmAsync(test.Black, test.Token);
        await test.ReadSnapshotAsync(test.Black, snapshot => snapshot.EntryConfirmationRequired);

        Assert.IsFalse(entry.Completion.IsCompleted);
    }

    [TestMethod]
    public async Task Connect_ConfirmationAtDeadline_DoesNotStartGameAsync()
    {
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync(connectOpponent: false);
        PublicGameEntry entry = await PrepareEntryAsync(test);
        await ConfirmAsync(test.Black, test.Token);
        await test.ReadSnapshotAsync(test.Black, snapshot => snapshot.EntryConfirmationRequired);

        test.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.EntryGraceSeconds));
        await ConfirmAsync(test.White, test.Token);
        PublicGameEntryResult result = await entry.Completion.WaitAsync(test.Token);

        Assert.IsFalse(result.Started);
    }

    private static async Task<PublicGameEntry> PrepareEntryAsync(GameSessionActionTestContext test)
    {
        GameRuntimeState runtime = await test.Database.ReadProgressAsync();
        long version = (await test.Database.ReadAsync()).StateVersion;
        DateTime startsAt = test.Database.Time.GetUtcNow().UtcDateTime
            .AddSeconds(PublicGameRules.PreparationLeadSeconds);
        PublicGameEntry entry = new PublicGameEntry(startsAt,
            startsAt.AddSeconds(PublicGameRules.EntryGraceSeconds));
        test.Database.Registry.StoreProgress(test.Database.GameId,
            runtime with { PublicEntry = entry, DeadlineUtc = entry.ExpiresAtUtc }, version);
        await test.ConnectOpponentAsync(GameRuntimeState.Waiting);
        test.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.PreparationLeadSeconds));
        await test.Database.Coordinator.AdvanceAsync(test.Database.GameId, test.Token);
        await test.ReadSnapshotAsync(test.Black, snapshot => snapshot.EntryConfirmationRequired);
        await test.ReadSnapshotAsync(test.White, snapshot => snapshot.EntryConfirmationRequired);
        return entry;
    }

    private static ValueTask ConfirmAsync(
        ControlledGameSessionTransport transport, CancellationToken cancellationToken)
    {
        return transport.SendAsync(new GameSessionClientEvent
        {
            ConfirmGameEntry = new ConfirmGameEntry()
        }, cancellationToken);
    }
}
