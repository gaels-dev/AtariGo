using System.Net.Http;

using Grpc.Net.Client;

using AtariGo.Client.Features.Matchmaking.Services;
using AtariGo.Client.Shared.Models;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Matchmaking.Services;

[TestClass]
[TestCategory("Unit")]
public sealed class GrpcMatchmakingClientTests
{
    private const int TestTimeoutSeconds = 8;

    [TestMethod]
    public async Task SearchPublicMatchAsync_NoInitialResponse_ReportsTimeoutAsync()
    {
        // Arrange
        var handler = new UnresponsiveMatchmakingHandler();
        var options = new GrpcChannelOptions
        {
            HttpHandler = handler,
            DisposeHttpClient = true
        };
        using GrpcChannel channel = GrpcChannel.ForAddress("http://localhost", options);
        var client = new GrpcMatchmakingClient(null, null, channel.CreateCallInvoker());
        using CancellationTokenSource testTimeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(TestTimeoutSeconds));
        await using IAsyncEnumerator<MatchmakingEvent> search =
            client.SearchPublicMatchAsync(testTimeout.Token).GetAsyncEnumerator();

        // Act
        Task<bool> initialRead = search.MoveNextAsync().AsTask();

        // Assert
        ClientRequestException exception = await Assert.ThrowsExactlyAsync<ClientRequestException>(
            () => initialRead);
        Assert.AreEqual(ClientFailureReason.Timeout, exception.Reason);
        Assert.IsFalse(testTimeout.IsCancellationRequested);
    }

    private sealed class UnresponsiveMatchmakingHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException("The unresponsive request should be cancelled.");
        }
    }
}
