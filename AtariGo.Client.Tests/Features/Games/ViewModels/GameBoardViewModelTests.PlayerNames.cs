using System.Globalization;

using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.ViewModels;

public sealed partial class GameBoardViewModelTests
{
    private const long GuestGameId = 1;
    private const int GuestCaptureGoal = 1;
    private const long GuestSnapshotVersion = 2;
    private const string GuestStoneColor = "White";
    private const string GuestPlayerName = "Guest-Alex";
    private const string GuestMixedCaseOpponent = "Guest-aLEX";
    private const string OwnChatText = "A";
    private const string OpponentChatText = "B";
    private const string OtherPlayerChatText = "Hello";

    [TestMethod]
    [DataRow("es")]
    [DataRow("en")]
    [DataRow("de")]
    public void OpenPublicGame_MatchingGuestNames_SetsMatchingFlag(string culture)
    {
        (bool hasMatchingNames, _, _) = RunOpenMatchingGuestGame(culture);

        Assert.IsTrue(hasMatchingNames);
    }

    [TestMethod]
    [DataRow("es", "Guest-Alex (tú)")]
    [DataRow("en", "Guest-Alex (you)")]
    [DataRow("de", "Guest-Alex (du)")]
    public void OpenPublicGame_MatchingGuestNames_LabelsPlayerInCurrentLanguage(
        string culture,
        string expectedPlayer)
    {
        (_, string actualPlayer, _) = RunOpenMatchingGuestGame(culture);

        Assert.AreEqual(expectedPlayer, actualPlayer);
    }

    [TestMethod]
    [DataRow("es", "Guest-aLEX (rival)")]
    [DataRow("en", "Guest-aLEX (opponent)")]
    [DataRow("de", "Guest-aLEX (Gegner)")]
    public void OpenPublicGame_MatchingGuestNames_LabelsOpponentInCurrentLanguage(
        string culture,
        string expectedOpponent)
    {
        (_, _, string actualOpponent) = RunOpenMatchingGuestGame(culture);

        Assert.AreEqual(expectedOpponent, actualOpponent);
    }

    [TestMethod]
    [DataRow("Guest-Alex")]
    [DataRow("Guest-ALEX")]
    public void ApplySnapshot_MatchingGuests_ChangesPlayerLabelOnBoard(string opponentName)
    {
        MatchingGuestSnapshotResult result = RunMatchingGuestSnapshot(opponentName);

        Assert.AreNotEqual(GuestPlayerName, result.PlayerName);
    }

    [TestMethod]
    [DataRow("Guest-Alex")]
    [DataRow("Guest-ALEX")]
    public void ApplySnapshot_MatchingGuests_ChangesOpponentLabelOnBoard(string opponentName)
    {
        MatchingGuestSnapshotResult result = RunMatchingGuestSnapshot(opponentName);

        Assert.AreNotEqual(opponentName, result.OpponentName);
    }

    [TestMethod]
    [DataRow("Guest-Alex")]
    [DataRow("Guest-ALEX")]
    public void ApplySnapshot_MatchingGuests_DifferentiatesBoardNames(string opponentName)
    {
        MatchingGuestSnapshotResult result = RunMatchingGuestSnapshot(opponentName);

        Assert.AreNotEqual(result.PlayerName, result.OpponentName);
    }

    [TestMethod]
    [DataRow("Guest-Alex")]
    [DataRow("Guest-ALEX")]
    public void ApplySnapshot_MatchingGuests_PreservesOriginalNamesInChat(string opponentName)
    {
        MatchingGuestSnapshotResult result = RunMatchingGuestSnapshot(opponentName);
        string[] expectedSenders =
        {
            opponentName,
            GuestPlayerName,
            GuestPlayerName,
            opponentName
        };

        CollectionAssert.AreEqual(expectedSenders, result.ChatSenders);
    }

    [TestMethod]
    [DataRow("Guest-Alex")]
    [DataRow("Guest-ALEX")]
    public void ApplySnapshot_MatchingGuests_KeepsChatDisabled(string opponentName)
    {
        MatchingGuestSnapshotResult result = RunMatchingGuestSnapshot(opponentName);

        Assert.IsFalse(result.IsChatEnabled);
    }

    [TestMethod]
    [DataRow(true, "Guest-Alex", "Guest-Alex2")]
    [DataRow(true, "Guest-Alex", "Alex")]
    [DataRow(false, "Alex", "alex")]
    [DataRow(false, "Guest-Alex", "Guest-Alex")]
    public void ApplySnapshot_OtherPlayers_ClearsMatchingGuestFlag(
        bool isGuest,
        string playerName,
        string opponentName)
    {
        OtherPlayersSnapshotResult result = RunOtherPlayersSnapshot(
            isGuest,
            playerName,
            opponentName);

        Assert.IsFalse(result.HasMatchingGuestNames);
    }

    [TestMethod]
    [DataRow(true, "Guest-Alex", "Guest-Alex2")]
    [DataRow(true, "Guest-Alex", "Alex")]
    [DataRow(false, "Alex", "alex")]
    [DataRow(false, "Guest-Alex", "Guest-Alex")]
    public void ApplySnapshot_OtherPlayers_PreservesPlayerName(
        bool isGuest,
        string playerName,
        string opponentName)
    {
        OtherPlayersSnapshotResult result = RunOtherPlayersSnapshot(
            isGuest,
            playerName,
            opponentName);

        Assert.AreEqual(playerName, result.PlayerName);
    }

