using AtariGo.Client.Features.Leaderboard.Services;
using AtariGo.Client.Shared.Services.Transport;

namespace AtariGo.Client.Tests.Shared.Services.Transport;

[TestClass]
[TestCategory("Unit")]
public sealed class GrpcClientConnectionTests
{
    private const int LeaderboardLimit = 10;
    private const string SecureServerAddress = "https://localhost:7061";
    private const string InsecureServerAddress = "http://localhost:7061";

    [TestMethod]
    public void Shared_RepeatedAccess_ReturnsSameConnection()
    {
        GrpcClientConnection firstConnection = GrpcClientConnection.Shared;

        GrpcClientConnection secondConnection = GrpcClientConnection.Shared;

        Assert.AreSame(firstConnection, secondConnection);
    }

    [TestMethod]
    public void Shared_RepeatedAccess_ReturnsSameInvoker()
    {
        GrpcClientConnection firstConnection = GrpcClientConnection.Shared;

        GrpcClientConnection secondConnection = GrpcClientConnection.Shared;

        Assert.AreSame(firstConnection.CallInvoker, secondConnection.CallInvoker);
    }

    [TestMethod]
    public void Constructor_InsecureAddress_ThrowsArgumentException()
    {
        Uri insecureAddress = new Uri(InsecureServerAddress);

        Action createConnection = () => new GrpcClientConnection(insecureAddress);

        Assert.ThrowsExactly<ArgumentException>(createConnection);
    }

    [TestMethod]
    public void Constructor_RelativeAddress_ThrowsArgumentException()
    {
        Uri relativeAddress = new Uri(string.Empty, UriKind.Relative);

        Action createConnection = () => new GrpcClientConnection(relativeAddress);

        Assert.ThrowsExactly<ArgumentException>(createConnection);
    }

    [TestMethod]
    public async Task Dispose_RepeatedCalls_RejectsFurtherRpcCallsAsync()
    {
        GrpcClientConnection connection = new GrpcClientConnection(new Uri(SecureServerAddress));
        GrpcLeaderboardClient leaderboard = new GrpcLeaderboardClient(connection.CallInvoker);

        connection.Dispose();
        connection.Dispose();

        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(
            () => leaderboard.GetTopPlayersAsync(LeaderboardLimit));
    }
}