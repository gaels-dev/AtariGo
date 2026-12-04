using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Grpc.Core;
using Grpc.Net.Client;
using AtariGo.Contracts;
using AtariGo.Server.Application.Games;
using AtariGo.Server.Application.Games.Sessions;
using AtariGo.Server.Application.Matchmaking;
using AtariGo.Server.Application.Reports;
using AtariGo.Server.Application.RoomInvitations;
using AtariGo.Server.Application.Rooms;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Configuration;
using AtariGo.Server.Services.Matchmaking;
using AtariGo.Server.Tests.Rooms;
using AtariGo.Server.Tests.Reports;

namespace AtariGo.Server.Tests.Matchmaking;
[TestClass]
[TestCategory("Integration")]
public sealed class MatchmakingGrpcServiceTests
{
    private const int DynamicPort = 0;

    private const int TestTimeoutSeconds = 20;

    private const string GuestCredentialHeader = "x-guest-credential";

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task
        SearchPublicMatch_AmbiguousCredentials_ThrowsAsyncResponseStreamMoveNextTimeoutTokenAsync(
        bool duplicateGuest)
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        string credential = await CreateGuestCredentialAsync(
            client,
            "Guest-Ambiguous",
            timeout.Token);
        var headers = new Metadata
        {
            {
                GuestCredentialHeader,
                credential
            }
        };
        headers.Add(
            duplicateGuest ? GuestCredentialHeader : "authorization",
            duplicateGuest ? credential : "Bearer host");
        using AsyncServerStreamingCall<MatchmakingEvent> search = client.SearchPublicMatch(
            new SearchPublicMatchRequest(),
            headers,
            cancellationToken: timeout.Token);
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => search.ResponseStream.MoveNext(timeout.Token));
    }


    [TestMethod]
    [DataRow(false, "MatchesFailureStatusCode")]
    [DataRow(true, "MatchesFailureStatusCode")]
    [DataRow(false, "MatchesFailureStatusDetail")]
    [DataRow(true, "MatchesFailureStatusDetail")]
    public async Task SearchPublicMatch_AmbiguousCredentials_MatchesExpectedValuesAsync(
        bool duplicateGuest,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        string credential = await CreateGuestCredentialAsync(
            client,
            "Guest-Ambiguous",
            timeout.Token);
        var headers = new Metadata
        {
            {
                GuestCredentialHeader,
                credential
            }
        };
        headers.Add(
            duplicateGuest ? GuestCredentialHeader : "authorization",
            duplicateGuest ? credential : "Bearer host");
        using AsyncServerStreamingCall<MatchmakingEvent> search = client.SearchPublicMatch(
            new SearchPublicMatchRequest(),
            headers,
            cancellationToken: timeout.Token);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => search.ResponseStream.MoveNext(timeout.Token));
        observations["MatchesFailureStatusCode"] = (
            (object? )(StatusCode.Unauthenticated),
            (object? )(failure.StatusCode));
        observations["MatchesFailureStatusDetail"] = (
            (object? )("The access could not be validated. Sign in again."),
            (object? )(failure.Status.Detail));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task
        SearchPublicMatch_AmbiguousCredentials_OmitsTrailersGetValueGrpcFailureCodesTrailerKeyAsync(
        bool duplicateGuest)
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        string credential = await CreateGuestCredentialAsync(
            client,
            "Guest-Ambiguous",
            timeout.Token);
        var headers = new Metadata
        {
            {
                GuestCredentialHeader,
                credential
            }
        };
        headers.Add(
            duplicateGuest ? GuestCredentialHeader : "authorization",
            duplicateGuest ? credential : "Bearer host");
        using AsyncServerStreamingCall<MatchmakingEvent> search = client.SearchPublicMatch(
            new SearchPublicMatchRequest(),
            headers,
            cancellationToken: timeout.Token);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => search.ResponseStream.MoveNext(timeout.Token));
        Assert.IsNull(failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }


    [TestMethod]
    public async Task
        SearchPublicMatch_DatabaseWriteFails_ThrowsAsyncResponseStreamMoveNextTimeoutTokenAsync()
    {
        var lifecycle = new ControlledPublicGameLifecycleService();
        lifecycle.Completion.SetException(new DbUpdateException("PRIVATE_MATCH_VALUE"));
        var time = new AdvancingMatchmakingTimeProvider();
        await using WebApplication app = await StartServerAsync(lifecycle, time);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        string blackCredential = await CreateGuestCredentialAsync(
            client,
            "Guest-Black",
            timeout.Token);
        string whiteCredential = await CreateGuestCredentialAsync(
            client,
            "Guest-White",
            timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> black = StartSearch(
            client,
            blackCredential,
            timeout.Token);
        await ReadNextEventAsync(black, timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> white = StartSearch(
            client,
            whiteCredential,
            timeout.Token);
        await ReadNextEventAsync(black, timeout.Token);
        await ReadNextEventAsync(white, timeout.Token);
        await ReadNextEventAsync(white, timeout.Token);
        foreach (AsyncServerStreamingCall<MatchmakingEvent> call in new[]
        {
            black,
            white
        }

        )
        {
            RpcException failure = await Assert.ThrowsAsync<RpcException>(
                () => call.ResponseStream.MoveNext(timeout.Token));
        }
    }


    [TestMethod]
    [DataRow("MatchesFailureStatusCode")]
    [DataRow("MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow("MatchesFailureStatusDetail")]
    public async Task SearchPublicMatch_DatabaseWriteFails_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, List<(object? Value0, object? Value1)>>
        {
            ["MatchesFailureStatusCode"] = new List<(object? Value0, object? Value1)>(),
            ["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesFailureStatusDetail"] = new List<(object? Value0, object? Value1)>()
        };
        var lifecycle = new ControlledPublicGameLifecycleService();
        lifecycle.Completion.SetException(new DbUpdateException("PRIVATE_MATCH_VALUE"));
        var time = new AdvancingMatchmakingTimeProvider();
        await using WebApplication app = await StartServerAsync(lifecycle, time);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        string blackCredential = await CreateGuestCredentialAsync(
            client,
            "Guest-Black",
            timeout.Token);
        string whiteCredential = await CreateGuestCredentialAsync(
            client,
            "Guest-White",
            timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> black = StartSearch(
            client,
            blackCredential,
            timeout.Token);
        await ReadNextEventAsync(black, timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> white = StartSearch(
            client,
            whiteCredential,
            timeout.Token);
        await ReadNextEventAsync(black, timeout.Token);
        await ReadNextEventAsync(white, timeout.Token);
        await ReadNextEventAsync(white, timeout.Token);
        foreach (AsyncServerStreamingCall<MatchmakingEvent> call in new[]
        {
            black,
            white
        }

        )
        {
            RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
                () => call.ResponseStream.MoveNext(timeout.Token));
            observations["MatchesFailureStatusCode"].Add(
                ((object? )(StatusCode.Unavailable), (object? )(failure.StatusCode)));
            observations["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"].Add(
                (
                    (object? )(GrpcFailureCodes.ServerUnavailable),
                    (object? )(failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey))));
            observations["MatchesFailureStatusDetail"].Add(
                (
                    (object? )(DatabaseConnectionSettings.OperationFailureMessage),
                    (object? )(failure.Status.Detail)));
        }

        List<object?> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<object?> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    public async Task SearchPublicMatch_DatabaseWriteFails_MatchesLifecycleCreationCount3Async()
    {
        var lifecycle = new ControlledPublicGameLifecycleService();
        lifecycle.Completion.SetException(new DbUpdateException("PRIVATE_MATCH_VALUE"));
        var time = new AdvancingMatchmakingTimeProvider();
        await using WebApplication app = await StartServerAsync(lifecycle, time);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        string blackCredential = await CreateGuestCredentialAsync(
            client,
            "Guest-Black",
            timeout.Token);
        string whiteCredential = await CreateGuestCredentialAsync(
            client,
            "Guest-White",
            timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> black = StartSearch(
            client,
            blackCredential,
            timeout.Token);
        await ReadNextEventAsync(black, timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> white = StartSearch(
            client,
            whiteCredential,
            timeout.Token);
        await ReadNextEventAsync(black, timeout.Token);
        await ReadNextEventAsync(white, timeout.Token);
        await ReadNextEventAsync(white, timeout.Token);
        foreach (AsyncServerStreamingCall<MatchmakingEvent> call in new[]
        {
            black,
            white
        }

        )
        {
            RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
                () => call.ResponseStream.MoveNext(timeout.Token));
        }

        Assert.AreEqual(1, lifecycle.CreationCount);
    }


    [TestMethod]
    public async Task
        RevokeGuestIdentity_ConnectedGuest_ThrowsAsyncResponseStreamMoveNextTimeoutTokenAsync()
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        string credential = await CreateGuestCredentialAsync(
            client,
            "Guest-Revoked",
            timeout.Token);
        IGuestIdentityRegistry guests = app.Services.GetRequiredService<IGuestIdentityRegistry>();
        Guid guestId = guests.Find(credential)!.GuestId;
        IGameSessionRegistry games = app.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(
            new GameSessionDefinition {
                GameId = 1,
                CaptureGoal = 1,
                TurnTimeSeconds = 30,
                Player = new GameSessionParticipant(
                    GameSessionRules.CreateGuestKey(guestId),
                    "Guest-Revoked",
                    "Black"),
                Opponent = new GameSessionParticipant("user:2", "Other", "White") });
        await client.RevokeGuestIdentityAsync(
            new RevokeGuestIdentityRequest(),
            new Metadata { { GuestCredentialHeader, credential } },
            cancellationToken: timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> search = StartSearch(
            client,
            credential,
            timeout.Token);
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => search.ResponseStream.MoveNext(timeout.Token));
        _ = games.IsCurrent(game);
        _ = guests.Find(credential);
    }


    [TestMethod]
    [DataRow("AcceptsGameIsRevoked")]
    [DataRow("AcceptsGameRevocationTokenIsCancellationRequested")]
    public async Task RevokeGuestIdentity_ConnectedGuest_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        string credential = await CreateGuestCredentialAsync(
            client,
            "Guest-Revoked",
            timeout.Token);
        IGuestIdentityRegistry guests = app.Services.GetRequiredService<IGuestIdentityRegistry>();
        Guid guestId = guests.Find(credential)!.GuestId;
        IGameSessionRegistry games = app.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(
            new GameSessionDefinition {
                GameId = 1,
                CaptureGoal = 1,
                TurnTimeSeconds = 30,
                Player = new GameSessionParticipant(
                    GameSessionRules.CreateGuestKey(guestId),
                    "Guest-Revoked",
                    "Black"),
                Opponent = new GameSessionParticipant("user:2", "Other", "White") });
        await client.RevokeGuestIdentityAsync(
            new RevokeGuestIdentityRequest(),
            new Metadata { { GuestCredentialHeader, credential } },
            cancellationToken: timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> search = StartSearch(
            client,
            credential,
            timeout.Token);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => search.ResponseStream.MoveNext(timeout.Token));
        observations["AcceptsGameIsRevoked"] = game.IsRevoked;
        observations["AcceptsGameRevocationTokenIsCancellationRequested"] = game.RevocationToken.IsCancellationRequested;
        _ = games.IsCurrent(game);
        _ = guests.Find(credential);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task RevokeGuestIdentity_ConnectedGuest_RejectsGamesIsCurrentGameAsync()
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        string credential = await CreateGuestCredentialAsync(
            client,
            "Guest-Revoked",
            timeout.Token);
        IGuestIdentityRegistry guests = app.Services.GetRequiredService<IGuestIdentityRegistry>();
        Guid guestId = guests.Find(credential)!.GuestId;
        IGameSessionRegistry games = app.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(
            new GameSessionDefinition {
                GameId = 1,
                CaptureGoal = 1,
                TurnTimeSeconds = 30,
                Player = new GameSessionParticipant(
                    GameSessionRules.CreateGuestKey(guestId),
                    "Guest-Revoked",
                    "Black"),
                Opponent = new GameSessionParticipant("user:2", "Other", "White") });
        await client.RevokeGuestIdentityAsync(
            new RevokeGuestIdentityRequest(),
            new Metadata { { GuestCredentialHeader, credential } },
            cancellationToken: timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> search = StartSearch(
            client,
            credential,
            timeout.Token);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => search.ResponseStream.MoveNext(timeout.Token));
        Assert.IsFalse(games.IsCurrent(game));
        _ = guests.Find(credential);
    }


    [TestMethod]
    public async Task RevokeGuestIdentity_ConnectedGuest_OmitsGuestsFindCredentialAsync()
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        string credential = await CreateGuestCredentialAsync(
            client,
            "Guest-Revoked",
            timeout.Token);
        IGuestIdentityRegistry guests = app.Services.GetRequiredService<IGuestIdentityRegistry>();
        Guid guestId = guests.Find(credential)!.GuestId;
        IGameSessionRegistry games = app.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(
            new GameSessionDefinition {
                GameId = 1,
                CaptureGoal = 1,
                TurnTimeSeconds = 30,
                Player = new GameSessionParticipant(
                    GameSessionRules.CreateGuestKey(guestId),
                    "Guest-Revoked",
                    "Black"),
                Opponent = new GameSessionParticipant("user:2", "Other", "White") });
        await client.RevokeGuestIdentityAsync(
            new RevokeGuestIdentityRequest(),
            new Metadata { { GuestCredentialHeader, credential } },
            cancellationToken: timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> search = StartSearch(
            client,
            credential,
            timeout.Token);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => search.ResponseStream.MoveNext(timeout.Token));
        _ = games.IsCurrent(game);
        Assert.IsNull(guests.Find(credential));
    }


    [TestMethod]
    public async Task RevokeGuestIdentity_ConnectedGuest_MatchesFailureStatusCodeAsync()
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        string credential = await CreateGuestCredentialAsync(
            client,
            "Guest-Revoked",
            timeout.Token);
        IGuestIdentityRegistry guests = app.Services.GetRequiredService<IGuestIdentityRegistry>();
        Guid guestId = guests.Find(credential)!.GuestId;
        IGameSessionRegistry games = app.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(
            new GameSessionDefinition {
                GameId = 1,
                CaptureGoal = 1,
                TurnTimeSeconds = 30,
                Player = new GameSessionParticipant(
                    GameSessionRules.CreateGuestKey(guestId),
                    "Guest-Revoked",
                    "Black"),
                Opponent = new GameSessionParticipant("user:2", "Other", "White") });
        await client.RevokeGuestIdentityAsync(
            new RevokeGuestIdentityRequest(),
            new Metadata { { GuestCredentialHeader, credential } },
            cancellationToken: timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> search = StartSearch(
            client,
            credential,
            timeout.Token);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => search.ResponseStream.MoveNext(timeout.Token));
        _ = games.IsCurrent(game);
        _ = guests.Find(credential);
        Assert.AreEqual(StatusCode.Unauthenticated, failure.StatusCode);
    }


    [TestMethod]
    [DataRow("MatchesCancelledEventEventCase")]
    [DataRow("MatchesRequeuedEventEventCase")]
    [DataRow("MatchesRemainingPlayerPairsAgainRemainingCountdownEventCase")]
    [DataRow("MatchesRemainingPlayerPairsAgainNextCountdownEventCase")]
    [DataRow("MatchesRemainingPlayerPairsAgainRemainingCountdownMatchCountdownS")]
    public async Task SearchPublicMatch_PlayerLeavesCountdown_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        AtariGo.Contracts.Matchmaking.MatchmakingClient client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
            channel);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(TestTimeoutSeconds));
        string leavingCredential = await CreateGuestCredentialAsync(
            client,
            "Guest-Leaving",
            timeout.Token);
        string remainingCredential = await CreateGuestCredentialAsync(
            client,
            "Guest-Remaining",
            timeout.Token);
        using CancellationTokenSource leavingCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            timeout.Token);
        using CancellationTokenSource remainingCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            timeout.Token);
        AsyncServerStreamingCall<MatchmakingEvent> leavingCall = StartSearch(
            client,
            leavingCredential,
            leavingCancellation.Token);
        using (leavingCall)
        {
            await ReadNextEventAsync(leavingCall, timeout.Token);
            AsyncServerStreamingCall<MatchmakingEvent> remainingCall = StartSearch(
                client,
                remainingCredential,
                remainingCancellation.Token);
            using (remainingCall)
            {
                await ReadNextEventAsync(leavingCall, timeout.Token);
                await ReadNextEventAsync(remainingCall, timeout.Token);
                await ReadNextEventAsync(remainingCall, timeout.Token);
                leavingCancellation.Cancel();
                MatchmakingEvent cancelledEvent = await ReadNextEventAsync(
                    remainingCall,
                    timeout.Token);
                MatchmakingEvent requeuedEvent = await ReadNextEventAsync(
                    remainingCall,
                    timeout.Token);
                observations["MatchesCancelledEventEventCase"] = (
                    (object? )(MatchmakingEvent.EventOneofCase.MatchCountdownCancelled),
                    (object? )(cancelledEvent.EventCase));
                observations["MatchesRequeuedEventEventCase"] = (
                    (object? )(MatchmakingEvent.EventOneofCase.SearchQueued),
                    (object? )(requeuedEvent.EventCase));
                {
                    string remainingPlayerPairsAgainNextCredential = await CreateGuestCredentialAsync(
                        client,
                        "Guest-Next",
                        timeout.Token);
                    using CancellationTokenSource remainingPlayerPairsAgainNextCancellation = CancellationTokenSource.CreateLinkedTokenSource(
                        timeout.Token);
                    using AsyncServerStreamingCall<MatchmakingEvent> remainingPlayerPairsAgainNextCall = StartSearch(
                        client,
                        remainingPlayerPairsAgainNextCredential,
                        remainingPlayerPairsAgainNextCancellation.Token);
                    await ReadNextEventAsync(remainingPlayerPairsAgainNextCall, timeout.Token);
                    MatchmakingEvent remainingPlayerPairsAgainRemainingCountdown = await ReadNextEventAsync(
                        remainingCall,
                        timeout.Token);
                    MatchmakingEvent remainingPlayerPairsAgainNextCountdown = await ReadNextEventAsync(
                        remainingPlayerPairsAgainNextCall,
                        timeout.Token);
                    observations["MatchesRemainingPlayerPairsAgainRemainingCountdownEventCase"] = (
                        (object? )(MatchmakingEvent.EventOneofCase.MatchCountdownStarted),
                        (object? )(remainingPlayerPairsAgainRemainingCountdown.EventCase));
                    observations["MatchesRemainingPlayerPairsAgainNextCountdownEventCase"] = (
                        (object? )(MatchmakingEvent.EventOneofCase.MatchCountdownStarted),
                        (object? )(remainingPlayerPairsAgainNextCountdown.EventCase));
                    observations["MatchesRemainingPlayerPairsAgainRemainingCountdownMatchCountdownS"] = (
                        (object? )("Guest-Next"),
                        (object? )(remainingPlayerPairsAgainRemainingCountdown.MatchCountdownStarted.OpponentName));
                    remainingPlayerPairsAgainNextCancellation.Cancel();
                }

                remainingCancellation.Cancel();
            }
        }

        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesBlackQueuedEventCase")]
    [DataRow("MatchesWhiteQueuedEventCase")]
    [DataRow("MatchesBlackCountdownEventCase")]
    [DataRow("MatchesBlackCountdownMatchCountdownStartedOpponentName")]
    [DataRow("MatchesBlackCountdownMatchCountdownStartedCountdownEndsAtUnixMill")]
    [DataRow("MatchesWhiteCountdownEventCase")]
    [DataRow("MatchesWhiteCountdownMatchCountdownStartedOpponentName")]
    [DataRow("MatchesWhiteCountdownMatchCountdownStartedCountdownEndsAtUnixMill")]
    [DataRow("MatchesBlackPreparedPublicGamePreparedGameId")]
    [DataRow("MatchesWhitePreparedPublicGamePreparedGameId")]
    [DataRow("MatchesBlackStartedEventCase")]
    [DataRow("MatchesWhiteStartedEventCase")]
    [DataRow("MatchesBlackStartedPublicGameStartedGameId")]
    [DataRow("MatchesWhiteStartedPublicGameStartedGameId")]
    [DataRow("MatchesLifecycleCreationCount")]
    [DataRow("MatchesBlackStartedPublicGameStartedOpponentName")]
    [DataRow("MatchesBlackStartedPublicGameStartedStoneColor")]
    [DataRow("MatchesBlackStartedPublicGameStartedCaptureGoal")]
    [DataRow("MatchesBlackStartedPublicGameStartedGameTimeSeconds")]
    [DataRow("MatchesBlackStartedPublicGameStartedTurnTimeSeconds")]
    [DataRow("MatchesWhiteStartedPublicGameStartedOpponentName")]
    [DataRow("MatchesWhiteStartedPublicGameStartedStoneColor")]
    [DataRow("MatchesWhiteStartedPublicGameStartedCaptureGoal")]
    [DataRow("MatchesWhiteStartedPublicGameStartedGameTimeSeconds")]
    [DataRow("MatchesWhiteStartedPublicGameStartedTurnTimeSeconds")]
    public async Task SearchPublicMatch_CountdownCompletes_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        ControlledPublicGameLifecycleService lifecycle = new ControlledPublicGameLifecycleService();
        lifecycle.Completion.SetResult(42);
        AdvancingMatchmakingTimeProvider time = new AdvancingMatchmakingTimeProvider();
        long expectedCountdownEnd = time.GetUtcNow().AddSeconds(
            PublicGameRules.CountdownSeconds).ToUnixTimeMilliseconds();
        await using WebApplication app = await StartServerAsync(lifecycle, time);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        AtariGo.Contracts.Matchmaking.MatchmakingClient client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
            channel);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(TestTimeoutSeconds));
        string blackCredential = await CreateGuestCredentialAsync(
            client,
            "Guest-Black",
            timeout.Token);
        string whiteCredential = await CreateGuestCredentialAsync(
            client,
            "Guest-White",
            timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> black = StartSearch(
            client,
            blackCredential,
            timeout.Token);
        MatchmakingEvent blackQueued = await ReadNextEventAsync(black, timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> white = StartSearch(
            client,
            whiteCredential,
            timeout.Token);
        MatchmakingEvent blackCountdown = await ReadNextEventAsync(black, timeout.Token);
        MatchmakingEvent whiteQueued = await ReadNextEventAsync(white, timeout.Token);
        MatchmakingEvent whiteCountdown = await ReadNextEventAsync(white, timeout.Token);
        MatchmakingEvent blackPrepared = await ReadNextEventAsync(black, timeout.Token);
        MatchmakingEvent whitePrepared = await ReadNextEventAsync(white, timeout.Token);
        lifecycle.Request!.Entry!.Complete(
            new PublicGameEntryResult(true, new GameConnectionPresence(true, true)));
        MatchmakingEvent blackStarted = await ReadNextEventAsync(black, timeout.Token);
        MatchmakingEvent whiteStarted = await ReadNextEventAsync(white, timeout.Token);
        observations["MatchesBlackQueuedEventCase"] = (
            (object? )(MatchmakingEvent.EventOneofCase.SearchQueued),
            (object? )(blackQueued.EventCase));
        observations["MatchesWhiteQueuedEventCase"] = (
            (object? )(MatchmakingEvent.EventOneofCase.SearchQueued),
            (object? )(whiteQueued.EventCase));
        {
            observations["MatchesBlackCountdownEventCase"] = (
                (object? )(MatchmakingEvent.EventOneofCase.MatchCountdownStarted),
                (object? )(blackCountdown.EventCase));
            observations["MatchesBlackCountdownMatchCountdownStartedOpponentName"] = (
                (object? )("Guest-White"),
                (object? )(blackCountdown.MatchCountdownStarted.OpponentName));
            observations["MatchesBlackCountdownMatchCountdownStartedCountdownEndsAtUnixMill"] = (
                (object? )(expectedCountdownEnd),
                (object? )(blackCountdown.MatchCountdownStarted.CountdownEndsAtUnixMilliseconds));
        }

        {
            observations["MatchesWhiteCountdownEventCase"] = (
                (object? )(MatchmakingEvent.EventOneofCase.MatchCountdownStarted),
                (object? )(whiteCountdown.EventCase));
            observations["MatchesWhiteCountdownMatchCountdownStartedOpponentName"] = (
                (object? )("Guest-Black"),
                (object? )(whiteCountdown.MatchCountdownStarted.OpponentName));
            observations["MatchesWhiteCountdownMatchCountdownStartedCountdownEndsAtUnixMill"] = (
                (object? )(expectedCountdownEnd),
                (object? )(whiteCountdown.MatchCountdownStarted.CountdownEndsAtUnixMilliseconds));
        }

        observations["MatchesBlackPreparedPublicGamePreparedGameId"] = (
            (object? )(long)(42),
            (object? )(blackPrepared.PublicGamePrepared.GameId));
        observations["MatchesWhitePreparedPublicGamePreparedGameId"] = (
            (object? )(long)(42),
            (object? )(whitePrepared.PublicGamePrepared.GameId));
        observations["MatchesBlackStartedEventCase"] = (
            (object? )(MatchmakingEvent.EventOneofCase.PublicGameStarted),
            (object? )(blackStarted.EventCase));
        observations["MatchesWhiteStartedEventCase"] = (
            (object? )(MatchmakingEvent.EventOneofCase.PublicGameStarted),
            (object? )(whiteStarted.EventCase));
        observations["MatchesBlackStartedPublicGameStartedGameId"] = (
            (object? )(long)(42),
            (object? )(blackStarted.PublicGameStarted.GameId));
        observations["MatchesWhiteStartedPublicGameStartedGameId"] = (
            (object? )(blackStarted.PublicGameStarted.GameId),
            (object? )(whiteStarted.PublicGameStarted.GameId));
        observations["MatchesLifecycleCreationCount"] = (
            (object? )(1),
            (object? )(lifecycle.CreationCount));
        {
            observations["MatchesBlackStartedPublicGameStartedOpponentName"] = (
                (object? )("Guest-White"),
                (object? )(blackStarted.PublicGameStarted.OpponentName));
            observations["MatchesBlackStartedPublicGameStartedStoneColor"] = (
                (object? )("Black"),
                (object? )(blackStarted.PublicGameStarted.StoneColor));
            observations["MatchesBlackStartedPublicGameStartedCaptureGoal"] = (
                (object? )(PublicGameRules.CaptureGoal),
                (object? )(blackStarted.PublicGameStarted.CaptureGoal));
            observations["MatchesBlackStartedPublicGameStartedGameTimeSeconds"] = (
                (object? )(PublicGameRules.GameTimeSeconds),
                (object? )(blackStarted.PublicGameStarted.GameTimeSeconds));
            observations["MatchesBlackStartedPublicGameStartedTurnTimeSeconds"] = (
                (object? )(PublicGameRules.TurnTimeSeconds),
                (object? )(blackStarted.PublicGameStarted.TurnTimeSeconds));
        }

        {
            observations["MatchesWhiteStartedPublicGameStartedOpponentName"] = (
                (object? )("Guest-Black"),
                (object? )(whiteStarted.PublicGameStarted.OpponentName));
            observations["MatchesWhiteStartedPublicGameStartedStoneColor"] = (
                (object? )("White"),
                (object? )(whiteStarted.PublicGameStarted.StoneColor));
            observations["MatchesWhiteStartedPublicGameStartedCaptureGoal"] = (
                (object? )(PublicGameRules.CaptureGoal),
                (object? )(whiteStarted.PublicGameStarted.CaptureGoal));
            observations["MatchesWhiteStartedPublicGameStartedGameTimeSeconds"] = (
                (object? )(PublicGameRules.GameTimeSeconds),
                (object? )(whiteStarted.PublicGameStarted.GameTimeSeconds));
            observations["MatchesWhiteStartedPublicGameStartedTurnTimeSeconds"] = (
                (object? )(PublicGameRules.TurnTimeSeconds),
                (object? )(whiteStarted.PublicGameStarted.TurnTimeSeconds));
        }

        _ = await black.ResponseStream.MoveNext(timeout.Token);
        _ = await white.ResponseStream.MoveNext(timeout.Token);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("RejectsResponseStreamMoveNextTimeoutToken")]
    [DataRow("RejectsResponseStreamMoveNextTimeoutToken2")]
    public async Task SearchPublicMatch_CountdownCompletes_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        ControlledPublicGameLifecycleService lifecycle = new ControlledPublicGameLifecycleService();
        lifecycle.Completion.SetResult(42);
        AdvancingMatchmakingTimeProvider time = new AdvancingMatchmakingTimeProvider();
        long expectedCountdownEnd = time.GetUtcNow().AddSeconds(
            PublicGameRules.CountdownSeconds).ToUnixTimeMilliseconds();
        await using WebApplication app = await StartServerAsync(lifecycle, time);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        AtariGo.Contracts.Matchmaking.MatchmakingClient client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
            channel);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(TestTimeoutSeconds));
        string blackCredential = await CreateGuestCredentialAsync(
            client,
            "Guest-Black",
            timeout.Token);
        string whiteCredential = await CreateGuestCredentialAsync(
            client,
            "Guest-White",
            timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> black = StartSearch(
            client,
            blackCredential,
            timeout.Token);
        MatchmakingEvent blackQueued = await ReadNextEventAsync(black, timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> white = StartSearch(
            client,
            whiteCredential,
            timeout.Token);
        MatchmakingEvent blackCountdown = await ReadNextEventAsync(black, timeout.Token);
        MatchmakingEvent whiteQueued = await ReadNextEventAsync(white, timeout.Token);
        MatchmakingEvent whiteCountdown = await ReadNextEventAsync(white, timeout.Token);
        MatchmakingEvent blackPrepared = await ReadNextEventAsync(black, timeout.Token);
        MatchmakingEvent whitePrepared = await ReadNextEventAsync(white, timeout.Token);
        lifecycle.Request!.Entry!.Complete(
            new PublicGameEntryResult(true, new GameConnectionPresence(true, true)));
        MatchmakingEvent blackStarted = await ReadNextEventAsync(black, timeout.Token);
        MatchmakingEvent whiteStarted = await ReadNextEventAsync(white, timeout.Token);
        {
        }

        {
        }

        {
        }

        {
        }

        observations["RejectsResponseStreamMoveNextTimeoutToken"] = await black.ResponseStream.MoveNext(
            timeout.Token);
        observations["RejectsResponseStreamMoveNextTimeoutToken2"] = await white.ResponseStream.MoveNext(
            timeout.Token);
        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public async Task
        SearchPublicMatch_AlreadySearching_ThrowsAsyncResponseStreamMoveNextTimeoutTokenAsync()
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        AtariGo.Contracts.Matchmaking.MatchmakingClient client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
            channel);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(TestTimeoutSeconds));
        string credential = await CreateGuestCredentialAsync(client, "Guest-Same", timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> first = StartSearch(
            client,
            credential,
            timeout.Token);
        await ReadNextEventAsync(first, timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> second = StartSearch(
            client,
            credential,
            timeout.Token);
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => second.ResponseStream.MoveNext(timeout.Token));
    }


    [TestMethod]
    public async Task SearchPublicMatch_AlreadySearching_MatchesFailureStatusCodeAsync()
    {
        await using WebApplication app = await StartServerAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        AtariGo.Contracts.Matchmaking.MatchmakingClient client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
            channel);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(TestTimeoutSeconds));
        string credential = await CreateGuestCredentialAsync(client, "Guest-Same", timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> first = StartSearch(
            client,
            credential,
            timeout.Token);
        await ReadNextEventAsync(first, timeout.Token);
        using AsyncServerStreamingCall<MatchmakingEvent> second = StartSearch(
            client,
            credential,
            timeout.Token);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => second.ResponseStream.MoveNext(timeout.Token));
        Assert.AreEqual(StatusCode.FailedPrecondition, failure.StatusCode);
    }


    private static async Task<WebApplication> StartServerAsync(
        IGameLifecycleService? lifecycle = null,
        TimeProvider? timeProvider = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();
        builder.WebHost.ConfigureKestrel(ConfigureListener);
        builder.Services.AddGrpc();
        builder.Services.AddSingleton(timeProvider ?? TimeProvider.System);
        builder.Services.AddSingleton<GameOperationGate>();
        builder.Services.AddSingleton<IGameSessionRegistry, GameSessionRegistry>();
        builder.Services.AddSingleton<IGuestIdentityRegistry, GuestIdentityRegistry>();
        builder.Services.AddSingleton<InMemoryPublicMatchmakingQueue>();
        builder.Services.AddScoped<PublicMatchmakingService>();
        builder.Services.AddSingleton<ISessionService, TestRoomSessionService>();
        builder.Services.AddSingleton<IAccountSanctionService, AllowAllAccountSanctionService>();
        builder.Services.AddSingleton<IRoomInvitationNotifier, SessionConnectionRegistry>();
        builder.Services.AddSingleton<IRoomsService, RoomsService>();
        builder.Services.AddSingleton<IGameLifecycleService>(
            provider => lifecycle ?? new TestGameLifecycleService(
                provider.GetRequiredService<IRoomsService>()));
        WebApplication app = builder.Build();
        app.MapGrpcService<MatchmakingGrpcService>();
        await app.StartAsync();
        return app;
    }


    private static void ConfigureListener(KestrelServerOptions options)
    {
        options.Listen(IPAddress.Loopback, DynamicPort, ConfigureHttp2Listener);
    }


    private static void ConfigureHttp2Listener(ListenOptions options)
    {
        options.Protocols = HttpProtocols.Http2;
    }


    private static async Task<string> CreateGuestCredentialAsync(
        AtariGo.Contracts.Matchmaking.MatchmakingClient client,
        string displayName,
        CancellationToken cancellationToken)
    {
        CreateGuestIdentityResponse response = await client.CreateGuestIdentityAsync(
            new CreateGuestIdentityRequest { DisplayName = displayName },
            new CallOptions(cancellationToken: cancellationToken));
        return response.Credential;
    }


    private static AsyncServerStreamingCall<MatchmakingEvent> StartSearch(
        AtariGo.Contracts.Matchmaking.MatchmakingClient client,
        string credential,
        CancellationToken cancellationToken)
    {
        Metadata headers = new Metadata
        {
            {
                GuestCredentialHeader,
                credential
            }
        };
        CallOptions options = new CallOptions(
            headers: headers,
            cancellationToken: cancellationToken);
        return client.SearchPublicMatch(new SearchPublicMatchRequest(), options);
    }


    private static async Task<MatchmakingEvent> ReadNextEventAsync(
        AsyncServerStreamingCall<MatchmakingEvent> call,
        CancellationToken cancellationToken)
    {
        bool hasEvent = await call.ResponseStream.MoveNext(cancellationToken);
        if (!hasEvent)
        {
            throw new InvalidOperationException("The matchmaking stream ended unexpectedly.");
        }

        return call.ResponseStream.Current;
    }
}