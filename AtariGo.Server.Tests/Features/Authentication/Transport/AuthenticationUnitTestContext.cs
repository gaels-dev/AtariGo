using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;
using AtariGo.Server.Features.Authentication.Transport;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

internal sealed class AuthenticationUnitTestContext : IDisposable
{
    private const int DefaultRequestLimit = 100;
    private readonly AuthenticationRequestLimiter _limiter;

    public AuthenticationUnitTestContext(int requestLimit = DefaultRequestLimit)
    {
        _limiter = new AuthenticationRequestLimiter(
            Options.Create(new LoginVerificationOptions { IpRequestsPerHour = requestLimit }),
            Options.Create(new PasswordRecoveryOptions { IpRequestsPerHour = requestLimit }));
        Service = new AuthenticationGrpcService(Authentication, _limiter,
            NullLogger<AuthenticationGrpcService>.Instance);
    }

    public AuthenticationServiceStub Authentication { get; } = new AuthenticationServiceStub();

    public AuthenticationTestCallContext Call { get; } = new AuthenticationTestCallContext();

    public AuthenticationGrpcService Service { get; }

    public void Dispose()
    {
        _limiter.Dispose();
    }
}
