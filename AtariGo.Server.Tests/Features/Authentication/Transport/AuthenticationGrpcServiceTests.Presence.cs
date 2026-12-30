using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Tests.Features.Authentication.Transport.PasswordRecovery;

namespace AtariGo.Server.Tests.Features.Authentication.Transport;

public sealed partial class AuthenticationGrpcServiceTests
{

    [TestMethod]
    public async Task Connect_ActiveSession_ReceivesFriendPresenceSnapshotAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection =
            await ConnectAsync(
            host,
            "Owner");

        Assert.IsNotNull(connection.ResponseStream.Current.FriendPresenceSnapshot);
    }

    [TestMethod]
    public async Task Disconnect_CompletedRequestStream_ClosesResponseStreamAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> connection =
            await ConnectAsync(
            host,
            "Owner");
        await connection.RequestStream.CompleteAsync();
        bool received = await connection.ResponseStream.MoveNext(CancellationToken.None);

        Assert.IsFalse(received);
    }
}
