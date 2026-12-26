using AtariGo.Contracts.Validation;

namespace AtariGo.Server.Tests.Features.Profiles.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class UserNameRulesTests
{
    [TestMethod]
    [DataRow("PlayerOne", true)]
    [DataRow("  PlayerOne  ", true)]
    [DataRow("", false)]
    [DataRow("Guest", false)]
    [DataRow("gúest", false)]
    [DataRow("GÜEST", false)]
    [DataRow("Ｇｕｅｓｔ", false)]
    [DataRow("Gueſt", false)]
    [DataRow("guest-Player", false)]
    [DataRow("Muñoz_1", true)]
    [DataRow("Guest1", true)]
    [DataRow("Guest_Player", true)]
    [DataRow("123456789012345", true)]
    [DataRow("1234567890123456", false)]
    public void IsValid_RegistrationOrProfileName_ReturnsExpectedValidity(
        string userName, bool expected)
    {
        // Arrange: inputs are supplied by DataRow.
        // Act
        bool valid = UserNameRules.IsValid(userName);

        // Assert
        Assert.AreEqual(expected, valid);
    }

    [TestMethod]
    [DataRow("gúest")]
    [DataRow("GÜEST")]
    [DataRow("Ｇｕｅｓｔ")]
    [DataRow("Gueſt")]
    [DataRow("Gu\u0065\u0301st")]
    [DataRow("GÜEST-Player")]
    public void IsReserved_EquivalentGuestName_RejectsName(string userName)
    {
        // Arrange: input is supplied by DataRow.
        // Act
        bool reserved = UserNameRules.IsReserved(userName);

        // Assert
        Assert.IsTrue(reserved);
    }
}
