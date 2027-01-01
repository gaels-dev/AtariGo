using AtariGo.Contracts.Validation;
using AtariGo.Server.Infrastructure.Security;

namespace AtariGo.Server.Tests.Infrastructure.Security;

[TestClass]
[TestCategory("Unit")]
public sealed class AuthenticationCodeProtectorTests
{
    private const int TestKeyLength = 64;
    private const string LegacyHash =
        "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782";

    [TestMethod]
    public void CreateCode_NewCode_UsesRequiredLength()
    {
        string code = AuthenticationCodeProtector.CreateCode();

        Assert.AreEqual(VerificationCodeRules.Length, code.Length);
    }

    [TestMethod]
    public void CreateCode_NewCode_ContainsOnlyAsciiDigits()
    {
        string code = AuthenticationCodeProtector.CreateCode();

        Assert.IsTrue(code.All(char.IsAsciiDigit));
    }

    [TestMethod]
    public void Matches_IssuedCode_AcceptsMatchingScope()
    {
        AuthenticationCodeProtector protector = CreateProtector();
        var scope = new AuthenticationCodeScope(1, "TwoFactor", "attempt");
        string hash = protector.Protect(scope, "000001");

        bool matches = protector.Matches(scope, "000001", hash);

        Assert.IsTrue(matches);
    }

    [TestMethod]
    public void Protect_RecoveryScope_PreservesStoredFormat()
    {
        AuthenticationCodeProtector protector = CreateProtector();
        var scope = new AuthenticationCodeScope(1, "PasswordReset");

        string hash = protector.Protect(scope, "012345");

        Assert.AreEqual(LegacyHash, hash);
    }

    [TestMethod]
    [DataRow(2, "TwoFactor", "first-attempt")]
    [DataRow(1, "PasswordReset", "first-attempt")]
    [DataRow(1, "TwoFactor", "second-attempt")]
    [DataRow(1, "TwoFactor", "")]
    public void Matches_DifferentScope_RejectsCode(int userId, string purpose, string binding)
    {
        AuthenticationCodeProtector protector = CreateProtector();
        var original = new AuthenticationCodeScope(1, "TwoFactor", "first-attempt");
        string hash = protector.Protect(original, "012345");
        var other = new AuthenticationCodeScope(userId, purpose, binding);

        bool matches = protector.Matches(other, "012345", hash);

        Assert.IsFalse(matches);
    }

    [TestMethod]
    public void Protect_SeparatorsInScope_PreservesDistinctContexts()
    {
        AuthenticationCodeProtector protector = CreateProtector();
        var first = new AuthenticationCodeScope(1, "TwoFactor", "x:y");
        var second = new AuthenticationCodeScope(1, "TwoFactor:x", "y");

        string firstHash = protector.Protect(first, "012345");
        string secondHash = protector.Protect(second, "012345");

        Assert.AreNotEqual(firstHash, secondHash);
    }

    [TestMethod]
    [DataRow("12345")]
    [DataRow("0123456")]
    [DataRow("１２３４５６")]
    [DataRow("123abc")]
    [DataRow("000000")]
    public void Matches_InvalidOrIncorrectCode_RejectsCode(string code)
    {
        AuthenticationCodeProtector protector = CreateProtector();
        var scope = new AuthenticationCodeScope(1, "PasswordReset");

        bool matches = protector.Matches(scope, code, LegacyHash);

        Assert.IsFalse(matches);
    }

    [TestMethod]
    [DataRow("", false)]
    [DataRow("1234567890123456789012345678901", false)]
    [DataRow("12345678901234567890123456789012", true)]
    [DataRow("ññññññññññññññññ", true)]
    public void IsConfigured_KeyLength_UsesUtf8ByteRequirement(string key, bool expected)
    {
        var protector = new AuthenticationCodeProtector(key);

        bool configured = protector.IsConfigured;

        Assert.AreEqual(expected, configured);
    }

    private static AuthenticationCodeProtector CreateProtector()
    {
        return new AuthenticationCodeProtector(new string('K', TestKeyLength));
    }
}
