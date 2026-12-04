using Microsoft.Extensions.Options;
using AtariGo.Server.Application.Authentication;
using AtariGo.Server.Application.PasswordRecovery;

namespace AtariGo.Server.Tests.Authentication;
[TestClass]
[TestCategory("Unit")]
public sealed class AuthenticationRequestLimiterTests
{
    [TestMethod]
    [DataRow("AcceptsFirstLogin")]
    [DataRow("AcceptsFirstRecovery")]
    [DataRow("AcceptsSecondRecovery")]
    [DataRow("AcceptsOtherLogin")]
    public void TryAcquire_ExhaustedLoginQuota_AcceptsExpectedConditions(string observationName)
    {
        using var limiter = new AuthenticationRequestLimiter(
            Options.Create(new LoginVerificationOptions { IpRequestsPerHour = 1 }),
            Options.Create(new PasswordRecoveryOptions { IpRequestsPerHour = 2 }));
        bool firstLogin = limiter.TryAcquireLogin("first");
        bool secondLogin = limiter.TryAcquireLogin("first");
        bool firstRecovery = limiter.TryAcquireRecovery("first");
        bool secondRecovery = limiter.TryAcquireRecovery("first");
        bool thirdRecovery = limiter.TryAcquireRecovery("first");
        bool otherLogin = limiter.TryAcquireLogin("second");
        bool? actualObservation = observationName switch
        {
            "AcceptsFirstLogin" => firstLogin,
            "AcceptsFirstRecovery" => firstRecovery,
            "AcceptsSecondRecovery" => secondRecovery,
            "AcceptsOtherLogin" => otherLogin,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("RejectsSecondLogin")]
    [DataRow("RejectsThirdRecovery")]
    public void TryAcquire_ExhaustedLoginQuota_RejectsExpectedConditions(string observationName)
    {
        using var limiter = new AuthenticationRequestLimiter(
            Options.Create(new LoginVerificationOptions { IpRequestsPerHour = 1 }),
            Options.Create(new PasswordRecoveryOptions { IpRequestsPerHour = 2 }));
        bool firstLogin = limiter.TryAcquireLogin("first");
        bool secondLogin = limiter.TryAcquireLogin("first");
        bool firstRecovery = limiter.TryAcquireRecovery("first");
        bool secondRecovery = limiter.TryAcquireRecovery("first");
        bool thirdRecovery = limiter.TryAcquireRecovery("first");
        bool otherLogin = limiter.TryAcquireLogin("second");
        bool? actualObservation = observationName switch
        {
            "RejectsSecondLogin" => secondLogin,
            "RejectsThirdRecovery" => thirdRecovery,
            _ => throw new ArgumentOutOfRangeException(nameof(observationName))};
        Assert.IsFalse(actualObservation);
    }
}