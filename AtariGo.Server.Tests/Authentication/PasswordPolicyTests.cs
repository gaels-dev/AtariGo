using Microsoft.AspNetCore.Identity;
using AtariGo.Contracts.Validation;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.Authentication;
[TestClass]
[TestCategory("Unit")]
public sealed class PasswordPolicyTests
{
    [TestMethod]
    [DataRow("MatchesValid")]
    [DataRow("MatchesPasswordPolicyHasValidUnicodePassword")]
    public void IsValid_UnpairedSurrogate_MatchesExpectedValues(string observationName)
    {
        var observations = new Dictionary<string, List<(bool Value0, bool Value1, string Value2)>>
        {
            ["MatchesValid"] = new List<(bool Value0, bool Value1, string Value2)>(),
            ["MatchesPasswordPolicyHasValidUnicodePassword"] = new List<(bool Value0, bool Value1, string Value2)>(
                )
        };
        for (int code = char.MinValue; code <= char.MaxValue; code++)
        {
            string password = "Aaaaaaa" + (char)code;
            bool valid = PasswordPolicy.IsValid(password);
            observations["MatchesValid"].Add(
                (!char.IsSurrogate((char)code), valid, $"U+{code:X4}"));
            observations["MatchesPasswordPolicyHasValidUnicodePassword"].Add(
                (valid, PasswordPolicy.HasValidUnicode(password), $"U+{code:X4}"));
        }

        List<bool> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<bool> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        List<string> assertionMessage = observations[observationName].Select(
            value => value.Value2).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    [DataRow(0xD800, 0xD800, "RejectsValid")]
    [DataRow(0xDC00, 0xDC00, "RejectsValid")]
    [DataRow(0xDC00, 0xD800, "RejectsValid")]
    [DataRow(0xDBFF, 0x0061, "RejectsValid")]
    [DataRow(0x0061, 0xDFFF, "RejectsValid")]
    [DataRow(0xD800, 0xD800, "RejectsPasswordPolicyHasValidUnicodePassword")]
    [DataRow(0xDC00, 0xDC00, "RejectsPasswordPolicyHasValidUnicodePassword")]
    [DataRow(0xDC00, 0xD800, "RejectsPasswordPolicyHasValidUnicodePassword")]
    [DataRow(0xDBFF, 0x0061, "RejectsPasswordPolicyHasValidUnicodePassword")]
    [DataRow(0x0061, 0xDFFF, "RejectsPasswordPolicyHasValidUnicodePassword")]
    public void IsValid_BrokenSurrogatePair_RejectsExpectedConditions(
        int first,
        int second,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        string brokenPair = new string (new[] { (char)first, (char)second });
        string password = "Aa" + brokenPair + "\U0001F512" + "aa";
        bool valid = PasswordPolicy.IsValid(password);
        observations["RejectsValid"] = valid;
        observations["RejectsPasswordPolicyHasValidUnicodePassword"] = PasswordPolicy.HasValidUnicode(
            password);
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    [DataRow(null, false)]
    [DataRow("", true)]
    [DataRow("x", true)]
    [DataRow(" café\U0001F512 ", true)]
    public void HasValidUnicode_WellFormedText_DoesNotApplyCreationPolicy(
        string? password,
        bool expected)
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
        string password = "A" + new string ('x', length - 1);
        bool valid = PasswordPolicy.IsValid(password);
        Assert.AreEqual(expected, valid);
    }


    [TestMethod]
    [DataRow(" ÁéñPassword9 ")]
    [DataRow(" Cafe\u0301Password9 ")]
    [DataRow(" Strong\U0001F5129 ")]
    [DataRow(" Strong\U00010000\U0010FFFF9 ")]
    [DataRow(" Strong\uFFFD9 ")]
    public void IsValid_ValidUnicode_AcceptsValid(string password)
    {
        var hasher = new PasswordHasher<User>();
        var user = new User();
        bool valid = PasswordPolicy.IsValid(password);
        string hash = hasher.HashPassword(user, password);
        Assert.IsTrue(valid);
        _ = hasher.VerifyHashedPassword(user, hash, password);
        _ = hasher.VerifyHashedPassword(user, hash, password.Trim());
    }


    [TestMethod]
    [DataRow(" ÁéñPassword9 ", "MatchesVerifyHashedPasswordUserHashPassword")]
    [DataRow(" Cafe\u0301Password9 ", "MatchesVerifyHashedPasswordUserHashPassword")]
    [DataRow(" Strong\U0001F5129 ", "MatchesVerifyHashedPasswordUserHashPassword")]
    [DataRow(" Strong\U00010000\U0010FFFF9 ", "MatchesVerifyHashedPasswordUserHashPassword")]
    [DataRow(" Strong\uFFFD9 ", "MatchesVerifyHashedPasswordUserHashPassword")]
    [DataRow(" ÁéñPassword9 ", "MatchesUserHashPasswordTrim")]
    [DataRow(" Cafe\u0301Password9 ", "MatchesUserHashPasswordTrim")]
    [DataRow(" Strong\U0001F5129 ", "MatchesUserHashPasswordTrim")]
    [DataRow(" Strong\U00010000\U0010FFFF9 ", "MatchesUserHashPasswordTrim")]
    [DataRow(" Strong\uFFFD9 ", "MatchesUserHashPasswordTrim")]
    public void IsValid_ValidUnicode_MatchesExpectedValues(string password, string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        var hasher = new PasswordHasher<User>();
        var user = new User();
        bool valid = PasswordPolicy.IsValid(password);
        string hash = hasher.HashPassword(user, password);
        observations["MatchesVerifyHashedPasswordUserHashPassword"] = (
            (object? )(PasswordVerificationResult.Success),
            (object? )(hasher.VerifyHashedPassword(user, hash, password)));
        observations["MatchesUserHashPasswordTrim"] = (
            (object? )(PasswordVerificationResult.Failed),
            (object? )(hasher.VerifyHashedPassword(user, hash, password.Trim())));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(61, true)]
    [DataRow(62, false)]
    public void IsValid_EmojiAtLengthBoundary_MatchesValid(int padding, bool expected)
    {
        string password = "A" + new string ('x', padding) + "\U0001F512";
        bool valid = PasswordPolicy.IsValid(password);
        bool truncated = PasswordPolicy.IsValid(password[..^1]);
        Assert.AreEqual(expected, valid);
    }


    [TestMethod]
    [DataRow(61, true)]
    [DataRow(62, false)]
    public void IsValid_EmojiAtLengthBoundary_RejectsTruncated(int padding, bool expected)
    {
        string password = "A" + new string ('x', padding) + "\U0001F512";
        bool valid = PasswordPolicy.IsValid(password);
        bool truncated = PasswordPolicy.IsValid(password[..^1]);
        Assert.IsFalse(truncated);
    }
}