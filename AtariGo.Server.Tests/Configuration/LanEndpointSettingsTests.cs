using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using AtariGo.Server.Configuration;

namespace AtariGo.Server.Tests.Configuration;
[TestClass]
[TestCategory("Unit")]
public sealed class LanEndpointSettingsTests
{
    [TestMethod]
    public void Configure_LanDisabled_DoesNotRequireCertificate()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?> {
                [LanEndpointSettings.EnabledKey] = "false",
                [LanEndpointSettings.CertificateThumbprintKey] = null });
        X509Certificate2? certificate = LanEndpointSettings.Configure(builder);
        Assert.IsNull(certificate);
    }


    [TestMethod]
    public void Configure_LanEnabledWithoutCertificate_ThrowsExactlyConfigure()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?> {
                [LanEndpointSettings.EnabledKey] = "true",
                [LanEndpointSettings.CertificateThumbprintKey] = null,
                ["Kestrel:Endpoints:Grpc:Url"] = "https://localhost:7061" });
        Action configure = () => LanEndpointSettings.Configure(builder);
        InvalidOperationException failure = Assert.ThrowsExactly<InvalidOperationException>(
            configure);
    }


    [TestMethod]
    public void Configure_LanEnabledWithoutCertificate_ContainsFailureMessage()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?> {
                [LanEndpointSettings.EnabledKey] = "true",
                [LanEndpointSettings.CertificateThumbprintKey] = null,
                ["Kestrel:Endpoints:Grpc:Url"] = "https://localhost:7061" });
        Action configure = () => LanEndpointSettings.Configure(builder);
        InvalidOperationException failure = ExceptionRecorder.Record<InvalidOperationException>(
            configure);
        StringAssert.Contains(failure.Message, "New-LanCertificate.ps1");
    }


    [TestMethod]
    [DataRow("7061")]
    [DataRow("0")]
    [DataRow("65536")]
    public void GetPort_InvalidOrConflictingPort_RejectsConfiguration(string value)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> {
                [LanEndpointSettings.PortKey] = value,
                ["Kestrel:Endpoints:Grpc:Url"] = "https://localhost:7061" }).Build();
        Action validate = () => LanEndpointSettings.GetPort(configuration);
        Assert.ThrowsExactly<InvalidOperationException>(validate);
    }


    [TestMethod]
    public void GetPort_NoOverride_UsesSeparateLanPort()
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> {
                ["Kestrel:Endpoints:Grpc:Url"] = "https://localhost:7061" }).Build();
        int port = LanEndpointSettings.GetPort(configuration);
        Assert.AreEqual(7062, port);
    }
}