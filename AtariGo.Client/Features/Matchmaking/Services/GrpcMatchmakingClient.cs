using System.Runtime.CompilerServices;

using Grpc.Core;

using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Matchmaking.Services;

public sealed class GrpcMatchmakingClient : IGuestIdentityClient, IMatchmakingClient
{
    private const int InitialResponseTimeoutSeconds = 3;

    private readonly AtariGo.Contracts.Matchmaking.MatchmakingClient _client;
    private readonly string? _sessionToken;
    private readonly string? _guestCredential;

    public GrpcMatchmakingClient(
        string? sessionToken = null,
        string? guestCredential = null)
        : this(sessionToken, guestCredential, GrpcClientConnection.Shared.CallInvoker)
    {
    }

    public GrpcMatchmakingClient(
        string? sessionToken,
        string? guestCredential,
        CallInvoker callInvoker)
    {
        ArgumentNullException.ThrowIfNull(callInvoker);
        if (!string.IsNullOrWhiteSpace(sessionToken)
            && !string.IsNullOrWhiteSpace(guestCredential))
        {
            throw new ArgumentException(
                "Only one matchmaking credential can be configured.");
        }

        _sessionToken = sessionToken;
        _guestCredential = guestCredential;
        _client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(callInvoker);
    }

    public async Task<string> CreateAsync(
        string displayName,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(displayName);
        var request = new CreateGuestIdentityRequest
        {
            DisplayName = displayName
        };
        CreateGuestIdentityResponse response = await _client.CreateGuestIdentityAsync(
            request,
            GrpcCallPolicy.CreateOptions(cancellationToken)).ResponseAsync;
        return response.Credential;
    }

    public async Task RevokeAsync(
        string guestCredential,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(guestCredential);
        Metadata headers = GrpcCallPolicy.CreateHeaders(null, guestCredential);
        await _client.RevokeGuestIdentityAsync(
            new RevokeGuestIdentityRequest(),
            GrpcCallPolicy.CreateOptions(cancellationToken, headers)).ResponseAsync;
    }

    public async IAsyncEnumerable<MatchmakingEvent> SearchPublicMatchAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        CallOptions options = new CallOptions(
            headers: GrpcCallPolicy.CreateHeaders(_sessionToken, _guestCredential),
            cancellationToken: cancellationToken);
        using AsyncServerStreamingCall<MatchmakingEvent> call =
            _client.SearchPublicMatch(new SearchPublicMatchRequest(), options);
        if (!await ReadInitialEventAsync(call.ResponseStream, cancellationToken))
        {
            yield break;
        }
        do
        {
            yield return call.ResponseStream.Current;
        }
        while (await ReadNextEventAsync(call.ResponseStream, cancellationToken));
    }

    private static async Task<bool> ReadInitialEventAsync(
        IAsyncStreamReader<MatchmakingEvent> reader, CancellationToken cancellationToken)
    {
        using CancellationTokenSource firstRead =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        firstRead.CancelAfter(TimeSpan.FromSeconds(InitialResponseTimeoutSeconds));
        try
        {
            return await ReadNextEventAsync(reader, firstRead.Token);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested
            && GrpcCallPolicy.IsRequestedCancellation(exception, firstRead.Token))
        {
            throw new ClientRequestException(ClientFailureReason.Timeout, string.Empty, exception);
        }
    }

    private static Task<bool> ReadNextEventAsync(IAsyncStreamReader<MatchmakingEvent> reader,
        CancellationToken cancellationToken)
    {
        return GrpcCallPolicy.ExecuteAsync(() => reader.MoveNext(cancellationToken));
    }
}
