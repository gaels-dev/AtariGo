using System.Net;
using System.Net.Sockets;

using AtariGo.Client.Features.Sessions.Services;
using AtariGo.Client.Shared.Services.Transport;

namespace AtariGo.Client.Tests.Integration;

[TestClass]
[TestCategory("Integration")]
public sealed class GrpcTransportTests
{
    private const int DynamicPort = 0;
    private const int TestCompletionSeconds = 5;
    private const string TestSessionToken = "test-token";

    [TestMethod]
    public async Task RunRealtimeAsync_CancellingOwner_StopsLongLivedStreamAsync()
    {
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        TcpListener listener = new TcpListener(IPAddress.Loopback, DynamicPort);
        listener.Start();
        try
        {
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            using GrpcClientConnection connection = new GrpcClientConnection(
                new Uri($"https://127.0.0.1:{port}"));
            GrpcSessionClient session = new GrpcSessionClient(
                TestSessionToken,
                connection.CallInvoker);
            SessionRealtimeCallbacks callbacks = new SessionRealtimeCallbacks(
                _ => { },
                _ => { },
                _ => { });
            Task streamTask = session.RunRealtimeAsync(
                callbacks,
                cancellation.Token);
            Task<TcpClient> acceptTask = listener.AcceptTcpClientAsync();

            using TcpClient acceptedClient = await acceptTask.WaitAsync(
                TimeSpan.FromSeconds(TestCompletionSeconds));

            cancellation.Cancel();
            await streamTask.WaitAsync(
                TimeSpan.FromSeconds(TestCompletionSeconds));

            Assert.IsTrue(streamTask.IsCompletedSuccessfully);
        }
        finally
        {
            listener.Stop();
        }
    }
}