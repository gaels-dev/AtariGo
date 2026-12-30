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
    public async Task Connect_BothPlayersConfirmWithinGrace_ConfirmsResultStartedAsync(
        int confirmationDelay)
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(confirmationDelay));
        await ConfirmAsync(white, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);

        Assert.IsTrue(result.Started);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(PublicGameRules.EntryGraceSeconds - 1)]
    public async Task Connect_BothPlayersConfirmWithinGrace_PreservesExpectedResultPresenceAsync(
        int confirmationDelay)
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(confirmationDelay));
        await ConfirmAsync(white, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);

        Assert.AreEqual(new GameConnectionPresence(true, true), result.Presence);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(PublicGameRules.EntryGraceSeconds - 1)]
    public async Task Connect_BothPlayersConfirmWithinGrace_ReturnsPlayingStoredStateAsync(
        int confirmationDelay)
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(confirmationDelay));
        await ConfirmAsync(white, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);
        Game stored = await host.Database.ReadAsync();

        Assert.AreEqual(GameRuntimeState.Playing, stored.State);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(PublicGameRules.EntryGraceSeconds - 1)]
    public async Task Connect_BothPlayersConfirmWithinGrace_LeavesStoredEndReasonUnsetAsync(
        int confirmationDelay)
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(confirmationDelay));
        await ConfirmAsync(white, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);
        Game stored = await host.Database.ReadAsync();

        Assert.IsNull(stored.EndReason);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(PublicGameRules.EntryGraceSeconds - 1)]
    public async Task
    Connect_BothPlayersConfirmWithinGrace_DoesNotDeclareWinnerAsync(
        int confirmationDelay)
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(confirmationDelay));
        await ConfirmAsync(white, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);
        Game stored = await host.Database.ReadAsync();
        string savedPlayerResults = string.Join(
            ", ",
            stored.GamePlayers.Select(player => $"{player.StoneColor}: {player.Result}"));

        Assert.DoesNotContain(
            player => player.Result == "Won",
            stored.GamePlayers,
            $"A player was marked as winner. Player results: {savedPlayerResults}.");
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
    public async Task Connect_SecondConfirmationAtGraceDeadline_RejectsResultStartedAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.EntryGraceSeconds));
        await ConfirmAsync(white, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);

        Assert.IsFalse(result.Started);
    }

    [TestMethod]
    public async Task
    Connect_SecondConfirmationAtGraceDeadline_PreservesExpectedResultPresenceAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.EntryGraceSeconds));
        await ConfirmAsync(white, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);

        Assert.AreEqual(new GameConnectionPresence(true, false), result.Presence);
    }

    [TestMethod]
    public async Task Connect_SecondConfirmationAtGraceDeadline_ReturnsCancelledStoredStateAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.EntryGraceSeconds));
        await ConfirmAsync(white, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);
        Game stored = await host.Database.ReadAsync();

        Assert.AreEqual(GameRuntimeState.Cancelled, stored.State);
    }

    [TestMethod]
    public async Task
    Connect_SecondConfirmationAtGraceDeadline_ReturnsConnectionTimeoutStoredEndReasonAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.EntryGraceSeconds));
        await ConfirmAsync(white, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);
        Game stored = await host.Database.ReadAsync();

        Assert.AreEqual("ConnectionTimeout", stored.EndReason);
    }

    [TestMethod]
    public async Task
    Connect_SecondConfirmationAtGraceDeadline_DoesNotDeclareWinnerAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.EntryGraceSeconds));
        await ConfirmAsync(white, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);
        Game stored = await host.Database.ReadAsync();
        string savedPlayerResults = string.Join(
            ", ",
            stored.GamePlayers.Select(player => $"{player.StoneColor}: {player.Result}"));

        Assert.DoesNotContain(
            player => player.Result == "Won",
            stored.GamePlayers,
            $"A player was marked as winner. Player results: {savedPlayerResults}.");
    }

    [TestMethod]
    public async Task Connect_SecondPlayerDoesNotConfirmByDeadline_RejectsResultStartedAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.EntryGraceSeconds));
        await host.Coordinator.AdvanceAsync(host.Database.GameId, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);

        Assert.IsFalse(result.Started);
    }

    [TestMethod]
    public async Task
    Connect_SecondPlayerDoesNotConfirmByDeadline_PreservesExpectedResultPresenceAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.EntryGraceSeconds));
        await host.Coordinator.AdvanceAsync(host.Database.GameId, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);

        Assert.AreEqual(new GameConnectionPresence(true, false), result.Presence);
    }

    [TestMethod]
    public async Task
    Connect_SecondPlayerDoesNotConfirmByDeadline_ReturnsCancelledStoredStateAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.EntryGraceSeconds));
        await host.Coordinator.AdvanceAsync(host.Database.GameId, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);
        Game stored = await host.Database.ReadAsync();

        Assert.AreEqual(GameRuntimeState.Cancelled, stored.State);
    }

    [TestMethod]
    public async Task
    Connect_SecondPlayerDoesNotConfirmByDeadline_RecordsConnectionTimeoutAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.EntryGraceSeconds));
        await host.Coordinator.AdvanceAsync(host.Database.GameId, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);
        Game stored = await host.Database.ReadAsync();

        Assert.AreEqual("ConnectionTimeout", stored.EndReason);
    }

    [TestMethod]
    public async Task
    Connect_SecondPlayerDoesNotConfirmByDeadline_DoesNotDeclareWinnerAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15));
        var client = new GameSession.GameSessionClient(channel);
        (PublicGameEntry Entry, GameStreamCall Black, GameStreamCall White) readyMatch =
            await PrepareFirstConfirmationAsync(
            host,
            client,
            timeout.Token);
        using GameStreamCall black = readyMatch.Black;
        using GameStreamCall white = readyMatch.White;
        host.Database.Time.Advance(TimeSpan.FromSeconds(PublicGameRules.EntryGraceSeconds));
        await host.Coordinator.AdvanceAsync(host.Database.GameId, timeout.Token);
        PublicGameEntryResult result = await readyMatch.Entry.Completion.WaitAsync(timeout.Token);
        Game stored = await host.Database.ReadAsync();
        string savedPlayerResults = string.Join(
            ", ",
            stored.GamePlayers.Select(player => $"{player.StoneColor}: {player.Result}"));

        Assert.DoesNotContain(
            player => player.Result == "Won",
            stored.GamePlayers,
            $"A player was marked as winner. Player results: {savedPlayerResults}.");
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
        throw new InvalidOperationException(
            $"The stream ended before a snapshot matching {matches.Method.Name} "
            + $"arrived. Last status: {lastSnapshot?.Status}; confirmation required: "
            + $"{lastSnapshot?.EntryConfirmationRequired}.");
    }
}
