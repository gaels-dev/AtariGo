using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Contracts;
using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Matchmaking;
using AtariGo.Server.Data.Entities;
using GameSessionSnapshot = AtariGo.Contracts.GameSessionSnapshot;

namespace AtariGo.Server.Tests.Games;

[TestClass]
[TestCategory("Integration")]
public sealed class PublicGameEntryGrpcTests
{
    [TestMethod]
    [DataRow(0, true, true)]
    [DataRow(2, true, true)]
    [DataRow(PublicGameRules.EntryGraceSeconds, true, false)]
    [DataRow(PublicGameRules.EntryGraceSeconds, false, false)]
    public async Task Connect_PreparedMatch_UsesFreshConfirmationsAsync(
        int confirmationDelay, bool sendsConfirmation, bool shouldStart)
    {
        // Arrange
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        PublicGameEntry entry = await PrepareGameAsync(host.Database);
        using var black = OpenStream(client, host.BlackIdentity.Credential, timeout.Token);
        using var white = OpenStream(client, host.WhiteIdentity.Credential, timeout.Token);
        await JoinAsync(black, host.Database.GameId, timeout.Token);
        await JoinAsync(white, host.Database.GameId, timeout.Token);
        Assert.AreEqual(GameRuntimeState.Waiting, (await host.Database.ReadAsync()).State);

        // Act
        host.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.PreparationLeadSeconds));
        await host.Coordinator.AdvanceAsync(host.Database.GameId, timeout.Token);
        await ReadSnapshotAsync(black, IsConfirmationRequest, timeout.Token);
        await ReadSnapshotAsync(white, IsConfirmationRequest, timeout.Token);
        await ConfirmAsync(black, timeout.Token);
        await ReadSnapshotAsync(black, IsConfirmationRequest, timeout.Token);
        Assert.AreEqual(GameRuntimeState.Waiting, (await host.Database.ReadAsync()).State);
        host.Database.Time.Advance(TimeSpan.FromSeconds(confirmationDelay));
        if (sendsConfirmation)
        {
            await ConfirmAsync(white, timeout.Token);
        }
        else
        {
            await host.Coordinator.AdvanceAsync(host.Database.GameId, timeout.Token);
        }
        PublicGameEntryResult result = await entry.Completion.WaitAsync(timeout.Token);

        // Assert
        Assert.AreEqual(shouldStart, result.Started);
        Assert.AreEqual(new GameConnectionPresence(true, shouldStart), result.Presence);
        Game stored = await host.Database.ReadAsync();
        Assert.AreEqual(shouldStart ? GameRuntimeState.Playing : GameRuntimeState.Cancelled,
            stored.State);
        Assert.AreEqual(shouldStart ? null : "ConnectionTimeout", stored.EndReason);
        Assert.IsFalse(stored.GamePlayers.Any(player => player.Result == "Won"));
        await ReadSnapshotAsync(black, snapshot => snapshot.Status == stored.State, timeout.Token);
    }

    private static async Task<PublicGameEntry> PrepareGameAsync(GameplayTestDatabase database)
    {
        Game game = await database.ReadAsync();
        DateTime startsAt = database.Time.GetUtcNow().UtcDateTime
            .AddSeconds(PublicGameRules.PreparationLeadSeconds);
        var entry = new PublicGameEntry(startsAt,
            startsAt.AddSeconds(PublicGameRules.EntryGraceSeconds));
        GameRuntimeState runtime = await database.ReadProgressAsync();
        database.Registry.StoreProgress(database.GameId,
            runtime with { PublicEntry = entry, DeadlineUtc = entry.ExpiresAtUtc },
            game.StateVersion);
        return entry;
    }

    private static AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent>
        OpenStream(GameSession.GameSessionClient client, string credential,
            CancellationToken cancellationToken)
    {
        Metadata headers = new Metadata { { "x-guest-credential", credential } };
        return client.Connect(new CallOptions(headers, cancellationToken: cancellationToken));
    }

    private static async Task JoinAsync(
        AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> stream,
        long gameId, CancellationToken cancellationToken)
    {
        await stream.RequestStream.WriteAsync(new GameSessionClientEvent
        {
            JoinGame = new JoinGame { GameId = gameId }
        }, cancellationToken);
        await ReadSnapshotAsync(stream, snapshot => snapshot.Status == GameRuntimeState.Waiting,
            cancellationToken);
    }

    private static Task ConfirmAsync(
        AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> stream,
        CancellationToken cancellationToken)
    {
        return stream.RequestStream.WriteAsync(new GameSessionClientEvent
        {
            ConfirmGameEntry = new ConfirmGameEntry()
        }, cancellationToken);
    }

    private static bool IsConfirmationRequest(GameSessionSnapshot snapshot)
    {
        return snapshot.EntryConfirmationRequired;
    }

    private static async Task ReadSnapshotAsync(
        AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> stream,
        Func<GameSessionSnapshot, bool> matches, CancellationToken cancellationToken)
    {
        while (await stream.ResponseStream.MoveNext(cancellationToken))
        {
            if (stream.ResponseStream.Current.Snapshot is GameSessionSnapshot snapshot
                && matches(snapshot))
            {
                return;
            }
        }
        Assert.Fail("The stream ended before the expected snapshot arrived.");
    }
}
