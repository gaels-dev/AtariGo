using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Application.Sessions;

[TestClass]
[TestCategory("Unit")]
public sealed class GameSessionRegistryTests
{
    private const int OperationTimeoutSeconds = 5;

    private const long SharedGameId = 42;

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task
    DisconnectPlayerAsync_InProgressOperation_ConfirmsPlayerIsRevokedAsync(bool guest)
    {
        using var operations = new GameOperationGate();
        var registry = new GameSessionRegistry(TimeProvider.System, operations);
        Guid guestId = Guid.NewGuid();
        string key = guest ? GameSessionRules.CreateGuestKey(
            guestId) : GameSessionRules.CreateUserKey(1);
        using GameSessionConnection player = registry.Connect(CreateDefinition(
            (key, "Black"), ("user:2", "White")));
        using GameSessionConnection opponent = registry.Connect(CreateDefinition(
            ("user:2", "White"), (key, "Black")));
        Task revoked;
        using (await operations.EnterAsync(SharedGameId, CancellationToken.None))
        {
            revoked = guest ? registry.DisconnectGuestAsync(
                guestId) : registry.DisconnectUserAsync(1);
        }

        await revoked.WaitAsync(TimeSpan.FromSeconds(OperationTimeoutSeconds));

        Assert.IsTrue(player.IsRevoked);
        registry.PublishChatMessage(player, "Rejected message");
    }

    [TestMethod]
    public async Task Connect_TwoPlayers_ConfirmsUpdatedBlackSnapshotOpponentConnectedAsync()
    {
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionDefinition blackPlayerDefinition = CreateDefinition(
            ("user:1", "Black"), ("user:2", "White"));
        GameSessionConnection blackConnection = registry.Connect(blackPlayerDefinition);
        GameSessionSnapshot initialBlackSnapshot = await ReadSnapshotAsync(blackConnection);
        GameSessionConnection whiteConnection = registry.Connect(CreateDefinition(
            ("user:2", "White"), ("user:1", "Black")));
        GameSessionSnapshot updatedBlackSnapshot = await ReadSnapshotAsync(blackConnection);
        GameSessionSnapshot initialWhiteSnapshot = await ReadSnapshotAsync(whiteConnection);

        Assert.IsTrue(updatedBlackSnapshot.OpponentConnected);
    }

    [TestMethod]
    public async Task Disconnect_Player_ConfirmsOpponentDisconnectedAsync()
    {
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionConnection hostConnection = registry.Connect(CreateDefinition(
            ("user:1", "Black"), ("user:2", "White")));
        GameSessionConnection opponentConnection = registry.Connect(CreateDefinition(
            ("user:2", "White"), ("user:1", "Black")));
        await ReadSnapshotAsync(hostConnection);
        await ReadSnapshotAsync(hostConnection);
        await ReadSnapshotAsync(opponentConnection);
        registry.Disconnect(opponentConnection);
        GameSessionSnapshot disconnectedSnapshot = await ReadSnapshotAsync(hostConnection);

        Assert.IsTrue(disconnectedSnapshot.OpponentDisconnected);
        registry.Disconnect(hostConnection);
    }

    [TestMethod]
    public async Task Reconnect_SamePlayer_RejectsWaitToReadAsync()
    {
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionDefinition definition = CreateDefinition(("user:1", "Black"),
            ("user:2", "White"));
        GameSessionConnection originalConnection = registry.Connect(definition);
        await ReadSnapshotAsync(originalConnection);
        GameSessionConnection replacementConnection = registry.Connect(definition);
        await ReadSnapshotAsync(replacementConnection);
        registry.Disconnect(originalConnection);
        GameSessionConnection opponentConnection = registry.Connect(CreateDefinition(
            ("user:2", "White"), ("user:1", "Black")));
        GameSessionSnapshot replacementSnapshot = await ReadSnapshotAsync(replacementConnection);

        Assert.IsFalse(await originalConnection.Events.WaitToReadAsync());
        registry.Disconnect(opponentConnection);
        registry.Disconnect(replacementConnection);
    }

    [TestMethod]
    public async Task PublishChatMessage_ConnectedPlayers_PreservesTextInRestoredHistoryAsync()
    {
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionConnection blackConnection = registry.Connect(CreateDefinition(
            ("user:1", "Black"), ("user:2", "White")));
        GameSessionConnection whiteConnection = registry.Connect(CreateDefinition(
            ("user:2", "White"), ("user:1", "Black")));
        await ReadSnapshotAsync(blackConnection);
        await ReadSnapshotAsync(blackConnection);
        await ReadSnapshotAsync(whiteConnection);
        ChatMessageSubmissionResult result = registry.PublishChatMessage(blackConnection,
            "  Hello, opponent!  ");
        GameSessionDelivery senderDelivery = await blackConnection.Events.ReadAsync();
        GameSessionDelivery opponentDelivery = await whiteConnection.Events.ReadAsync();
        GameSessionConnection reconnectedBlack = registry.Connect(CreateDefinition(
            ("user:1", "Black"), ("user:2", "White")));
        GameSessionSnapshot restoredSnapshot = await ReadSnapshotAsync(reconnectedBlack);

        Assert.AreEqual("Hello, opponent!", restoredSnapshot.ChatHistory[0].Text);
    }

