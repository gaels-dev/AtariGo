using AtariGo.Server.Infrastructure.Security;
using AtariGo.Contracts.Validation;

namespace AtariGo.Server.Tests.Infrastructure.Security;

[TestClass]
[TestCategory("Unit")]
public sealed class AuthenticationCodeProtectorTests
{
    private const int CodeSampleCount = 64;
    private const int TestKeyLength = 64;
    private const string LegacyHash =
        "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782";

    [TestMethod]
    public void CreateCode_NewCodes_OmitsCodeLengthFromCodes()
    {
        string[] codes = Enumerable.Range(0, CodeSampleCount).Select(
            _ => AuthenticationCodeProtector.CreateCode()).ToArray();

        Assert.DoesNotContain(code => code.Length != VerificationCodeRules.Length, codes);
        AuthenticationCodeProtector protector = new AuthenticationCodeProtector(
            new string ('K', TestKeyLength));
        AuthenticationCodeScope scope = new AuthenticationCodeScope(1, "TwoFactor", "attempt");
        string hash = protector.Protect(scope, "000001");
        protector.Matches(scope, "000001", hash);
        protector.Matches(scope, "00000001", hash);
    }

    [TestMethod]
    public void CreateCode_NewCodes_OmitsCodeCountFromCodes()
    {
        string[] codes = Enumerable.Range(0, CodeSampleCount).Select(
            _ => AuthenticationCodeProtector.CreateCode()).ToArray();

        Assert.DoesNotContain(code => code.Any(digit => !char.IsAsciiDigit(digit)), codes);
        AuthenticationCodeProtector protector = new AuthenticationCodeProtector(
            new string ('K', TestKeyLength));
        AuthenticationCodeScope scope = new AuthenticationCodeScope(1, "TwoFactor", "attempt");
        string hash = protector.Protect(scope, "000001");
        protector.Matches(scope, "000001", hash);
        protector.Matches(scope, "00000001", hash);
    }

    [TestMethod]
    public void CreateCode_NewCodes_ConfirmsMatches()
    {
        string[] codes = Enumerable.Range(0, CodeSampleCount).Select(
            _ => AuthenticationCodeProtector.CreateCode()).ToArray();
        AuthenticationCodeProtector protector = new AuthenticationCodeProtector(
            new string ('K', TestKeyLength));
        AuthenticationCodeScope scope = new AuthenticationCodeScope(1, "TwoFactor", "attempt");
        string hash = protector.Protect(scope, "000001");

        Assert.IsTrue(protector.Matches(scope, "000001", hash));
        protector.Matches(scope, "00000001", hash);
    }

    [TestMethod]
    public void CreateCode_NewCodes_RejectsMatches()
    {
        string[] codes = Enumerable.Range(0, CodeSampleCount).Select(
            _ => AuthenticationCodeProtector.CreateCode()).ToArray();
        AuthenticationCodeProtector protector = new AuthenticationCodeProtector(
            new string ('K', TestKeyLength));
        AuthenticationCodeScope scope = new AuthenticationCodeScope(1, "TwoFactor", "attempt");
        string hash = protector.Protect(scope, "000001");
        protector.Matches(scope, "000001", hash);

        Assert.IsFalse(protector.Matches(scope, "00000001", hash));
    }

    [TestMethod]
    public void Protect_RecoveryScope_PreservesExpectedHash()
    {
        var protector = new AuthenticationCodeProtector(new string ('K', TestKeyLength));
        var scope = new AuthenticationCodeScope(1, "PasswordReset");
        string hash = protector.Protect(scope, "012345");
        bool matches = protector.Matches(scope, "012345", LegacyHash);

        Assert.AreEqual(LegacyHash, hash);
    }

    [TestMethod]
    public void Protect_RecoveryScope_ConfirmsMatches()
    {
        var protector = new AuthenticationCodeProtector(new string ('K', TestKeyLength));
        var scope = new AuthenticationCodeScope(1, "PasswordReset");
        string hash = protector.Protect(scope, "012345");
        bool matches = protector.Matches(scope, "012345", LegacyHash);

        Assert.IsTrue(matches);
    }

    [TestMethod]
    public void Matches_OtherUserPurposeOrBinding_ConfirmsMatches()
    {
        var protector = new AuthenticationCodeProtector(new string ('K', TestKeyLength));
        var scope = new AuthenticationCodeScope(1, "TwoFactor", "first-attempt");
        string hash = protector.Protect(scope, "012345");
        AuthenticationCodeScope[] otherScopes =
        {
            new AuthenticationCodeScope(2, "TwoFactor", "first-attempt"),
            new AuthenticationCodeScope(1, "PasswordReset", "first-attempt"),
            new AuthenticationCodeScope(1, "TwoFactor", "second-attempt"),
            new AuthenticationCodeScope(1, "TwoFactor")
        };
        bool matches = protector.Matches(scope, "012345", hash);

        Assert.IsTrue(matches);
        protector.Matches(new AuthenticationCodeScope(1, "TwoFactor"), "012345", LegacyHash);
    }

