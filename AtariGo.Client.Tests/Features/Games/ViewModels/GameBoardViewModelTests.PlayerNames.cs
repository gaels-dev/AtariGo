using System.Globalization;

using AtariGo.Client.Features.Games.Models;
using AtariGo.Client.Features.Games.ViewModels;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Games.ViewModels;

public sealed partial class GameBoardViewModelTests
{
    [TestMethod]
    [DataRow("es", "Guest-Alex (tú)", "Guest-aLEX (rival)")]
    [DataRow("en", "Guest-Alex (you)", "Guest-aLEX (opponent)")]
    [DataRow("de", "Guest-Alex (du)", "Guest-aLEX (Gegner)")]
    public void OpenPublicGame_MatchingGuestNames_LabelsBothPlayersInCurrentLanguage(
        string culture, string expectedPlayer, string expectedOpponent)
    {
        // Arrange
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            var session = new StubChatSession();
            using GameBoardViewModel model = CreateChatModel(session, true);
            var game = new PublicGameStarted
            {
                GameId = 1, StoneColor = "White", CaptureGoal = 1, OpponentName = "Guest-aLEX"
            };

            // Act
            model.OpenPublicGame(new PublicMatchNavigationContext(game, true, "Guest-Alex"));

            // Assert
            Assert.IsTrue(model.HasMatchingGuestNames);
            Assert.AreEqual(expectedPlayer, model.MyPlayerName);
            Assert.AreEqual(expectedOpponent, model.OpponentName);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [TestMethod]
    [DataRow("Guest-Alex")]
    [DataRow("Guest-ALEX")]
    public void ApplySnapshot_MatchingGuests_AddsLabelsOnlyOnBoard(
        string opponentName)
    {
        // Arrange
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session, true);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.PlayerName = "Guest-Alex";
        snapshot.OpponentName = opponentName;
        var own = new GameChatMessage
        {
            SenderName = snapshot.PlayerName, IsSender = true, Text = "A"
        };
        var other = new GameChatMessage
        {
            SenderName = opponentName, IsSender = false, Text = "B"
        };
        snapshot.ChatHistory.Add(other);
        snapshot.ChatHistory.Add(own);

        // Act
        PublishChatEvent(session, new GameSessionServerEvent { Snapshot = snapshot });
        PublishChatEvent(session, new GameSessionServerEvent { ChatMessage = own });
        PublishChatEvent(session, new GameSessionServerEvent { ChatMessage = other });

        // Assert
        Assert.AreNotEqual(snapshot.PlayerName, model.MyPlayerName);
        Assert.AreNotEqual(opponentName, model.OpponentName);
        Assert.AreNotEqual(model.MyPlayerName, model.OpponentName);
        CollectionAssert.AreEqual(new[]
        {
            opponentName, snapshot.PlayerName, snapshot.PlayerName, opponentName
        }, model.ChatMessages.Select(message => message.Sender).ToArray());
        Assert.IsFalse(model.IsChatEnabled);
    }

    [TestMethod]
    [DataRow(true, "Guest-Alex", "Guest-Alex2")]
    [DataRow(true, "Guest-Alex", "Alex")]
    [DataRow(false, "Alex", "alex")]
    [DataRow(false, "Guest-Alex", "Guest-Alex")]
    public void ApplySnapshot_OtherPlayers_PreservesBoardAndChatNames(
        bool isGuest, string playerName, string opponentName)
    {
        // Arrange
        var session = new StubChatSession();
        using GameBoardViewModel model = CreateChatModel(session, isGuest);
        GameSessionSnapshot snapshot = Snapshot(2);
        snapshot.PlayerName = playerName;
        snapshot.OpponentName = opponentName;
        snapshot.ChatHistory.Add(new GameChatMessage
        {
            SenderName = opponentName, Text = "Hello"
        });

        // Act
        PublishChatEvent(session, new GameSessionServerEvent { Snapshot = snapshot });

        // Assert
        Assert.IsFalse(model.HasMatchingGuestNames);
        Assert.AreEqual(playerName, model.MyPlayerName);
        Assert.AreEqual(opponentName, model.OpponentName);
        Assert.AreEqual(opponentName, model.ChatMessages.Single().Sender);
        Assert.AreEqual(!isGuest, model.IsChatEnabled);
    }
}
