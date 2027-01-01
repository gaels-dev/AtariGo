using AtariGo.Contracts.Validation;

namespace AtariGo.Server.Tests.Features.Authentication.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class PasswordPolicyTests
{
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("        ")]
    [DataRow("lowercase9")]
    public void IsValid_MissingPasswordOrUppercase_RejectsPassword(string? password)
    {
        bool valid = PasswordPolicy.IsValid(password);

        Assert.IsFalse(valid);
    }

    [TestMethod]
    [DataRow(PasswordPolicy.MinimumPasswordLength - 1, false)]
    [DataRow(PasswordPolicy.MinimumPasswordLength, true)]
    [DataRow(PasswordPolicy.MaximumPasswordLength, true)]
    [DataRow(PasswordPolicy.MaximumPasswordLength + 1, false)]
    public void IsValid_PasswordLength_EnforcesBoundaries(int length, bool expected)
    {
        string password = "A" + new string('x', length - 1);

        bool valid = PasswordPolicy.IsValid(password);

        Assert.AreEqual(expected, valid);
    }

    [TestMethod]
    [DataRow(" ÁéñPassword9 ")]
    [DataRow(" Strong\U0001F5129 ")]
    public void IsValid_ValidUnicode_AcceptsPassword(string password)
    {
        bool valid = PasswordPolicy.IsValid(password);

        Assert.IsTrue(valid);
    }

    [TestMethod]
    [DataRow(0xD800)]
    [DataRow(0xDC00)]
    public void IsValid_UnpairedSurrogate_RejectsPassword(int codeUnit)
    {
        string password = "Aaaaaaa" + (char)codeUnit;

        bool valid = PasswordPolicy.IsValid(password);

        Assert.IsFalse(valid);
    }

    [TestMethod]
    [DataRow(null, false)]
    [DataRow("", true)]
    [DataRow(" café\U0001F512 ", true)]
    public void HasValidUnicode_Text_ReturnsExpectedResult(string? password, bool expected)
    {
        bool valid = PasswordPolicy.HasValidUnicode(password);

        Assert.AreEqual(expected, valid);
    }
}
