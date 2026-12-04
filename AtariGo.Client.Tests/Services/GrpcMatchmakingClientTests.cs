using System.Net.Http;
using Grpc.Net.Client;
using AtariGo.Client.Models;
using AtariGo.Client.Services.Matchmaking;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Services;
[TestClass]
[TestCategory("Unit")]
public sealed class GrpcMatchmakingClientTests
{
    private const int TestTimeoutSeconds = 8;

    [TestMethod]
    public async Task
        SearchPublicMatchAsync_NoInitialResponse_ThrowsExactlyAsyncSearchMoveNextAsyncAsTaskAsync()
    {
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
        await using IAsyncEnumerator<MatchmakingEvent> search = client.SearchPublicMatchAsync(
            testTimeout.Token).GetAsyncEnumerator();
        ClientRequestException exception = await Assert.ThrowsExactlyAsync<ClientRequestException>(
            () => search.MoveNextAsync().AsTask());
    }


    [TestMethod]
    public async Task SearchPublicMatchAsync_NoInitialResponse_MatchesExceptionReasonAsync()
    {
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
        await using IAsyncEnumerator<MatchmakingEvent> search = client.SearchPublicMatchAsync(
            testTimeout.Token).GetAsyncEnumerator();
        ClientRequestException exception = await ExceptionRecorder.RecordAsync<ClientRequestException>(
            () => search.MoveNextAsync().AsTask());
        Assert.AreEqual(ClientFailureReason.Timeout, exception.Reason);
    }


    [TestMethod]
    public async Task
        SearchPublicMatchAsync_NoInitialResponse_RejectsTestTimeoutIsCancellationRequestedAsync()
    {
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
        await using IAsyncEnumerator<MatchmakingEvent> search = client.SearchPublicMatchAsync(
            testTimeout.Token).GetAsyncEnumerator();
        ClientRequestException exception = await ExceptionRecorder.RecordAsync<ClientRequestException>(
            () => search.MoveNextAsync().AsTask());
        Assert.IsFalse(testTimeout.IsCancellationRequested);
    }


    private sealed class UnresponsiveMatchmakingHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException("The unresponsive request should be cancelled.");
        }
    }
}