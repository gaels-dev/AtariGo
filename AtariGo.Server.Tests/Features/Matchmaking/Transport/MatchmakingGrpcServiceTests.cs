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
    public async Task
    SearchPublicMatch_CreationFails_ReturnsUnavailableToBlackPlayerAsync()
    {
        ControlledPublicGameLifecycleService lifecycle = new ControlledPublicGameLifecycleService();
        lifecycle.Completion.SetException(new DbUpdateException("PRIVATE_MATCH_VALUE"));
        await using MatchmakingTestContext context =
            await MatchmakingTestContext.StartAsync(lifecycle,
                new AdvancingMatchmakingTimeProvider());
        await using SearchPair pair = await context.OpenPairAsync();
        Task<bool> blackReading = pair.Black.ResponseStream.MoveNext(context.Token);
        Task<bool> whiteReading = pair.White.ResponseStream.MoveNext(context.Token);
        RpcException? blackFailure =
            await TestExceptionCapture.CaptureAsync<RpcException>(() => blackReading);
        await TestExceptionCapture.CaptureAsync<RpcException>(() => whiteReading);

        Assert.AreEqual(StatusCode.Unavailable, blackFailure?.StatusCode);
    }

    [TestMethod]
    public async Task
    SearchPublicMatch_CreationFails_ReturnsUnavailableToWhitePlayerAsync()
    {
        ControlledPublicGameLifecycleService lifecycle = new ControlledPublicGameLifecycleService();
        lifecycle.Completion.SetException(new DbUpdateException("PRIVATE_MATCH_VALUE"));
        await using MatchmakingTestContext context =
            await MatchmakingTestContext.StartAsync(lifecycle,
                new AdvancingMatchmakingTimeProvider());
        await using SearchPair pair = await context.OpenPairAsync();
        Task<bool> blackReading = pair.Black.ResponseStream.MoveNext(context.Token);
        Task<bool> whiteReading = pair.White.ResponseStream.MoveNext(context.Token);
        await TestExceptionCapture.CaptureAsync<RpcException>(() => blackReading);
        RpcException? whiteFailure =
            await TestExceptionCapture.CaptureAsync<RpcException>(() => whiteReading);

        Assert.AreEqual(StatusCode.Unavailable, whiteFailure?.StatusCode);
    }

    [TestMethod]
    public async Task SearchPublicMatch_PlayerLeavesCountdown_NotifiesCancellationAndRequeueAsync()
    {
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync();
        await using SearchPair pair = await context.OpenPairAsync();
        pair.Black.Dispose();
        MatchmakingEvent cancelled = await ReadNextEventAsync(pair.White, context.Token);
        MatchmakingEvent requeued = await ReadNextEventAsync(pair.White, context.Token);

        Assert.AreSequenceEqual(

            new[]
            {
                MatchmakingEvent.EventOneofCase.MatchCountdownCancelled,
                MatchmakingEvent.EventOneofCase.SearchQueued
            }, new[] { cancelled.EventCase, requeued.EventCase });
    }

    [TestMethod]
    public async Task SearchPublicMatch_RequeuedPlayer_ReturnsGuestNextOpponentNameAsync()
    {
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync();
        await using SearchPair pair = await context.OpenPairAsync();
        pair.Black.Dispose();
        await ReadNextEventAsync(pair.White, context.Token);
        await ReadNextEventAsync(pair.White, context.Token);
        string nextCredential = await context.CreateGuestAsync("Guest-Next");
        using AsyncServerStreamingCall<MatchmakingEvent> next = context.Search(nextCredential);
        await ReadNextEventAsync(next, context.Token);
        MatchmakingEvent remainingCountdown = await ReadNextEventAsync(pair.White, context.Token);
        MatchmakingEvent nextCountdown = await ReadNextEventAsync(next, context.Token);

        Assert.AreEqual("Guest-Next", remainingCountdown.MatchCountdownStarted?.OpponentName);
    }

    [TestMethod]
    public async Task SearchPublicMatch_RequeuedPlayer_ReturnsGuestWhiteOpponentNameAsync()
    {
        await using MatchmakingTestContext context = await MatchmakingTestContext.StartAsync();
        await using SearchPair pair = await context.OpenPairAsync();
        pair.Black.Dispose();
        await ReadNextEventAsync(pair.White, context.Token);
        await ReadNextEventAsync(pair.White, context.Token);
        string nextCredential = await context.CreateGuestAsync("Guest-Next");
        using AsyncServerStreamingCall<MatchmakingEvent> next = context.Search(nextCredential);
        await ReadNextEventAsync(next, context.Token);
        MatchmakingEvent remainingCountdown = await ReadNextEventAsync(pair.White, context.Token);
        MatchmakingEvent nextCountdown = await ReadNextEventAsync(next, context.Token);

        Assert.AreEqual("Guest-White", nextCountdown.MatchCountdownStarted?.OpponentName);
    }

    [TestMethod]
    public async Task SearchPublicMatch_BothPlayersConfirm_PreparesBlackPlayerAsync()
    {
        ControlledPublicGameLifecycleService lifecycle = CreateSuccessfulLifecycle();
        await using MatchmakingTestContext context =
            await MatchmakingTestContext.StartAsync(lifecycle,
                new AdvancingMatchmakingTimeProvider());
        await using SearchPair pair = await context.OpenPairAsync();
        MatchmakingEvent blackPrepared = await ReadNextEventAsync(pair.Black, context.Token);
        MatchmakingEvent whitePrepared = await ReadNextEventAsync(pair.White, context.Token);
        ConfirmBothPlayers(lifecycle);
        MatchmakingEvent blackStarted = await ReadNextEventAsync(pair.Black, context.Token);
        MatchmakingEvent whiteStarted = await ReadNextEventAsync(pair.White, context.Token);

        Assert.AreEqual(PreparedGameId, blackPrepared.PublicGamePrepared?.GameId);
    }

    [TestMethod]
    public async Task SearchPublicMatch_BothPlayersConfirm_PreparesWhitePlayerAsync()
    {
        ControlledPublicGameLifecycleService lifecycle = CreateSuccessfulLifecycle();
        await using MatchmakingTestContext context =
            await MatchmakingTestContext.StartAsync(lifecycle,
                new AdvancingMatchmakingTimeProvider());
        await using SearchPair pair = await context.OpenPairAsync();
        MatchmakingEvent blackPrepared = await ReadNextEventAsync(pair.Black, context.Token);
        MatchmakingEvent whitePrepared = await ReadNextEventAsync(pair.White, context.Token);
        ConfirmBothPlayers(lifecycle);
        MatchmakingEvent blackStarted = await ReadNextEventAsync(pair.Black, context.Token);
        MatchmakingEvent whiteStarted = await ReadNextEventAsync(pair.White, context.Token);

        Assert.AreEqual(PreparedGameId, whitePrepared.PublicGamePrepared?.GameId);
    }

    [TestMethod]
    [DataRow(true, "Guest-White", "Black")]
    [DataRow(false, "Guest-Black", "White")]
    public async Task SearchPublicMatch_GameStarted_MapsPlayerAndRulesAsync(
        bool firstPlayer, string opponentName, string stoneColor)
    {
        ControlledPublicGameLifecycleService lifecycle = CreateSuccessfulLifecycle();
        await using MatchmakingTestContext context =
            await MatchmakingTestContext.StartAsync(lifecycle,
            new AdvancingMatchmakingTimeProvider());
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

        ConfirmBothPlayers(lifecycle);
        MatchmakingEvent started = await ReadNextEventAsync(player, context.Token);

        Assert.AreEqual(expected, started);
    }

    [TestMethod]
    public async Task SearchPublicMatch_GameStarted_RejectsBlackHasMoreAsync()
    {
        ControlledPublicGameLifecycleService lifecycle = CreateSuccessfulLifecycle();
        await using MatchmakingTestContext context =
            await MatchmakingTestContext.StartAsync(lifecycle,
                new AdvancingMatchmakingTimeProvider());
        await using SearchPair pair = await context.OpenPairAsync();
        await ReadNextEventAsync(pair.Black, context.Token);
        await ReadNextEventAsync(pair.White, context.Token);
        ConfirmBothPlayers(lifecycle);
        await ReadNextEventAsync(pair.Black, context.Token);
        await ReadNextEventAsync(pair.White, context.Token);
        bool blackHasMore = await pair.Black.ResponseStream.MoveNext(context.Token);
        bool whiteHasMore = await pair.White.ResponseStream.MoveNext(context.Token);

        Assert.IsFalse(blackHasMore);
    }

    [TestMethod]
    public async Task SearchPublicMatch_GameStarted_RejectsWhiteHasMoreAsync()
    {
        ControlledPublicGameLifecycleService lifecycle = CreateSuccessfulLifecycle();
        await using MatchmakingTestContext context =
            await MatchmakingTestContext.StartAsync(lifecycle,
                new AdvancingMatchmakingTimeProvider());
        await using SearchPair pair = await context.OpenPairAsync();
        await ReadNextEventAsync(pair.Black, context.Token);
        await ReadNextEventAsync(pair.White, context.Token);
        ConfirmBothPlayers(lifecycle);
        await ReadNextEventAsync(pair.Black, context.Token);
        await ReadNextEventAsync(pair.White, context.Token);
        bool blackHasMore = await pair.Black.ResponseStream.MoveNext(context.Token);
        bool whiteHasMore = await pair.White.ResponseStream.MoveNext(context.Token);

        Assert.IsFalse(whiteHasMore);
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
