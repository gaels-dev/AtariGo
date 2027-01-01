using Microsoft.Extensions.Options;

using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;

namespace AtariGo.Server.Tests.Features.Authentication.Application.PasswordRecovery;

[TestClass]
[TestCategory("Unit")]
public sealed class RecoveryCodeProtectorTests
{
    private const int TestKeyLength = 64;
    private const string PreviousHash =
        "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782";

    [TestMethod]
    public void Matches_PreviouslyIssuedCode_AcceptsCode()
    {
        RecoveryCodeProtector protector = CreateProtector();

        bool matches = protector.Matches(1, "012345", PreviousHash);

        Assert.IsTrue(matches);
    }

    [TestMethod]
    public void Protect_PreviouslyIssuedCode_PreservesStoredFormat()
    {
        RecoveryCodeProtector protector = CreateProtector();

        string protectedCode = protector.Protect(1, "012345");

        Assert.AreEqual(PreviousHash, protectedCode);
    }

    [TestMethod]
    [DataRow(1, "654321")]
    [DataRow(2, "012345")]
    public void Matches_DifferentCodeOrAccount_RejectsCode(int userId, string code)
    {
        RecoveryCodeProtector protector = CreateProtector();

        bool matches = protector.Matches(userId, code, PreviousHash);

        Assert.IsFalse(matches);
    }

    private static RecoveryCodeProtector CreateProtector()
    {
        return new RecoveryCodeProtector(Options.Create(new PasswordRecoveryOptions
        {
            HmacKey = new string('K', TestKeyLength)
        }));
    }
}
