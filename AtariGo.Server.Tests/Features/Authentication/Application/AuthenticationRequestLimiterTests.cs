using Microsoft.Extensions.Options;

using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;

namespace AtariGo.Server.Tests.Features.Authentication.Application;

[TestClass]
[TestCategory("Unit")]
public sealed class AuthenticationRequestLimiterTests
{
    private const int LoginRequestLimit = 1;
    private const int RecoveryRequestLimit = 2;

    [TestMethod]
    public void TryAcquireLogin_ExhaustedQuota_RejectsRequest()
    {
        using AuthenticationRequestLimiter limiter = CreateLimiter();
        limiter.TryAcquireLogin("first");

        bool allowed = limiter.TryAcquireLogin("first");

        Assert.IsFalse(allowed);
    }

    [TestMethod]
    public void TryAcquireLogin_AnotherAddress_HasIndependentQuota()
    {
        using AuthenticationRequestLimiter limiter = CreateLimiter();
        limiter.TryAcquireLogin("first");

        bool allowed = limiter.TryAcquireLogin("second");

        Assert.IsTrue(allowed);
    }

    [TestMethod]
    public void TryAcquireRecovery_ExhaustedQuota_RejectsRequest()
    {
        using AuthenticationRequestLimiter limiter = CreateLimiter();
        for (int request = 0; request < RecoveryRequestLimit; request++)
        {
            limiter.TryAcquireRecovery("first");
        }

        bool allowed = limiter.TryAcquireRecovery("first");

        Assert.IsFalse(allowed);
    }

    [TestMethod]
    public void TryAcquireRecovery_ExhaustedLoginQuota_HasIndependentQuota()
    {
        using AuthenticationRequestLimiter limiter = CreateLimiter();
        limiter.TryAcquireLogin("first");

        bool allowed = limiter.TryAcquireRecovery("first");

        Assert.IsTrue(allowed);
    }

    private static AuthenticationRequestLimiter CreateLimiter()
    {
        return new AuthenticationRequestLimiter(Options.Create(new LoginVerificationOptions
        {
            IpRequestsPerHour = LoginRequestLimit
        }), Options.Create(new PasswordRecoveryOptions
        {
            IpRequestsPerHour = RecoveryRequestLimit
        }));
    }
}
