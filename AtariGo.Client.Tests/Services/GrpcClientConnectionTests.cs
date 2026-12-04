using AtariGo.Client.Services.Leaderboard;
using AtariGo.Client.Services.Transport;

namespace AtariGo.Client.Tests.Services
{
    [TestClass]
    [TestCategory("Unit")]
    public sealed class GrpcClientConnectionTests
    {
        private const int LeaderboardLimit = 10;

        [TestMethod]
        public void Shared_RepeatedAccess_KeepsSecondConnection()
        {
            GrpcClientConnection firstConnection = GrpcClientConnection.Shared;
            GrpcClientConnection secondConnection = GrpcClientConnection.Shared;
            Assert.AreSame(firstConnection, secondConnection);
        }


        [TestMethod]
        public void Shared_RepeatedAccess_KeepsSecondConnectionCallInvoker2()
        {
            GrpcClientConnection firstConnection = GrpcClientConnection.Shared;
            GrpcClientConnection secondConnection = GrpcClientConnection.Shared;
            Assert.AreSame(firstConnection.CallInvoker, secondConnection.CallInvoker);
        }


        [TestMethod]
        public void Constructor_InsecureAddress_ThrowsArgumentException()
        {
            var insecureAddress = new Uri("http://localhost:7061");
            Action createConnection = () => new GrpcClientConnection(insecureAddress);
            Assert.ThrowsExactly<ArgumentException>(createConnection);
        }


        [TestMethod]
        public void Constructor_RelativeAddress_ThrowsArgumentException()
        {
            var relativeAddress = new Uri(string.Empty, UriKind.Relative);
            Action createConnection = () => new GrpcClientConnection(relativeAddress);
            Assert.ThrowsExactly<ArgumentException>(createConnection);
        }


        [TestMethod]
        public async Task Dispose_RepeatedCalls_RejectsFurtherRpcCallsAsync()
        {
            var connection = new GrpcClientConnection(new Uri("https://localhost:7061"));
            var leaderboard = new GrpcLeaderboardClient(connection.CallInvoker);
            connection.Dispose();
            connection.Dispose();
            await Assert.ThrowsExactlyAsync<ObjectDisposedException>(
                () => leaderboard.GetTopPlayersAsync(LeaderboardLimit));
        }
    }
}