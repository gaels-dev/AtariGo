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
    private const string LocalServerUrl = "http://localhost";
    private const string UnresponsiveRequestMessage =
        "The unresponsive request should be cancelled.";

    [TestMethod]
    public async Task SearchPublicMatchAsync_NoInitialResponse_ThrowsClientRequestExceptionAsync()
    {
        UnresponsiveMatchmakingHandler handler = new UnresponsiveMatchmakingHandler();
        GrpcChannelOptions options = new GrpcChannelOptions
        {
            HttpHandler = handler,
            DisposeHttpClient = true
        };
        using GrpcChannel channel = GrpcChannel.ForAddress(LocalServerUrl, options);
        GrpcMatchmakingClient client = new GrpcMatchmakingClient(
            null,
            null,
            channel.CreateCallInvoker());
        using CancellationTokenSource testTimeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(TestTimeoutSeconds));
        await using IAsyncEnumerator<MatchmakingEvent> search =
            client.SearchPublicMatchAsync(testTimeout.Token).GetAsyncEnumerator();

        Task<bool> initialRead = search.MoveNextAsync().AsTask();

        await Assert.ThrowsExactlyAsync<ClientRequestException>(() => initialRead);
    }

    [TestMethod]
    public async Task SearchPublicMatchAsync_NoInitialResponse_ReportsTimeoutReasonAsync()
    {
        (ClientRequestException? exception, _) = await RunUnresponsiveSearchAsync();

        Assert.AreEqual(ClientFailureReason.Timeout, exception?.Reason);
    }

    [TestMethod]
    public async Task SearchPublicMatchAsync_NoInitialResponse_DoesNotExhaustTestTimeoutAsync()
    {
        (_, bool testTimedOut) = await RunUnresponsiveSearchAsync();

        Assert.IsFalse(testTimedOut);
    }

    private static async Task<(ClientRequestException? Exception, bool TestTimedOut)>
        RunUnresponsiveSearchAsync()
    {
        UnresponsiveMatchmakingHandler handler = new UnresponsiveMatchmakingHandler();
        GrpcChannelOptions options = new GrpcChannelOptions
        {
            HttpHandler = handler,
            DisposeHttpClient = true
        };
        using GrpcChannel channel = GrpcChannel.ForAddress(LocalServerUrl, options);
        GrpcMatchmakingClient client = new GrpcMatchmakingClient(
            null,
            null,
            channel.CreateCallInvoker());
        using CancellationTokenSource testTimeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(TestTimeoutSeconds));
        await using IAsyncEnumerator<MatchmakingEvent> search =
            client.SearchPublicMatchAsync(testTimeout.Token).GetAsyncEnumerator();

        try
        {
            await search.MoveNextAsync();
        }
        catch (ClientRequestException exception)
        {
            return (exception, testTimeout.IsCancellationRequested);
        }

        return (null, testTimeout.IsCancellationRequested);
    }

    private sealed class UnresponsiveMatchmakingHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException(UnresponsiveRequestMessage);
        }
    }
}
