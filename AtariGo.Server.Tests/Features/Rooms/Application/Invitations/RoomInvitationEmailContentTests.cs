using AtariGo.Server.Infrastructure.Email;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Application.Invitations;

namespace AtariGo.Server.Tests.Features.Rooms.Application.Invitations;

[TestClass]
[TestCategory("Unit")]
public sealed class RoomInvitationEmailContentTests
{
    [TestMethod]
    [DataRow("es-MX", "Código de sala")]
    [DataRow("de-DE", "Raumcode")]
    [DataRow("fr-FR", "Room code")]
    [DataRow("not a culture", "Room code")]
    public void CreateMessage_SupportedOrUnknownCulture_FormatsLocalizedInvitation(
        string culture, string expected)
    {
        // Arrange
        RoomInvitationEntry invitation = CreateInvitation();

        // Act
        EmailMessage message = RoomInvitationEmailContent.CreateMessage(
            invitation, "friend@example.test", culture);

        // Assert
        StringAssert.Contains(message.Body, expected);
    }

    [TestMethod]
    public void CreateMessage_Invitation_AddressesRecipient()
    {
        // Arrange
        RoomInvitationEntry invitation = CreateInvitation();

        // Act
        EmailMessage message = RoomInvitationEmailContent.CreateMessage(
            invitation, "friend@example.test", "en");

        // Assert
        Assert.AreEqual("friend@example.test", message.Recipient);
    }

    [TestMethod]
    [DataRow("Host")]
    [DataRow("AZ9Q2M")]
    public void CreateMessage_Invitation_ReplacesTemplateValue(string expectedValue)
    {
        // Arrange
        RoomInvitationEntry invitation = CreateInvitation();

        // Act
        EmailMessage message = RoomInvitationEmailContent.CreateMessage(
            invitation, "friend@example.test", "en");

        // Assert
        StringAssert.Contains(message.Body, expectedValue);
    }

    private static RoomInvitationEntry CreateInvitation()
    {
        return new RoomInvitationEntry(1, 42, DateTimeOffset.MaxValue)
        {
            RoomCode = "AZ9Q2M",
            Sender = new LobbyParticipant(1, "Host"),
            Recipient = new LobbyParticipant(2, "Friend")
        };
    }
}
