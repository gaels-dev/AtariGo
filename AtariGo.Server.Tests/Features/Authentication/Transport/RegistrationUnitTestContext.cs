using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;
using AtariGo.Server.Features.Authentication.Transport;
using AtariGo.Server.Infrastructure.Email;
using AtariGo.Server.Infrastructure.Security;
using AtariGo.Server.Tests.Features.Authentication.Transport.PasswordRecovery;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

internal sealed class RegistrationUnitTestContext : IDisposable
{
    private const int TestKeyLength = 64;
    private const int DefaultRequestLimit = 100;
    private readonly PendingRegistrationStore _pending;
    private readonly AuthenticationRequestLimiter _limiter;

    public RegistrationUnitTestContext(int requestLimit = DefaultRequestLimit)
    {
        _pending = new PendingRegistrationStore(Clock);
        _limiter = new AuthenticationRequestLimiter(Options.Create(new LoginVerificationOptions
        {
            IpRequestsPerHour = requestLimit
        }), Options.Create(new PasswordRecoveryOptions()));
        var codes = new RegistrationCodeService(new EmailDeliveryService(Email),
            new AuthenticationCodeProtector(new string('K', TestKeyLength)), Clock);
        var verification = new RegistrationVerificationService(Accounts, _pending, codes,
            new SessionTokenProvider(), Clock);
        Service = new RegistrationGrpcService(verification, _limiter,
            NullLogger<RegistrationGrpcService>.Instance);
    }

    public ManualTimeProvider Clock { get; } = new ManualTimeProvider();

    public RecordingEmailSender Email { get; } = new RecordingEmailSender();

    public RegistrationServiceStub Accounts { get; } = new RegistrationServiceStub();

    public RegistrationGrpcService Service { get; }

    public void Dispose()
    {
        _pending.Dispose();
        _limiter.Dispose();
    }
}
