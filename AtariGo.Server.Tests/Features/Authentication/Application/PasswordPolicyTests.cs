using Microsoft.AspNetCore.Identity;

using AtariGo.Contracts.Validation;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Features.Authentication.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class PasswordPolicyTests
{
    [TestMethod]
    public void IsValid_UnpairedSurrogate_RejectsEverySurrogateCodeUnit()
    {
        for (int code = char.MinValue; code <= char.MaxValue; code++)
        {
            string password = "Aaaaaaa" + (char)code;

            bool valid = PasswordPolicy.IsValid(password);

            Assert.AreEqual(!char.IsSurrogate((char)code), valid, $"U+{code:X4}");
            Assert.AreEqual(valid, PasswordPolicy.HasValidUnicode(password), $"U+{code:X4}");
        }
    }

    [TestMethod]
    [DataRow(0xD800, 0xD800)]
    [DataRow(0xDC00, 0xDC00)]
    [DataRow(0xDC00, 0xD800)]
    [DataRow(0xDBFF, 0x0061)]
    [DataRow(0x0061, 0xDFFF)]
    public void IsValid_BrokenSurrogatePair_RejectsPassword(int first, int second)
    {
        string brokenPair = new string(new[] { (char)first, (char)second });
        string password = "Aa" + brokenPair + "\U0001F512" + "aa";

        bool valid = PasswordPolicy.IsValid(password);

        Assert.IsFalse(valid);
        Assert.IsFalse(PasswordPolicy.HasValidUnicode(password));
    }

    [TestMethod]
    [DataRow(null, false)]
    [DataRow("", true)]
    [DataRow("x", true)]
    [DataRow(" café\U0001F512 ", true)]
    public void HasValidUnicode_WellFormedText_DoesNotApplyCreationPolicy(
        string? password, bool expected)
    {
        bool valid = PasswordPolicy.HasValidUnicode(password);

        Assert.AreEqual(expected, valid);
    }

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
    [DataRow(7, false)]
    [DataRow(8, true)]
    [DataRow(64, true)]
    [DataRow(65, false)]
    public void IsValid_PasswordLength_PreservesBoundaries(int length, bool expected)
    {
        string password = "A" + new string('x', length - 1);

        bool valid = PasswordPolicy.IsValid(password);

        Assert.AreEqual(expected, valid);
    }

    [TestMethod]
    [DataRow(" ÁéñPassword9 ")]
    [DataRow(" Cafe\u0301Password9 ")]
    [DataRow(" Strong\U0001F5129 ")]
    [DataRow(" Strong\U00010000\U0010FFFF9 ")]
    [DataRow(" Strong\uFFFD9 ")]
    public void IsValid_ValidUnicode_PreservesExactPasswordWhenHashing(string password)
    {
        var hasher = new PasswordHasher<User>();
        var user = new User();

        bool valid = PasswordPolicy.IsValid(password);
        string hash = hasher.HashPassword(user, password);

        Assert.IsTrue(valid);
        Assert.AreEqual(PasswordVerificationResult.Success,
            hasher.VerifyHashedPassword(user, hash, password));
        Assert.AreEqual(PasswordVerificationResult.Failed,
            hasher.VerifyHashedPassword(user, hash, password.Trim()));
    }

    [TestMethod]
    [DataRow(61, true)]
    [DataRow(62, false)]
    public void IsValid_EmojiAtLengthBoundary_PreservesUtf16Limit(int padding, bool expected)
    {
        string password = "A" + new string('x', padding) + "\U0001F512";

        bool valid = PasswordPolicy.IsValid(password);
        bool truncated = PasswordPolicy.IsValid(password[..^1]);

        Assert.AreEqual(expected, valid);
        Assert.IsFalse(truncated);
    }
}
