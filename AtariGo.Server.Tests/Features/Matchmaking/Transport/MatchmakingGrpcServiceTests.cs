using System.Net;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Server.Tests.Features.Matchmaking.Support;
using AtariGo.Server.Tests.Features.Rooms.Support;
using AtariGo.Server.Tests.Support;
using AtariGo.Server.Tests.Features.Moderation.Support;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Contracts;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Features.Matchmaking.Transport;
using AtariGo.Server.Features.Rooms.Application;
using AtariGo.Server.Features.Rooms.Application.Invitations;

namespace AtariGo.Server.Tests.Features.Matchmaking.Transport;

[TestClass]
[TestCategory("Integration")]
public sealed class MatchmakingGrpcServiceTests
{
    private const int DynamicPort = 0;
    private const int TestTimeoutSeconds = 20;
    private const long PreparedGameId = 42;
    private const string GuestCredentialHeader = "x-guest-credential";

    [TestMethod]
    public async Task SearchPublicMatch_SuspendedAccount_ReturnsSuspensionExpiryAsync()
    {
        // Arrange
        var sanctions = new AllowAllAccountSanctionService { IsSuspended = true };
        await using WebApplication app = await StartServerAsync(sanctions: sanctions);
        using GrpcChannel channel = GrpcChannel.ForAddress(app.Urls.Single());
        var client = new Contracts.Matchmaking.MatchmakingClient(channel);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
        var headers = new Metadata { { "authorization", "Bearer host" } };
        string expected = new DateTimeOffset(sanctions.Suspension.EndsAtUtc).ToUnixTimeSeconds()
            .ToString(System.Globalization.CultureInfo.InvariantCulture);

        // Act
        using AsyncServerStreamingCall<MatchmakingEvent> search = client.SearchPublicMatch(
            new SearchPublicMatchRequest(), headers, cancellationToken: timeout.Token);
        RpcException failure = await Assert.ThrowsExactlyAsync<RpcException>(() =>
            search.ResponseStream.MoveNext(timeout.Token));

        // Assert
        Assert.AreEqual(expected,
            failure.Trailers.GetValue(GrpcFailureCodes.SuspensionEndsAtTrailerKey));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SearchPublicMatch_AmbiguousCredentials_ReturnsGeneralRejectionAsync(
        bool duplicateGuest)
    {
        // Arrange
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync();
        string credential = await context.CreateGuestAsync("Guest-Ambiguous");
        Metadata headers = new Metadata { { GuestCredentialHeader, credential } };
        if (duplicateGuest)
        {
            headers.Add(GuestCredentialHeader, credential);
        }
        else
        {
            headers.Add("authorization", "Bearer host");
        }

        // Act
        using AsyncServerStreamingCall<MatchmakingEvent> search = context.Client.SearchPublicMatch(
            new SearchPublicMatchRequest(), headers, cancellationToken: context.Token);
        Task<bool> reading = search.ResponseStream.MoveNext(context.Token);

        // Assert
        RpcException failure = await Assert.ThrowsAsync<RpcException>(() => reading);
        Assert.AreEqual(StatusCode.Unauthenticated, failure.StatusCode);
        Assert.AreEqual("The access could not be validated. Sign in again.", failure.Status.Detail);
        Assert.IsNull(failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    public async Task SearchPublicMatch_CreationReportsDatabaseFailure_RejectsBothPlayersSafelyAsync()
    {
        // Arrange
        ControlledPublicGameLifecycleService lifecycle = new ControlledPublicGameLifecycleService();
        lifecycle.Completion.SetException(new DbUpdateException("PRIVATE_MATCH_VALUE"));
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync(
            lifecycle, new AdvancingMatchmakingTimeProvider());
        await using SearchPair pair = await context.OpenPairAsync();

        // Act
        Task<bool> blackReading = pair.Black.ResponseStream.MoveNext(context.Token);
        Task<bool> whiteReading = pair.White.ResponseStream.MoveNext(context.Token);

        // Assert
        RpcException blackFailure = await Assert.ThrowsAsync<RpcException>(() => blackReading);
        RpcException whiteFailure = await Assert.ThrowsAsync<RpcException>(() => whiteReading);
        Assert.AreEqual(StatusCode.Unavailable, blackFailure.StatusCode);
        Assert.AreEqual(StatusCode.Unavailable, whiteFailure.StatusCode);
        Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
            blackFailure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        Assert.AreEqual(GrpcFailureCodes.ServerUnavailable,
            whiteFailure.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
        Assert.AreEqual(DatabaseConnectionSettings.OperationFailureMessage, blackFailure.Status.Detail);
        Assert.AreEqual(DatabaseConnectionSettings.OperationFailureMessage, whiteFailure.Status.Detail);
        Assert.AreEqual(1, lifecycle.CreationCount);
    }

    [TestMethod]
    public async Task RevokeGuestIdentity_ConnectedGuest_RevokesActiveConnectionAsync()
    {
        // Arrange
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync();
        string credential = await context.CreateGuestAsync("Guest-Revoked");
        IGuestIdentityRegistry guests = context.App.Services
            .GetRequiredService<IGuestIdentityRegistry>();
        Guid guestId = guests.Find(credential)!.GuestId;
        IGameSessionRegistry games = context.App.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(new GameSessionDefinition
        {
            GameId = 1,
            CaptureGoal = 1,
            TurnTimeSeconds = 30,
            Player = new GameSessionParticipant(GameSessionRules.CreateGuestKey(guestId),
                "Guest-Revoked", "Black"),
            Opponent = new GameSessionParticipant("user:2", "Other", "White")
        });

        // Act
        await context.RevokeGuestAsync(credential);

        // Assert
        Assert.IsTrue(game.IsRevoked);
        Assert.IsTrue(game.RevocationToken.IsCancellationRequested);
        Assert.IsFalse(games.IsCurrent(game));
    }

    [TestMethod]
    public async Task SearchPublicMatch_RevokedGuest_RejectsNewSearchAsync()
    {
        // Arrange
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync();
        string credential = await context.CreateGuestAsync("Guest-Revoked");
        await context.RevokeGuestAsync(credential);

        // Act
        using AsyncServerStreamingCall<MatchmakingEvent> search = context.Search(credential);
        Task<bool> reading = search.ResponseStream.MoveNext(context.Token);

        // Assert
        RpcException failure = await Assert.ThrowsAsync<RpcException>(() => reading);
        Assert.AreEqual(StatusCode.Unauthenticated, failure.StatusCode);
    }

    [TestMethod]
    public async Task SearchPublicMatch_Countdown_SendsTheOpponentAvatarAsync()
    {
        // Arrange
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync();
        string credential = await context.CreateGuestAsync("Guest-Player");
        using AsyncServerStreamingCall<MatchmakingEvent> host = context.Client.SearchPublicMatch(
            new SearchPublicMatchRequest(), new Metadata { { "authorization", "Bearer host" } },
            cancellationToken: context.Token);
        await ReadQueuedAsync(host, context.Token);

        // Act
        using AsyncServerStreamingCall<MatchmakingEvent> guest = context.Search(credential);
        await ReadQueuedAsync(guest, context.Token);
        MatchmakingEvent hostEvent = await ReadNextEventAsync(host, context.Token);
        MatchmakingEvent guestEvent = await ReadNextEventAsync(guest, context.Token);

        // Assert
        Assert.AreEqual(0, hostEvent.MatchCountdownStarted?.OpponentAvatarId);
        Assert.AreEqual(3, guestEvent.MatchCountdownStarted?.OpponentAvatarId);
    }

    [TestMethod]
    public async Task SearchPublicMatch_PlayerLeavesCountdown_NotifiesCancellationAndRequeueAsync()
    {
        // Arrange
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync();
        await using SearchPair pair = await context.OpenPairAsync();

        // Act
        pair.Black.Dispose();
        MatchmakingEvent cancelled = await ReadNextEventAsync(pair.White, context.Token);
        MatchmakingEvent requeued = await ReadNextEventAsync(pair.White, context.Token);

        // Assert
        CollectionAssert.AreEqual(new[]
        {
            MatchmakingEvent.EventOneofCase.MatchCountdownCancelled,
            MatchmakingEvent.EventOneofCase.SearchQueued
        }, new[] { cancelled.EventCase, requeued.EventCase });
    }

    [TestMethod]
    public async Task SearchPublicMatch_RequeuedPlayer_FindsAnotherOpponentAsync()
    {
        // Arrange
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync();
        await using SearchPair pair = await context.OpenPairAsync();
        pair.Black.Dispose();
        await ReadNextEventAsync(pair.White, context.Token);
        await ReadNextEventAsync(pair.White, context.Token);
        string nextCredential = await context.CreateGuestAsync("Guest-Next");

        // Act
        using AsyncServerStreamingCall<MatchmakingEvent> next = context.Search(nextCredential);
        await ReadNextEventAsync(next, context.Token);
        MatchmakingEvent remainingCountdown = await ReadNextEventAsync(pair.White, context.Token);
        MatchmakingEvent nextCountdown = await ReadNextEventAsync(next, context.Token);

        // Assert
        Assert.AreEqual("Guest-Next", remainingCountdown.MatchCountdownStarted?.OpponentName);
        Assert.AreEqual("Guest-White", nextCountdown.MatchCountdownStarted?.OpponentName);
    }

    [TestMethod]
    public async Task SearchPublicMatch_BothPlayersConfirm_ReturnsSamePreparedGameToBothAsync()
    {
        // Arrange
        ControlledPublicGameLifecycleService lifecycle = CreateSuccessfulLifecycle();
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync(
            lifecycle, new AdvancingMatchmakingTimeProvider());
        await using SearchPair pair = await context.OpenPairAsync();

        // Act
        MatchmakingEvent blackPrepared = await ReadNextEventAsync(pair.Black, context.Token);
        MatchmakingEvent whitePrepared = await ReadNextEventAsync(pair.White, context.Token);
        ConfirmBothPlayers(lifecycle);
        MatchmakingEvent blackStarted = await ReadNextEventAsync(pair.Black, context.Token);
        MatchmakingEvent whiteStarted = await ReadNextEventAsync(pair.White, context.Token);

        // Assert
        Assert.AreEqual(PreparedGameId, blackPrepared.PublicGamePrepared?.GameId);
        Assert.AreEqual(PreparedGameId, whitePrepared.PublicGamePrepared?.GameId);
        Assert.AreEqual(PreparedGameId, blackStarted.PublicGameStarted?.GameId);
        Assert.AreEqual(PreparedGameId, whiteStarted.PublicGameStarted?.GameId);
        Assert.AreEqual(1, lifecycle.CreationCount);
    }

    [TestMethod]
    [DataRow(true, "Guest-White")]
    [DataRow(false, "Guest-Black")]
    public async Task SearchPublicMatch_PairedPlayers_MapsCountdownAsync(
        bool firstPlayer, string opponentName)
    {
        // Arrange
        ManualTimeProvider time = new ManualTimeProvider();
        long expectedEnd = time.GetUtcNow().AddSeconds(PublicGameRules.CountdownSeconds)
            .ToUnixTimeMilliseconds();
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync(
            timeProvider: time);
        MatchmakingEvent expected = new MatchmakingEvent
        {
            MatchCountdownStarted = new MatchCountdownStarted
            {
                OpponentName = opponentName,
                CountdownEndsAtUnixMilliseconds = expectedEnd
            }
        };

        // Act
        await using SearchPair pair = await context.OpenPairAsync();
        MatchmakingEvent countdown = pair.WhiteCountdown;
        if (firstPlayer)
        {
            countdown = pair.BlackCountdown;
        }

        // Assert
        Assert.AreEqual(expected, countdown);
    }

    [TestMethod]
    [DataRow(true, "Guest-White", "Black")]
    [DataRow(false, "Guest-Black", "White")]
    public async Task SearchPublicMatch_GameStarted_MapsPlayerAndRulesAsync(
        bool firstPlayer, string opponentName, string stoneColor)
    {
        // Arrange
        ControlledPublicGameLifecycleService lifecycle = CreateSuccessfulLifecycle();
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync(
            lifecycle, new AdvancingMatchmakingTimeProvider());
        await using SearchPair pair = await context.OpenPairAsync();
        await ReadNextEventAsync(pair.Black, context.Token);
        await ReadNextEventAsync(pair.White, context.Token);
        MatchmakingEvent expected = new MatchmakingEvent
        {
            PublicGameStarted = new PublicGameStarted
            {
                GameId = PreparedGameId,
                OpponentName = opponentName,
                StoneColor = stoneColor,
                CaptureGoal = PublicGameRules.CaptureGoal,
                GameTimeSeconds = PublicGameRules.GameTimeSeconds,
                TurnTimeSeconds = PublicGameRules.TurnTimeSeconds
            }
        };
        AsyncServerStreamingCall<MatchmakingEvent> player = pair.White;
        if (firstPlayer)
        {
            player = pair.Black;
        }

        // Act
        ConfirmBothPlayers(lifecycle);
        MatchmakingEvent started = await ReadNextEventAsync(player, context.Token);

        // Assert
        Assert.AreEqual(expected, started);
    }

    [TestMethod]
    public async Task SearchPublicMatch_GameStarted_ClosesBothStreamsAsync()
    {
        // Arrange
        ControlledPublicGameLifecycleService lifecycle = CreateSuccessfulLifecycle();
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync(
            lifecycle, new AdvancingMatchmakingTimeProvider());
        await using SearchPair pair = await context.OpenPairAsync();
        await ReadNextEventAsync(pair.Black, context.Token);
        await ReadNextEventAsync(pair.White, context.Token);
        ConfirmBothPlayers(lifecycle);
        await ReadNextEventAsync(pair.Black, context.Token);
        await ReadNextEventAsync(pair.White, context.Token);

        // Act
        bool blackHasMore = await pair.Black.ResponseStream.MoveNext(context.Token);
        bool whiteHasMore = await pair.White.ResponseStream.MoveNext(context.Token);

        // Assert
        Assert.IsFalse(blackHasMore);
        Assert.IsFalse(whiteHasMore);
    }

    [TestMethod]
    public async Task SearchPublicMatch_AlreadySearching_ReturnsFailedPreconditionAsync()
    {
        // Arrange
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync();
        string credential = await context.CreateGuestAsync("Guest-Same");
        using AsyncServerStreamingCall<MatchmakingEvent> first = context.Search(credential);
        await ReadNextEventAsync(first, context.Token);

        // Act
        using AsyncServerStreamingCall<MatchmakingEvent> second = context.Search(credential);
        Task<bool> reading = second.ResponseStream.MoveNext(context.Token);

        // Assert
        RpcException failure = await Assert.ThrowsAsync<RpcException>(() => reading);
        Assert.AreEqual(StatusCode.FailedPrecondition, failure.StatusCode);
    }

    private static ControlledPublicGameLifecycleService CreateSuccessfulLifecycle()
    {
        ControlledPublicGameLifecycleService lifecycle = new ControlledPublicGameLifecycleService();
        lifecycle.Completion.SetResult(PreparedGameId);
        return lifecycle;
    }

    private static void ConfirmBothPlayers(ControlledPublicGameLifecycleService lifecycle)
    {
        lifecycle.Request!.Entry!.Complete(new PublicGameEntryResult(true,
            new GameConnectionPresence(true, true)));
    }


    private static async Task<WebApplication> StartServerAsync(
        IGameLifecycleService? lifecycle = null, TimeProvider? timeProvider = null,
        IAccountSanctionService? sanctions = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();
        builder.WebHost.ConfigureKestrel(ConfigureListener);
        builder.Services.AddGrpc();
        builder.Services.AddSingleton<TimeProvider>(timeProvider ?? new ManualTimeProvider());
        builder.Services.AddSingleton<GameOperationGate>();
        builder.Services.AddSingleton<IGameSessionRegistry, GameSessionRegistry>();
        builder.Services.AddSingleton<IGuestIdentityRegistry, GuestIdentityRegistry>();
        builder.Services.AddSingleton<InMemoryPublicMatchmakingQueue>();
        builder.Services.AddScoped<PublicMatchmakingService>();
        builder.Services.AddSingleton<ISessionService, TestRoomSessionService>();
        builder.Services.AddSingleton<IAccountSanctionService>(
            sanctions ?? new AllowAllAccountSanctionService());
        builder.Services.AddSingleton<IRoomInvitationNotifier, SessionConnectionRegistry>();
        builder.Services.AddSingleton<IRoomsService, RoomsService>();
        builder.Services.AddSingleton<IGameLifecycleService>(provider => lifecycle
            ?? new TestGameLifecycleService(provider.GetRequiredService<IRoomsService>()));

        WebApplication app = builder.Build();
        app.MapGrpcService<MatchmakingGrpcService>();
        bool started = false;
        try
        {
            await app.StartAsync();
            started = true;
            return app;
        }
        finally
        {
            if (!started)
            {
                await app.DisposeAsync();
            }
        }
    }

    private static void ConfigureListener(KestrelServerOptions options)
    {
        options.Listen(
            IPAddress.Loopback,
            DynamicPort,
            ConfigureHttp2Listener);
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
            { GuestCredentialHeader, credential }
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

    private static async Task ReadQueuedAsync(AsyncServerStreamingCall<MatchmakingEvent> call,
        CancellationToken cancellationToken)
    {
        MatchmakingEvent notification = await ReadNextEventAsync(call, cancellationToken);
        if (notification.EventCase != MatchmakingEvent.EventOneofCase.SearchQueued)
        {
            throw new InvalidOperationException(
                $"Expected SearchQueued; received {notification.EventCase}.");
        }
    }


    private sealed class MatchmakingTestContext : IAsyncDisposable
    {
        private readonly GrpcChannel _channel;
        private readonly CancellationTokenSource _timeout;

        private MatchmakingTestContext(WebApplication app)
        {
            App = app;
            _channel = GrpcChannel.ForAddress(app.Urls.Single());
            _timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TestTimeoutSeconds));
            Client = new AtariGo.Contracts.Matchmaking.MatchmakingClient(_channel);
        }

        public WebApplication App { get; }

        public AtariGo.Contracts.Matchmaking.MatchmakingClient Client { get; }

        public CancellationToken Token
        {
            get
            {
                return _timeout.Token;
            }
        }

        public static async Task<MatchmakingTestContext> StartAsync(
            IGameLifecycleService? lifecycle = null, TimeProvider? timeProvider = null)
        {
            WebApplication app = await StartServerAsync(lifecycle, timeProvider);
            bool created = false;
            try
            {
                MatchmakingTestContext context = new MatchmakingTestContext(app);
                created = true;
                return context;
            }
            finally
            {
                if (!created)
                {
                    await app.DisposeAsync();
                }
            }
        }

        public Task<string> CreateGuestAsync(string displayName)
        {
            return CreateGuestCredentialAsync(Client, displayName, Token);
        }

        public async Task RevokeGuestAsync(string credential)
        {
            await Client.RevokeGuestIdentityAsync(new RevokeGuestIdentityRequest(),
                new Metadata { { GuestCredentialHeader, credential } }, cancellationToken: Token);
        }

        public AsyncServerStreamingCall<MatchmakingEvent> Search(string credential)
        {
            return StartSearch(Client, credential, Token);
        }

        public async Task<SearchPair> OpenPairAsync()
        {
            SearchPair pair = new SearchPair(this);
            bool prepared = false;
            try
            {
                await pair.InitializeAsync();
                prepared = true;
                return pair;
            }
            finally
            {
                if (!prepared)
                {
                    await pair.DisposeAsync();
                }
            }
        }

        public async ValueTask DisposeAsync()
        {
            using GrpcChannel channel = _channel;
            using CancellationTokenSource timeout = _timeout;
            timeout.Cancel();
            await App.DisposeAsync();
        }
    }

    private sealed class SearchPair : IAsyncDisposable
    {
        private readonly MatchmakingTestContext _context;

        public SearchPair(MatchmakingTestContext context)
        {
            _context = context;
        }

        public AsyncServerStreamingCall<MatchmakingEvent> Black { get; private set; } = null!;

        public AsyncServerStreamingCall<MatchmakingEvent> White { get; private set; } = null!;

        public MatchmakingEvent BlackCountdown { get; private set; } = null!;

        public MatchmakingEvent WhiteCountdown { get; private set; } = null!;

        public async Task InitializeAsync()
        {
            string blackCredential = await _context.CreateGuestAsync("Guest-Black");
            string whiteCredential = await _context.CreateGuestAsync("Guest-White");
            Black = _context.Search(blackCredential);
            await ReadQueuedAsync(Black, _context.Token);
            White = _context.Search(whiteCredential);
            BlackCountdown = await ReadNextEventAsync(Black, _context.Token);
            await ReadQueuedAsync(White, _context.Token);
            WhiteCountdown = await ReadNextEventAsync(White, _context.Token);
        }

        public ValueTask DisposeAsync()
        {
            try
            {
                White?.Dispose();
            }
            finally
            {
                Black?.Dispose();
            }
            return ValueTask.CompletedTask;
        }
    }
}