    [TestMethod]
    public void Matches_OtherUserPurposeOrBinding_OmitsMatchesFromOtherScopes()
    {
        var protector = new AuthenticationCodeProtector(new string ('K', TestKeyLength));
        var scope = new AuthenticationCodeScope(1, "TwoFactor", "first-attempt");
        string hash = protector.Protect(scope, "012345");
        AuthenticationCodeScope[] otherScopes =
        {
            new AuthenticationCodeScope(2, "TwoFactor", "first-attempt"),
            new AuthenticationCodeScope(1, "PasswordReset", "first-attempt"),
            new AuthenticationCodeScope(1, "TwoFactor", "second-attempt"),
            new AuthenticationCodeScope(1, "TwoFactor")
        };
        bool matches = protector.Matches(scope, "012345", hash);

        Assert.DoesNotContain(other => protector.Matches(other, "012345", hash), otherScopes);
        protector.Matches(new AuthenticationCodeScope(1, "TwoFactor"), "012345", LegacyHash);
    }

    [TestMethod]
    public void Matches_OtherUserPurposeOrBinding_RejectsMatches()
    {
        var protector = new AuthenticationCodeProtector(new string ('K', TestKeyLength));
        var scope = new AuthenticationCodeScope(1, "TwoFactor", "first-attempt");
        string hash = protector.Protect(scope, "012345");
        AuthenticationCodeScope[] otherScopes =
        {
            new AuthenticationCodeScope(2, "TwoFactor", "first-attempt"),
            new AuthenticationCodeScope(1, "PasswordReset", "first-attempt"),
            new AuthenticationCodeScope(1, "TwoFactor", "second-attempt"),
            new AuthenticationCodeScope(1, "TwoFactor")
        };
        bool matches = protector.Matches(scope, "012345", hash);

        Assert.IsFalse(protector.Matches(new AuthenticationCodeScope(1, "TwoFactor"),
            "012345", LegacyHash));
    }

    [TestMethod]
    public void Protect_BindingContainsSeparators_ChangesSecondHash()
    {
        var protector = new AuthenticationCodeProtector(new string ('K', TestKeyLength));
        var first = new AuthenticationCodeScope(1, "TwoFactor", "x:y");
        var second = new AuthenticationCodeScope(1, "TwoFactor:x", "y");
        string firstHash = protector.Protect(first, "012345");
        string secondHash = protector.Protect(second, "012345");

        Assert.AreNotEqual(firstHash, secondHash);
        protector.Matches(second, "012345", firstHash);
    }

    [TestMethod]
    public void Protect_BindingContainsSeparators_RejectsMatches()
    {
        var protector = new AuthenticationCodeProtector(new string ('K', TestKeyLength));
        var first = new AuthenticationCodeScope(1, "TwoFactor", "x:y");
        var second = new AuthenticationCodeScope(1, "TwoFactor:x", "y");
        string firstHash = protector.Protect(first, "012345");
        string secondHash = protector.Protect(second, "012345");

        Assert.IsFalse(protector.Matches(second, "012345", firstHash));
    }

    [TestMethod]
    [DataRow("12345")]
    [DataRow("0123456")]
    [DataRow("01234567")]
    [DataRow("１２３４５６")]
    [DataRow("123abc")]
    [DataRow("000000")]
    public void Matches_InvalidOrIncorrectCode_RejectsCode(string code)
    {
        var protector = new AuthenticationCodeProtector(new string ('K', TestKeyLength));
        var scope = new AuthenticationCodeScope(1, "PasswordReset");
        bool matches = protector.Matches(scope, code, LegacyHash);

        Assert.IsFalse(matches);
    }

    [TestMethod]
    [DataRow("", false)]
    [DataRow("1234567890123456789012345678901", false)]
    [DataRow("12345678901234567890123456789012", true)]
    [DataRow("ññññññññññññññññ", true)]
    public void IsConfigured_KeyLength_UsesExistingUtf8ByteRequirement(string key, bool expected)
    {
        var protector = new AuthenticationCodeProtector(key);
        bool configured = protector.IsConfigured;
        Assert.AreEqual(expected, configured);
    }
}
