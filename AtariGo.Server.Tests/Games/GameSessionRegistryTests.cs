using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Games.Sessions;

namespace AtariGo.Server.Tests.Games;
[TestClass]
[TestCategory("Unit")]
public sealed class GameSessionRegistryTests
{
    private const long SharedGameId = 42;

    [TestMethod]
    [DataRow(false, "RejectsRevokedIsCompleted")]
    [DataRow(true, "RejectsRevokedIsCompleted")]
    [DataRow(false, "RejectsRegistryIsCurrentPlayer")]
    [DataRow(true, "RejectsRegistryIsCurrentPlayer")]
    [DataRow(false, "RejectsOpponentIsRevoked")]
    [DataRow(true, "RejectsOpponentIsRevoked")]
    public async Task DisconnectPlayerAsync_InProgressOperation_RejectsExpectedConditionsAsync(
        bool guest,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        using var operations = new GameOperationGate();
        var registry = new GameSessionRegistry(TimeProvider.System, operations);
        Guid guestId = Guid.NewGuid();
        string key = guest ? GameSessionRules.CreateGuestKey(
            guestId) : GameSessionRules.CreateUserKey(1);
        using GameSessionConnection player = registry.Connect(
            CreateDefinition((key, "Black"), ("user:2", "White")));
        using GameSessionConnection opponent = registry.Connect(
            CreateDefinition(("user:2", "White"), (key, "Black")));
        Task revoked;
        using (await operations.EnterAsync(SharedGameId, CancellationToken.None))
        {
            revoked = guest ? registry.DisconnectGuestAsync(
                guestId) : registry.DisconnectUserAsync(1);
            observations["RejectsRevokedIsCompleted"] = revoked.IsCompleted;
        }

        await revoked.WaitAsync(TimeSpan.FromSeconds(5));
        observations["RejectsRegistryIsCurrentPlayer"] = registry.IsCurrent(player);
        _ = registry.IsCurrent(opponent);
        observations["RejectsOpponentIsRevoked"] = opponent.IsRevoked;
        _ = registry.PublishChatMessage(player, "Rejected message");
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    [DataRow(false, "AcceptsPlayerIsRevoked")]
    [DataRow(true, "AcceptsPlayerIsRevoked")]
    [DataRow(false, "AcceptsPlayerRevocationTokenIsCancellationRequested")]
    [DataRow(true, "AcceptsPlayerRevocationTokenIsCancellationRequested")]
    [DataRow(false, "AcceptsRegistryIsCurrentOpponent")]
    [DataRow(true, "AcceptsRegistryIsCurrentOpponent")]
    public async Task DisconnectPlayerAsync_InProgressOperation_AcceptsExpectedConditionsAsync(
        bool guest,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        using var operations = new GameOperationGate();
        var registry = new GameSessionRegistry(TimeProvider.System, operations);
        Guid guestId = Guid.NewGuid();
        string key = guest ? GameSessionRules.CreateGuestKey(
            guestId) : GameSessionRules.CreateUserKey(1);
        using GameSessionConnection player = registry.Connect(
            CreateDefinition((key, "Black"), ("user:2", "White")));
        using GameSessionConnection opponent = registry.Connect(
            CreateDefinition(("user:2", "White"), (key, "Black")));
        Task revoked;
        using (await operations.EnterAsync(SharedGameId, CancellationToken.None))
        {
            revoked = guest ? registry.DisconnectGuestAsync(
                guestId) : registry.DisconnectUserAsync(1);
        }

        await revoked.WaitAsync(TimeSpan.FromSeconds(5));
        observations["AcceptsPlayerIsRevoked"] = player.IsRevoked;
        observations["AcceptsPlayerRevocationTokenIsCancellationRequested"] = player.RevocationToken.IsCancellationRequested;
        _ = registry.IsCurrent(player);
        observations["AcceptsRegistryIsCurrentOpponent"] = registry.IsCurrent(opponent);
        _ = registry.PublishChatMessage(player, "Rejected message");
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task
        DisconnectPlayerAsync_InProgressOperation_MatchesPublishChatMessagePlayerRejectedMessageAsync(
        bool guest)
    {
        using var operations = new GameOperationGate();
        var registry = new GameSessionRegistry(TimeProvider.System, operations);
        Guid guestId = Guid.NewGuid();
        string key = guest ? GameSessionRules.CreateGuestKey(
            guestId) : GameSessionRules.CreateUserKey(1);
        using GameSessionConnection player = registry.Connect(
            CreateDefinition((key, "Black"), ("user:2", "White")));
        using GameSessionConnection opponent = registry.Connect(
            CreateDefinition(("user:2", "White"), (key, "Black")));
        Task revoked;
        using (await operations.EnterAsync(SharedGameId, CancellationToken.None))
        {
            revoked = guest ? registry.DisconnectGuestAsync(
                guestId) : registry.DisconnectUserAsync(1);
        }

        await revoked.WaitAsync(TimeSpan.FromSeconds(5));
        _ = registry.IsCurrent(player);
        _ = registry.IsCurrent(opponent);
        Assert.AreEqual(
            ChatMessageSubmissionResult.NotConnected,
            registry.PublishChatMessage(player, "Rejected message"));
    }


    [TestMethod]
    [DataRow("MatchesInitialBlackSnapshotGameId")]
    [DataRow("MatchesUpdatedBlackSnapshotPlayerStoneColor")]
    [DataRow("MatchesInitialWhiteSnapshotPlayerStoneColor")]
    [DataRow("MatchesInitialWhiteSnapshotCellsCount")]
    public async Task Connect_TwoPlayers_MatchesExpectedValuesAsync(string observationName)
    {
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionDefinition blackPlayerDefinition = CreateDefinition(
            ("user:1", "Black"),
            ("user:2", "White"));
        GameSessionConnection blackConnection = registry.Connect(blackPlayerDefinition);
        GameSessionSnapshot initialBlackSnapshot = await ReadSnapshotAsync(blackConnection);
        GameSessionConnection whiteConnection = registry.Connect(
            CreateDefinition(("user:2", "White"), ("user:1", "Black")));
        GameSessionSnapshot updatedBlackSnapshot = await ReadSnapshotAsync(blackConnection);
        GameSessionSnapshot initialWhiteSnapshot = await ReadSnapshotAsync(whiteConnection);
        (object? expectedObservation, object? actualObservation) = observationName switch
        {
            "MatchesInitialBlackSnapshotGameId" => (
                (object? )(SharedGameId),
                (object? )(initialBlackSnapshot.GameId)),
            "MatchesUpdatedBlackSnapshotPlayerStoneColor" => (
                (object? )("Black"),
                (object? )(updatedBlackSnapshot.Player.StoneColor)),
            "MatchesInitialWhiteSnapshotPlayerStoneColor" => (
                (object? )("White"),
                (object? )(initialWhiteSnapshot.Player.StoneColor)),
            "MatchesInitialWhiteSnapshotCellsCount" => (
                (object? )(GameSessionRules.BoardSize * GameSessionRules.BoardSize),
                (object? )(initialWhiteSnapshot.Cells.Count)),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task Connect_TwoPlayers_RejectsInitialBlackSnapshotOpponentConnectedAsync()
    {
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionDefinition blackPlayerDefinition = CreateDefinition(
            ("user:1", "Black"),
            ("user:2", "White"));
        GameSessionConnection blackConnection = registry.Connect(blackPlayerDefinition);
        GameSessionSnapshot initialBlackSnapshot = await ReadSnapshotAsync(blackConnection);
        GameSessionConnection whiteConnection = registry.Connect(
            CreateDefinition(("user:2", "White"), ("user:1", "Black")));
        GameSessionSnapshot updatedBlackSnapshot = await ReadSnapshotAsync(blackConnection);
        GameSessionSnapshot initialWhiteSnapshot = await ReadSnapshotAsync(whiteConnection);
        Assert.IsFalse(initialBlackSnapshot.OpponentConnected);
    }


    [TestMethod]
    [DataRow("AcceptsUpdatedBlackSnapshotOpponentConnected")]
    [DataRow("AcceptsInitialWhiteSnapshotOpponentConnected")]
    public async Task Connect_TwoPlayers_AcceptsExpectedConditionsAsync(string observationName)
    {
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionDefinition blackPlayerDefinition = CreateDefinition(
            ("user:1", "Black"),
            ("user:2", "White"));
        GameSessionConnection blackConnection = registry.Connect(blackPlayerDefinition);
        GameSessionSnapshot initialBlackSnapshot = await ReadSnapshotAsync(blackConnection);
        GameSessionConnection whiteConnection = registry.Connect(
            CreateDefinition(("user:2", "White"), ("user:1", "Black")));
        GameSessionSnapshot updatedBlackSnapshot = await ReadSnapshotAsync(blackConnection);
        GameSessionSnapshot initialWhiteSnapshot = await ReadSnapshotAsync(whiteConnection);
        bool? actualObservation = observationName switch
        {
            "AcceptsUpdatedBlackSnapshotOpponentConnected" => updatedBlackSnapshot.OpponentConnected,
            "AcceptsInitialWhiteSnapshotOpponentConnected" => initialWhiteSnapshot.OpponentConnected,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task Disconnect_Player_RejectsDisconnectedSnapshotOpponentConnectedAsync()
    {
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionConnection hostConnection = registry.Connect(
            CreateDefinition(("user:1", "Black"), ("user:2", "White")));
        GameSessionConnection opponentConnection = registry.Connect(
            CreateDefinition(("user:2", "White"), ("user:1", "Black")));
        await ReadSnapshotAsync(hostConnection);
        await ReadSnapshotAsync(hostConnection);
        await ReadSnapshotAsync(opponentConnection);
        registry.Disconnect(opponentConnection);
        GameSessionSnapshot disconnectedSnapshot = await ReadSnapshotAsync(hostConnection);
        Assert.IsFalse(disconnectedSnapshot.OpponentConnected);
        registry.Disconnect(hostConnection);
    }


    [TestMethod]
    public async Task Disconnect_Player_AcceptsDisconnectedSnapshotOpponentDisconnectedAsync()
    {
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionConnection hostConnection = registry.Connect(
            CreateDefinition(("user:1", "Black"), ("user:2", "White")));
        GameSessionConnection opponentConnection = registry.Connect(
            CreateDefinition(("user:2", "White"), ("user:1", "Black")));
        await ReadSnapshotAsync(hostConnection);
        await ReadSnapshotAsync(hostConnection);
        await ReadSnapshotAsync(opponentConnection);
        registry.Disconnect(opponentConnection);
        GameSessionSnapshot disconnectedSnapshot = await ReadSnapshotAsync(hostConnection);
        Assert.IsTrue(disconnectedSnapshot.OpponentDisconnected);
        registry.Disconnect(hostConnection);
    }


    [TestMethod]
    public async Task Reconnect_SamePlayer_AcceptsReplacementSnapshotOpponentConnectedAsync()
    {
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionDefinition definition = CreateDefinition(
            ("user:1", "Black"),
            ("user:2", "White"));
        GameSessionConnection originalConnection = registry.Connect(definition);
        await ReadSnapshotAsync(originalConnection);
        GameSessionConnection replacementConnection = registry.Connect(definition);
        await ReadSnapshotAsync(replacementConnection);
        registry.Disconnect(originalConnection);
        GameSessionConnection opponentConnection = registry.Connect(
            CreateDefinition(("user:2", "White"), ("user:1", "Black")));
        GameSessionSnapshot replacementSnapshot = await ReadSnapshotAsync(replacementConnection);
        Assert.IsTrue(replacementSnapshot.OpponentConnected);
        _ = await originalConnection.Events.WaitToReadAsync();
        registry.Disconnect(opponentConnection);
        registry.Disconnect(replacementConnection);
    }


    [TestMethod]
    public async Task Reconnect_SamePlayer_RejectsOriginalConnectionEventsWaitToReadAsyncAsync()
    {
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionDefinition definition = CreateDefinition(
            ("user:1", "Black"),
            ("user:2", "White"));
        GameSessionConnection originalConnection = registry.Connect(definition);
        await ReadSnapshotAsync(originalConnection);
        GameSessionConnection replacementConnection = registry.Connect(definition);
        await ReadSnapshotAsync(replacementConnection);
        registry.Disconnect(originalConnection);
        GameSessionConnection opponentConnection = registry.Connect(
            CreateDefinition(("user:2", "White"), ("user:1", "Black")));
        GameSessionSnapshot replacementSnapshot = await ReadSnapshotAsync(replacementConnection);
        Assert.IsFalse(await originalConnection.Events.WaitToReadAsync());
        registry.Disconnect(opponentConnection);
        registry.Disconnect(replacementConnection);
    }


    [TestMethod]
    [DataRow("MatchesResult")]
    [DataRow("MatchesSenderDeliveryRecipientPlayerKey")]
    [DataRow("MatchesOpponentDeliveryRecipientPlayerKey")]
    [DataRow("MatchesSenderDeliveryChatMessageSenderPlayerKey")]
    [DataRow("MatchesOpponentDeliveryChatMessageSenderPlayerKey")]
    [DataRow("MatchesSenderDeliveryChatMessageText")]
    [DataRow("MatchesRestoredSnapshotChatHistoryCount")]
    [DataRow("MatchesRestoredSnapshotChatHistoryText")]
    public async Task PublishChatMessage_ConnectedPlayers_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionConnection blackConnection = registry.Connect(
            CreateDefinition(("user:1", "Black"), ("user:2", "White")));
        GameSessionConnection whiteConnection = registry.Connect(
            CreateDefinition(("user:2", "White"), ("user:1", "Black")));
        await ReadSnapshotAsync(blackConnection);
        await ReadSnapshotAsync(blackConnection);
        await ReadSnapshotAsync(whiteConnection);
        ChatMessageSubmissionResult result = registry.PublishChatMessage(
            blackConnection,
            "  Hello, opponent!  ");
        GameSessionDelivery senderDelivery = await blackConnection.Events.ReadAsync();
        GameSessionDelivery opponentDelivery = await whiteConnection.Events.ReadAsync();
        observations["MatchesResult"] = (
            (object? )(ChatMessageSubmissionResult.Accepted),
            (object? )(result));
        observations["MatchesSenderDeliveryRecipientPlayerKey"] = (
            (object? )("user:1"),
            (object? )(senderDelivery.RecipientPlayerKey));
        observations["MatchesOpponentDeliveryRecipientPlayerKey"] = (
            (object? )("user:2"),
            (object? )(opponentDelivery.RecipientPlayerKey));
        observations["MatchesSenderDeliveryChatMessageSenderPlayerKey"] = (
            (object? )("user:1"),
            (object? )(senderDelivery.ChatMessage?.SenderPlayerKey));
        observations["MatchesOpponentDeliveryChatMessageSenderPlayerKey"] = (
            (object? )("user:1"),
            (object? )(opponentDelivery.ChatMessage?.SenderPlayerKey));
        observations["MatchesSenderDeliveryChatMessageText"] = (
            (object? )("Hello, opponent!"),
            (object? )(senderDelivery.ChatMessage?.Text));
        GameSessionConnection reconnectedBlack = registry.Connect(
            CreateDefinition(("user:1", "Black"), ("user:2", "White")));
        GameSessionSnapshot restoredSnapshot = await ReadSnapshotAsync(reconnectedBlack);
        observations["MatchesRestoredSnapshotChatHistoryCount"] = (
            (object? )(1),
            (object? )(restoredSnapshot.ChatHistory.Count));
        observations["MatchesRestoredSnapshotChatHistoryText"] = (
            (object? )("Hello, opponent!"),
            (object? )(restoredSnapshot.ChatHistory[0].Text));
        registry.Disconnect(blackConnection);
        registry.Disconnect(whiteConnection);
        registry.Disconnect(reconnectedBlack);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesEmptyResult")]
    [DataRow("MatchesEmptyRejectionRejectionReason")]
    [DataRow("MatchesLongResult")]
    [DataRow("MatchesLengthRejectionRejectionReason")]
    public async Task PublishChatMessage_InvalidText_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        using var operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        GameSessionConnection connection = registry.Connect(
            CreateDefinition(("user:1", "Black"), ("user:2", "White")));
        await ReadSnapshotAsync(connection);
        string longMessage = new string ('x', GameSessionRules.MaximumChatMessageLength + 1);
        ChatMessageSubmissionResult emptyResult = registry.PublishChatMessage(connection, "   ");
        GameSessionDelivery emptyRejection = await connection.Events.ReadAsync();
        ChatMessageSubmissionResult longResult = registry.PublishChatMessage(
            connection,
            longMessage);
        GameSessionDelivery lengthRejection = await connection.Events.ReadAsync();
        observations["MatchesEmptyResult"] = (
            (object? )(ChatMessageSubmissionResult.Empty),
            (object? )(emptyResult));
        observations["MatchesEmptyRejectionRejectionReason"] = (
            (object? )(global::AtariGo.Server.Application.Games.Sessions.ChatMessageRejectionReason? )(ChatMessageRejectionReason.Empty),
            (object? )(emptyRejection.RejectionReason));
        observations["MatchesLongResult"] = (
            (object? )(ChatMessageSubmissionResult.TooLong),
            (object? )(longResult));
        observations["MatchesLengthRejectionRejectionReason"] = (
            (object? )(global::AtariGo.Server.Application.Games.Sessions.ChatMessageRejectionReason? )(ChatMessageRejectionReason.TooLong),
            (object? )(lengthRejection.RejectionReason));
        registry.Disconnect(connection);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static async Task<GameSessionSnapshot> ReadSnapshotAsync(
        GameSessionConnection connection)
    {
        GameSessionDelivery delivery = await connection.Events.ReadAsync();
        return delivery.Snapshot ?? throw new InvalidOperationException(
            "A game snapshot was expected.");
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