    [TestMethod]
    [DataRow(true, "Guest-Alex", "Guest-Alex2")]
    [DataRow(true, "Guest-Alex", "Alex")]
    [DataRow(false, "Alex", "alex")]
    [DataRow(false, "Guest-Alex", "Guest-Alex")]
    public void ApplySnapshot_OtherPlayers_PreservesOpponentName(
        bool isGuest,
        string playerName,
        string opponentName)
    {
        OtherPlayersSnapshotResult result = RunOtherPlayersSnapshot(
            isGuest,
            playerName,
            opponentName);

        Assert.AreEqual(opponentName, result.OpponentName);
    }

    [TestMethod]
    [DataRow(true, "Guest-Alex", "Guest-Alex2")]
    [DataRow(true, "Guest-Alex", "Alex")]
    [DataRow(false, "Alex", "alex")]
    [DataRow(false, "Guest-Alex", "Guest-Alex")]
    public void ApplySnapshot_OtherPlayers_PreservesChatSenderName(
        bool isGuest,
        string playerName,
        string opponentName)
    {
        OtherPlayersSnapshotResult result = RunOtherPlayersSnapshot(
            isGuest,
            playerName,
            opponentName);

        Assert.AreEqual(opponentName, result.ChatSender);
    }

    [TestMethod]
    [DataRow(true, "Guest-Alex", "Guest-Alex2")]
    [DataRow(true, "Guest-Alex", "Alex")]
    [DataRow(false, "Alex", "alex")]
    [DataRow(false, "Guest-Alex", "Guest-Alex")]
    public void ApplySnapshot_OtherPlayers_SetsChatAvailabilityFromGuestStatus(
        bool isGuest,
        string playerName,
        string opponentName)
    {
        OtherPlayersSnapshotResult result = RunOtherPlayersSnapshot(
            isGuest,
            playerName,
            opponentName);

        Assert.AreEqual(!isGuest, result.IsChatEnabled);
    }

    private static (bool HasMatchingNames, string PlayerName, string OpponentName)
        RunOpenMatchingGuestGame(string culture)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            StubChatSession session = new StubChatSession();
            using GameBoardViewModel model = CreateChatModel(session, true);
            PublicGameStarted game = new PublicGameStarted
            {
                GameId = GuestGameId,
                StoneColor = GuestStoneColor,
                CaptureGoal = GuestCaptureGoal,
                OpponentName = GuestMixedCaseOpponent
            };

            model.OpenPublicGame(new PublicMatchNavigationContext(game, true, GuestPlayerName));

            return (model.HasMatchingGuestNames, model.MyPlayerName, model.OpponentName);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    private static MatchingGuestSnapshotResult RunMatchingGuestSnapshot(string opponentName)
    {
        StubChatSession session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session, true);
        GameSessionSnapshot snapshot = Snapshot(GuestSnapshotVersion);
        snapshot.PlayerName = GuestPlayerName;
        snapshot.OpponentName = opponentName;
        GameChatMessage own = new GameChatMessage
        {
            SenderName = snapshot.PlayerName,
            IsSender = true,
            Text = OwnChatText
        };
        GameChatMessage other = new GameChatMessage
        {
            SenderName = opponentName,
            IsSender = false,
            Text = OpponentChatText
        };
        snapshot.ChatHistory.Add(other);
        snapshot.ChatHistory.Add(own);

        PublishChatEvent(session, new GameSessionServerEvent { Snapshot = snapshot });
        PublishChatEvent(session, new GameSessionServerEvent { ChatMessage = own });
        PublishChatEvent(session, new GameSessionServerEvent { ChatMessage = other });

        string[] senders = model.ChatMessages.Select(message => message.Sender).ToArray();
        return new MatchingGuestSnapshotResult(
            model.MyPlayerName,
            model.OpponentName,
            senders,
            model.IsChatEnabled);
    }

    private static OtherPlayersSnapshotResult RunOtherPlayersSnapshot(
        bool isGuest,
        string playerName,
        string opponentName)
    {
        StubChatSession session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session, isGuest);
        GameSessionSnapshot snapshot = Snapshot(GuestSnapshotVersion);
        snapshot.PlayerName = playerName;
        snapshot.OpponentName = opponentName;
        snapshot.ChatHistory.Add(new GameChatMessage
        {
            SenderName = opponentName,
            Text = OtherPlayerChatText
        });

        PublishChatEvent(session, new GameSessionServerEvent { Snapshot = snapshot });

        return new OtherPlayersSnapshotResult(
            model.HasMatchingGuestNames,
            model.MyPlayerName,
            model.OpponentName,
            model.ChatMessages.Single().Sender,
            model.IsChatEnabled);
    }

    private sealed record MatchingGuestSnapshotResult(
        string PlayerName,
        string OpponentName,
        string[] ChatSenders,
        bool IsChatEnabled);

    private sealed record OtherPlayersSnapshotResult(
        bool HasMatchingGuestNames,
        string PlayerName,
        string OpponentName,
        string ChatSender,
        bool IsChatEnabled);
}