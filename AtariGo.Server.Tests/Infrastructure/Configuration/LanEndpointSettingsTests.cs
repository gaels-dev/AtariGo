using System.Globalization;
using System.Net;
using System.Security.Cryptography.X509Certificates;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;

using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Infrastructure.Configuration;

[TestClass]
[TestCategory("Unit")]
public sealed class LanEndpointSettingsTests
{
    private const int LocalGrpcPort = 7061;
    private const int DefaultLanPort = 7062;

    [TestMethod]
    public void Configure_LanDisabled_DoesNotRequireCertificate()
    {
        WebApplicationBuilder builder = CreateBuilder(false);

        X509Certificate2? certificate = LanEndpointSettings.Configure(builder);

        Assert.IsNull(certificate);
    }

    [TestMethod]
    public void Configure_MissingCertificate_IdentifiesSetupScript()
    {
        WebApplicationBuilder builder = CreateBuilder(true);

        InvalidOperationException? failure =
            TestExceptionCapture.Capture<InvalidOperationException>(() =>
                LanEndpointSettings.Configure(builder));

        Assert.Contains("New-LanCertificate.ps1", failure?.Message ?? string.Empty);
    }

    [TestMethod]
    [DataRow(LocalGrpcPort)]
    [DataRow(IPEndPoint.MinPort)]
    [DataRow(IPEndPoint.MaxPort + 1)]
    public void GetPort_InvalidOrConflictingPort_RejectsConfiguration(int port)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                [LanEndpointSettings.PortKey] = port.ToString(CultureInfo.InvariantCulture),
                ["Kestrel:Endpoints:Grpc:Url"] = $"https://localhost:{LocalGrpcPort}"
            }).Build();

        Assert.ThrowsExactly<InvalidOperationException>(() =>
            LanEndpointSettings.GetPort(configuration));
    }

    [TestMethod]
    public void GetPort_NoOverride_UsesDefaultLanPort()
    {
        WebApplicationBuilder builder = CreateBuilder(false);

        int port = LanEndpointSettings.GetPort(builder.Configuration);

        Assert.AreEqual(DefaultLanPort, port);
    }

    private static WebApplicationBuilder CreateBuilder(bool enabled)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [LanEndpointSettings.EnabledKey] = enabled.ToString(),
            [LanEndpointSettings.CertificateThumbprintKey] = null,
            ["Kestrel:Endpoints:Grpc:Url"] = $"https://localhost:{LocalGrpcPort}"
        });
        return builder;
    }
}
