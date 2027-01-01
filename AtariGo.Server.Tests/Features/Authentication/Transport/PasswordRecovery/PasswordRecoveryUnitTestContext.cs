using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;
using AtariGo.Server.Features.Authentication.Transport;

namespace AtariGo.Server.Tests.Features.Authentication.Transport.PasswordRecovery;

internal sealed class PasswordRecoveryUnitTestContext : IDisposable
{
    private const int DefaultRequestLimit = 100;
    private readonly AuthenticationRequestLimiter _limiter;

    public PasswordRecoveryUnitTestContext(int requestLimit = DefaultRequestLimit)
    {
        var options = Options.Create(new PasswordRecoveryOptions
        {
            IpRequestsPerHour = requestLimit
        });
        _limiter = new AuthenticationRequestLimiter(Options.Create(new LoginVerificationOptions()),
            options);
        Service = new PasswordRecoveryGrpcService(Recovery, _limiter, options,
            NullLogger<PasswordRecoveryGrpcService>.Instance);
    }

    public PasswordRecoveryServiceStub Recovery { get; } = new PasswordRecoveryServiceStub();

    public PasswordRecoveryGrpcService Service { get; }

    public void Dispose()
    {
        _limiter.Dispose();
    }
}
