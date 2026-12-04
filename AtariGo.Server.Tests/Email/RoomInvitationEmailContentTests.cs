using AtariGo.Server.Application.Email;
using AtariGo.Server.Application.RoomInvitations;
using AtariGo.Server.Application.Rooms;

namespace AtariGo.Server.Tests.Email;
[TestClass]
[TestCategory("Unit")]
public sealed class RoomInvitationEmailContentTests
{
    [TestMethod]
    [DataRow("es-MX", "Código de sala")]
    [DataRow("de-DE", "Raumcode")]
    [DataRow("fr-FR", "Room code")]
    [DataRow("not a culture", "Room code")]
    public void CreateMessage_SupportedOrUnknownCulture_MatchesMessageRecipient(
        string culture,
        string expected)
    {
        var invitation = new RoomInvitationEntry(1, 42, DateTimeOffset.MaxValue)
        {
            RoomCode = "AZ9Q2M",
            Sender = new LobbyParticipant(1, "Host"),
            Recipient = new LobbyParticipant(2, "Friend")
        };
        EmailMessage message = RoomInvitationEmailContent.CreateMessage(
            invitation,
            "friend@example.test",
            culture);
        Assert.AreEqual("friend@example.test", message.Recipient);
    }


    [TestMethod]
    [DataRow("es-MX", "Código de sala", "ContainsMessageBody")]
    [DataRow("de-DE", "Raumcode", "ContainsMessageBody")]
    [DataRow("fr-FR", "Room code", "ContainsMessageBody")]
    [DataRow("not a culture", "Room code", "ContainsMessageBody")]
    [DataRow("es-MX", "Código de sala", "ContainsMessageBody2")]
    [DataRow("de-DE", "Raumcode", "ContainsMessageBody2")]
    [DataRow("fr-FR", "Room code", "ContainsMessageBody2")]
    [DataRow("not a culture", "Room code", "ContainsMessageBody2")]
    [DataRow("es-MX", "Código de sala", "ContainsMessageBody3")]
    [DataRow("de-DE", "Raumcode", "ContainsMessageBody3")]
    [DataRow("fr-FR", "Room code", "ContainsMessageBody3")]
    [DataRow("not a culture", "Room code", "ContainsMessageBody3")]
    public void CreateMessage_SupportedOrUnknownCulture_ContainsExpectedValues(
        string culture,
        string expected,
        string observationName)
    {
        var invitation = new RoomInvitationEntry(1, 42, DateTimeOffset.MaxValue)
        {
            RoomCode = "AZ9Q2M",
            Sender = new LobbyParticipant(1, "Host"),
            Recipient = new LobbyParticipant(2, "Friend")
        };
        EmailMessage message = RoomInvitationEmailContent.CreateMessage(
            invitation,
            "friend@example.test",
            culture);
        (string? actualObservation, string? expectedObservation) = observationName switch
        {
            "ContainsMessageBody" => (message.Body, "Host"),
            "ContainsMessageBody2" => (message.Body, "AZ9Q2M"),
            "ContainsMessageBody3" => (message.Body, expected),
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        StringAssert.Contains(actualObservation, expectedObservation);
    }


    [TestMethod]
    [DataRow("es-MX", "Código de sala")]
    [DataRow("de-DE", "Raumcode")]
    [DataRow("fr-FR", "Room code")]
    [DataRow("not a culture", "Room code")]
    public void CreateMessage_SupportedOrUnknownCulture_RejectsMessageBodyContainsStringComparison(
        string culture,
        string expected)
    {
        var invitation = new RoomInvitationEntry(1, 42, DateTimeOffset.MaxValue)
        {
            RoomCode = "AZ9Q2M",
            Sender = new LobbyParticipant(1, "Host"),
            Recipient = new LobbyParticipant(2, "Friend")
        };
        EmailMessage message = RoomInvitationEmailContent.CreateMessage(
            invitation,
            "friend@example.test",
            culture);
        Assert.IsFalse(message.Body.Contains("{0}", StringComparison.Ordinal));
    }
}