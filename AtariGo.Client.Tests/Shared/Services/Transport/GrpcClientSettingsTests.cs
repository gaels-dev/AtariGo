using AtariGo.Client.Shared.Services.Transport;

namespace AtariGo.Client.Tests.Shared.Services.Transport;

[TestClass]
[TestCategory("Unit")]
public sealed class GrpcClientSettingsTests
{
    private const string DefaultServerAddress = "https://localhost:7061";

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void ParseServerAddress_MissingConfiguration_UsesLocalHttps(string? address)
    {
        Uri expectedAddress = new Uri(DefaultServerAddress);

        Uri actualAddress = GrpcClientSettings.ParseServerAddress(address);

        Assert.AreEqual(expectedAddress, actualAddress);
    }

    [TestMethod]
    [DataRow("https://192.168.100.24:7061")]
    [DataRow("https://atarigo.example")]
    [DataRow("https://[::1]:7061/")]
    [DataRow("  https://server-name:7443  ")]
    public void ParseServerAddress_ValidHttpsOrigin_ReturnsConfiguredAddress(string address)
    {
        Uri expectedAddress = new Uri(address.Trim());

        Uri actualAddress = GrpcClientSettings.ParseServerAddress(address);

        Assert.AreEqual(expectedAddress, actualAddress);
    }

    [TestMethod]
    [DataRow("http://localhost:7061")]
    [DataRow("ftp://server-name")]
    [DataRow("server-name:7061")]
    [DataRow("not a server address")]
    [DataRow("https://0.0.0.0:7061")]
    [DataRow("https://[::]:7061")]
    [DataRow("https://server-name:0")]
    [DataRow("https://server-name:65536")]
    [DataRow("https://user:password@server-name:7061")]
    [DataRow("https://server-name:7061/api")]
    [DataRow("https://server-name:7061/?token=secret")]
    [DataRow("https://server-name:7061/#fragment")]
    public void ParseServerAddress_InvalidOrigin_ThrowsArgumentException(string address)
    {
        Action parseAddress = () => GrpcClientSettings.ParseServerAddress(address);

        Assert.ThrowsExactly<ArgumentException>(parseAddress);
    }

    [TestMethod]
    [DataRow("http://localhost:7061")]
    [DataRow("ftp://server-name")]
    [DataRow("server-name:7061")]
    [DataRow("not a server address")]
    [DataRow("https://0.0.0.0:7061")]
    [DataRow("https://[::]:7061")]
    [DataRow("https://server-name:0")]
    [DataRow("https://server-name:65536")]
    [DataRow("https://user:password@server-name:7061")]
    [DataRow("https://server-name:7061/api")]
    [DataRow("https://server-name:7061/?token=secret")]
    [DataRow("https://server-name:7061/#fragment")]
    public void ParseServerAddress_InvalidOrigin_ReportsConfiguredAddressParameter(string address)
    {
        ArgumentException? exception = CaptureArgumentException(address);

        Assert.AreEqual("configuredAddress", exception?.ParamName);
    }

    private static ArgumentException? CaptureArgumentException(string address)
    {
        try
        {
            GrpcClientSettings.ParseServerAddress(address);
            return null;
        }
        catch (ArgumentException exception)
        {
            return exception;
        }
    }
}