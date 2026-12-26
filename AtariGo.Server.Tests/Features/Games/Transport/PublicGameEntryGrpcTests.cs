using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Contracts;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Matchmaking.Application;

using GameSessionSnapshot = AtariGo.Contracts.GameSessionSnapshot;
using GameStreamCall = Grpc.Core.AsyncDuplexStreamingCall<
    AtariGo.Contracts.GameSessionClientEvent, AtariGo.Contracts.GameSessionServerEvent>;

namespace AtariGo.Server.Tests.Features.Games.Transport;

[TestClass]
[TestCategory("Integration")]
public sealed class PublicGameEntryGrpcTests
{
    [TestMethod]
    [DataRow(0)]
    [DataRow(PublicGameRules.EntryGraceSeconds - 1)]
    public async Task Connect_BothPlayersConfirmWithinGrace_StartsGameAsync(
        int confirmationDelay)
    {
        // Arrange
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(host, client, timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;

        // Act
        host.Database.Time.Advance(TimeSpan.FromSeconds(confirmationDelay));
        await ConfirmAsync(white, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);

        // Assert
        Assert.IsTrue(result.Started);
        Assert.AreEqual(new GameConnectionPresence(true, true), result.Presence);
        Game stored = await host.Database.ReadAsync();
        Assert.AreEqual(GameRuntimeState.Playing, stored.State);
        Assert.IsNull(stored.EndReason);
        AssertNoWinner(stored);
        await ReadSnapshotAsync(black, IsPlaying, timeout.Token);
        await ReadSnapshotAsync(white, IsPlaying, timeout.Token);
    }

    [TestMethod]
    public async Task Connect_FirstPlayerConfirms_WaitsForSecondConfirmationAsync()
    {
        // Arrange
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);

        // Act
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(host, client, timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        Game stored = await host.Database.ReadAsync();

        // Assert
        Assert.AreEqual(GameRuntimeState.Waiting, stored.State);
    }

    [TestMethod]
    public async Task Connect_SecondConfirmationAtGraceDeadline_CancelsGameAsync()
    {
        // Arrange
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(host, client, timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;

        // Act
        host.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.EntryGraceSeconds));
        await ConfirmAsync(white, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);

        // Assert
        Assert.IsFalse(result.Started);
        Assert.AreEqual(new GameConnectionPresence(true, false), result.Presence);
        Game stored = await host.Database.ReadAsync();
        Assert.AreEqual(GameRuntimeState.Cancelled, stored.State);
        Assert.AreEqual("ConnectionTimeout", stored.EndReason);
        AssertNoWinner(stored);
        await ReadSnapshotAsync(black, IsCancelled, timeout.Token);
        await ReadSnapshotAsync(white, IsCancelled, timeout.Token);
    }

    [TestMethod]
    public async Task Connect_SecondPlayerDoesNotConfirmByDeadline_CancelsGameAsync()
    {
        // Arrange
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(host, client, timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;

        // Act
        host.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.EntryGraceSeconds));
        await host.Coordinator.AdvanceAsync(host.Database.GameId, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);

        // Assert
        Assert.IsFalse(result.Started);
        Assert.AreEqual(new GameConnectionPresence(true, false), result.Presence);
        Game stored = await host.Database.ReadAsync();
        Assert.AreEqual(GameRuntimeState.Cancelled, stored.State);
        Assert.AreEqual("ConnectionTimeout", stored.EndReason);
        AssertNoWinner(stored);
        await ReadSnapshotAsync(black, IsCancelled, timeout.Token);
        await ReadSnapshotAsync(white, IsCancelled, timeout.Token);
    }

    private static async Task<(PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White)>
        PrepareFirstConfirmationAsync(GameplayGrpcTestHost host,
            GameSession.GameSessionClient client, CancellationToken cancellationToken)
    {
        PublicGameEntry entry = await PrepareGameAsync(host.Database);
        GameStreamCall? black = null;
        GameStreamCall? white = null;
        bool prepared = false;
        try
        {
            black = OpenStream(client, host.BlackIdentity.Credential, cancellationToken);
            white = OpenStream(client, host.WhiteIdentity.Credential, cancellationToken);
            await JoinAsync(black, host.Database.GameId, cancellationToken);
            await JoinAsync(white, host.Database.GameId, cancellationToken);
            host.Database.Time.Advance(TimeSpan.FromSeconds(
                PublicGameRules.PreparationLeadSeconds));
            await host.Coordinator.AdvanceAsync(host.Database.GameId, cancellationToken);
            await ReadSnapshotAsync(black, IsConfirmationRequest, cancellationToken);
            await ReadSnapshotAsync(white, IsConfirmationRequest, cancellationToken);
            await ConfirmAsync(black, cancellationToken);
            await ReadSnapshotAsync(black, IsConfirmationRequest, cancellationToken);
            prepared = true;
            return (entry, black, white);
        }
        finally
        {
            if (!prepared)
            {
                white?.Dispose();
                black?.Dispose();
            }
        }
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

    private static GameStreamCall
        OpenStream(GameSession.GameSessionClient client, string credential,
            CancellationToken cancellationToken)
    {
        Metadata headers = new Metadata { { "x-guest-credential", credential } };
        return client.Connect(new CallOptions(headers, cancellationToken: cancellationToken));
    }

    private static async Task JoinAsync(
        GameStreamCall stream,
        long gameId, CancellationToken cancellationToken)
    {
        await stream.RequestStream.WriteAsync(new GameSessionClientEvent
        {
            JoinGame = new JoinGame { GameId = gameId }
        }, cancellationToken);
        await ReadSnapshotAsync(stream, IsWaiting, cancellationToken);
    }

    private static Task ConfirmAsync(
        GameStreamCall stream,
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

    private static bool IsWaiting(GameSessionSnapshot snapshot)
    {
        return snapshot.Status == GameRuntimeState.Waiting;
    }

    private static bool IsPlaying(GameSessionSnapshot snapshot)
    {
        return snapshot.Status == GameRuntimeState.Playing;
    }

    private static bool IsCancelled(GameSessionSnapshot snapshot)
    {
        return snapshot.Status == GameRuntimeState.Cancelled;
    }

    private static void AssertNoWinner(Game stored)
    {
        string playerResults = string.Join(", ", stored.GamePlayers.Select(player =>
            $"{player.StoneColor}: {player.Result}"));
        Assert.IsFalse(stored.GamePlayers.Any(player => player.Result == "Won"),
            $"A player was marked as winner. Player results: {playerResults}.");
    }

    private static async Task ReadSnapshotAsync(
        GameStreamCall stream,
        Func<GameSessionSnapshot, bool> matches, CancellationToken cancellationToken)
    {
        GameSessionSnapshot? lastSnapshot = null;
        while (await stream.ResponseStream.MoveNext(cancellationToken))
        {
            if (stream.ResponseStream.Current.Snapshot is GameSessionSnapshot snapshot
                && matches(snapshot))
            {
                return;
            }
            lastSnapshot = stream.ResponseStream.Current.Snapshot;
        }
        Assert.Fail($"The stream ended before a snapshot matching {matches.Method.Name} "
            + $"arrived. Last status: {lastSnapshot?.Status}; confirmation required: "
            + $"{lastSnapshot?.EntryConfirmationRequired}.");
    }
}