    [TestMethod]
    [DataRow(1999, ChatMessageSubmissionResult.Rejected)]
    [DataRow(2000, ChatMessageSubmissionResult.Accepted)]
    public void PublishChatMessage_ReconnectedPlayer_EnforcesSendInterval(
        int elapsedMilliseconds, ChatMessageSubmissionResult expected)
    {
        var clock = new ManualTimeProvider();
        using var operations = new GameOperationGate();
        var registry = new GameSessionRegistry(clock, operations);
        GameSessionDefinition definition = CreateDefinition(("user:1", "Black"),
            ("user:2", "White"));
        GameSessionConnection connection = registry.Connect(definition);
        registry.PublishChatMessage(connection, "First");
        registry.Disconnect(connection);
        GameSessionConnection reconnected = registry.Connect(definition);
        clock.Advance(TimeSpan.FromMilliseconds(elapsedMilliseconds));
        ChatMessageSubmissionResult result = registry.PublishChatMessage(reconnected, "Second");

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public async Task PublishChatMessage_RateLimitedSender_ReturnsReplyTextAsync()
    {
        var clock = new ManualTimeProvider();
        using var operations = new GameOperationGate();
        var registry = new GameSessionRegistry(clock, operations);
        GameSessionConnection black = registry.Connect(CreateDefinition(
            ("user:1", "Black"), ("user:2", "White")));
        GameSessionConnection white = registry.Connect(CreateDefinition(
            ("user:2", "White"), ("user:1", "Black")));
        await ReadSnapshotAsync(black);
        await ReadSnapshotAsync(black);
        await ReadSnapshotAsync(white);
        registry.PublishChatMessage(black, "First");
        await black.Events.ReadAsync();
        await white.Events.ReadAsync();
        registry.PublishChatMessage(black, "Too soon");
        GameSessionDelivery rejection = await black.Events.ReadAsync();
        ChatMessageSubmissionResult result = registry.PublishChatMessage(white, "Reply");
        GameSessionDelivery opponentDelivery = await white.Events.ReadAsync();

        Assert.AreEqual("Reply", opponentDelivery.ChatMessage?.Text);
    }

    [TestMethod]
    public async Task PublishChatMessage_InvalidText_ReturnsEmptyEmptyResultAsync()
    {
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionConnection connection = registry.Connect(CreateDefinition(
            ("user:1", "Black"), ("user:2", "White")));
        await ReadSnapshotAsync(connection);
        string longMessage = new string ('x', GameSessionRules.MaximumChatMessageLength + 1);
        ChatMessageSubmissionResult emptyResult = registry.PublishChatMessage(connection, "   ");
        GameSessionDelivery emptyRejection = await connection.Events.ReadAsync();
        ChatMessageSubmissionResult longResult = registry.PublishChatMessage(connection,
            longMessage);
        GameSessionDelivery lengthRejection = await connection.Events.ReadAsync();

        Assert.AreEqual(ChatMessageSubmissionResult.Empty, emptyResult);
        registry.Disconnect(connection);
    }

    [TestMethod]
    public async Task PublishChatMessage_InvalidText_ReturnsTooLongLongResultAsync()
    {
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionConnection connection = registry.Connect(CreateDefinition(
            ("user:1", "Black"), ("user:2", "White")));
        await ReadSnapshotAsync(connection);
        string longMessage = new string ('x', GameSessionRules.MaximumChatMessageLength + 1);
        ChatMessageSubmissionResult emptyResult = registry.PublishChatMessage(connection, "   ");
        GameSessionDelivery emptyRejection = await connection.Events.ReadAsync();
        ChatMessageSubmissionResult longResult = registry.PublishChatMessage(connection,
            longMessage);
        GameSessionDelivery lengthRejection = await connection.Events.ReadAsync();

        Assert.AreEqual(ChatMessageSubmissionResult.TooLong, longResult);
        registry.Disconnect(connection);
    }

    private static async Task<GameSessionSnapshot> ReadSnapshotAsync(
        GameSessionConnection connection)
    {
        GameSessionDelivery delivery = await connection.Events.ReadAsync();
        return delivery.Snapshot
            ?? throw new InvalidOperationException("A game snapshot was expected.");
    }

    private static GameSessionDefinition CreateDefinition(
        (string Key, string Color) playerInfo,
        (string Key, string Color) opponentInfo)
    {
        GameSessionParticipant player = new GameSessionParticipant(
            playerInfo.Key,
            playerInfo.Key,
            playerInfo.Color);
        GameSessionParticipant opponent = new GameSessionParticipant(
            opponentInfo.Key,
            opponentInfo.Key,
            opponentInfo.Color);
        return new GameSessionDefinition
        {
            GameId = SharedGameId,
            CaptureGoal = 1,
            GameTimeSeconds = 600,
            TurnTimeSeconds = 30,
            Player = player,
            Opponent = opponent
        };
    }
}
