using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Data;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Transport;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Support;

internal sealed class GameSessionActionTestContext : IAsyncDisposable
{
    private const int OperationTimeoutSeconds = 10;
    private readonly CancellationTokenSource _lifetime = new CancellationTokenSource(
        TimeSpan.FromSeconds(OperationTimeoutSeconds));
    private readonly List<AtariGoDbContext> _contexts = new List<AtariGoDbContext>();
    private readonly GuestIdentityRegistry _identities;
    private Task _blackCompletion = Task.CompletedTask;
    private Task _whiteCompletion = Task.CompletedTask;
    private Task _replacementCompletion = Task.CompletedTask;
    private IssuedGuestIdentity _blackIdentity = null!;
    private IssuedGuestIdentity _whiteIdentity = null!;
    private bool _blackFailureObserved;

    private GameSessionActionTestContext(GameplayTestDatabase database)
    {
        Database = database;
        _identities = new GuestIdentityRegistry(database.Time, database.Registry,
            NullLogger<GuestIdentityRegistry>.Instance);
    }

    public GameplayTestDatabase Database { get; }

    public CancellationToken Token => _lifetime.Token;

    public ControlledGameSessionTransport Black { get; } = new ControlledGameSessionTransport();

    public ControlledGameSessionTransport White { get; } = new ControlledGameSessionTransport();

    public ControlledGameSessionTransport Replacement { get; } =
        new ControlledGameSessionTransport();

    public GameSessionSnapshot BlackInitial { get; private set; } = null!;

    public GameSessionSnapshot WhiteInitial { get; private set; } = null!;

    public static async Task<GameSessionActionTestContext> CreateAsync(
        bool connectOpponent = true, GameWriteFailureInterceptor? interceptor = null)
    {
        GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(interceptor);
        GameSessionActionTestContext test = new GameSessionActionTestContext(database);
        try
        {
            await test.AssignIdentitiesAsync();
            test._blackCompletion = test.StartConnectionAsync(test.Black, test._blackIdentity);
            await test.SendJoinAsync(test.Black);
            test.BlackInitial = await test.ReadSnapshotAsync(test.Black,
                snapshot => snapshot.Status == GameRuntimeState.Waiting);
            if (connectOpponent)
            {
                await test.ConnectOpponentAsync();
            }
            return test;
        }
        catch
        {
            await test.DisposeAsync();
            throw;
        }
    }

    public async Task ConnectOpponentAsync(string expectedStatus = GameRuntimeState.Playing)
    {
        _whiteCompletion = StartConnectionAsync(White, _whiteIdentity);
        await SendJoinAsync(White);
        WhiteInitial = await ReadSnapshotAsync(White,
            snapshot => snapshot.Status == expectedStatus);
        BlackInitial = await ReadSnapshotAsync(Black,
            snapshot => snapshot.Status == expectedStatus);
    }

    public async Task CompleteRequestsAsync()
    {
        Black.CompleteRequests();
        White.CompleteRequests();
        await Task.WhenAll(_blackCompletion, _whiteCompletion, _replacementCompletion)
            .WaitAsync(Token);
    }

    public async Task CancelStreamsAsync()
    {
        await _lifetime.CancelAsync();
        await Task.WhenAll(ObserveCompletionAsync(_blackCompletion, _blackFailureObserved),
            ObserveCompletionAsync(_whiteCompletion, false),
            ObserveCompletionAsync(_replacementCompletion, false));
    }

    public Task<bool> RevokeBlackAsync()
    {
        return _identities.RevokeAsync(_blackIdentity.Credential);
    }

    public async Task ReconnectBlackAsync()
    {
        _replacementCompletion = StartConnectionAsync(Replacement, _blackIdentity);
        await SendJoinAsync(Replacement);
        await ReadSnapshotAsync(Replacement,
            snapshot => snapshot.Status == GameRuntimeState.Playing);
    }

    public async Task<GameSessionSnapshot> ReadSnapshotAsync(
        ControlledGameSessionTransport transport, Func<GameSessionSnapshot, bool> predicate)
    {
        GameSessionServerEvent serverEvent = await transport.ReadAsync(
            delivery => delivery.Snapshot is not null && predicate(delivery.Snapshot), Token);
        return serverEvent.Snapshot;
    }

    public async Task<GameActionResponse> ReadActionAsync(ControlledGameSessionTransport transport)
    {
        GameSessionServerEvent serverEvent = await transport.ReadAsync(
            delivery => delivery.ActionResult is not null, Token);
        return serverEvent.ActionResult;
    }

    public ValueTask SendMoveAsync(ControlledGameSessionTransport transport, long version,
        (int Row, int Column) position)
    {
        return transport.SendAsync(new GameSessionClientEvent
        {
            SubmitMove = new SubmitGameMove
            {
                ActionId = Guid.NewGuid().ToString("N"), ExpectedVersion = version,
                Row = position.Row, Column = position.Column
            }
        }, Token);
    }

    public async Task<GameSessionSnapshot> ConfirmTurnAsync(
        ControlledGameSessionTransport transport, GameSessionSnapshot pending)
    {
        await transport.SendAsync(new GameSessionClientEvent
        {
            AcknowledgeTurn = new AcknowledgeGameTurn { Version = pending.TurnConfirmationVersion }
        }, Token);
        return await ReadSnapshotAsync(transport,
            snapshot => snapshot.Version > pending.Version && !snapshot.TurnConfirmationPending);
    }

    public async Task<RpcException?> ReadBlackFailureAsync()
    {
        try
        {
            await _blackCompletion.WaitAsync(Token);
            return null;
        }
        catch (RpcException failure)
        {
            _blackFailureObserved = true;
            return failure;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _lifetime.CancelAsync();
        try
        {
            await Task.WhenAll(ObserveCompletionAsync(_blackCompletion, _blackFailureObserved),
                ObserveCompletionAsync(_whiteCompletion, false),
                ObserveCompletionAsync(_replacementCompletion, false));
        }
        finally
        {
            foreach (AtariGoDbContext context in _contexts)
            {
                await context.DisposeAsync();
            }
            await Database.DisposeAsync();
            _lifetime.Dispose();
        }
    }

    private async Task AssignIdentitiesAsync()
    {
        _blackIdentity = _identities.Create("Black player");
        _whiteIdentity = _identities.Create("White player");
        await using AtariGoDbContext context = Database.CreateContext();
        foreach (AtariGo.Server.Data.Entities.GamePlayer player in await context.GamePlayers
            .Where(player => player.GameId == Database.GameId).ToListAsync())
        {
            player.GuestIdentityId = player.StoneColor == DatabaseValues.StoneColors.Black
                ? _blackIdentity.Identity.GuestId : _whiteIdentity.Identity.GuestId;
        }
        await context.SaveChangesAsync();
    }

    private Task StartConnectionAsync(ControlledGameSessionTransport transport,
        IssuedGuestIdentity identity)
    {
        AtariGoDbContext context = Database.CreateContext();
        _contexts.Add(context);
        GameSessionGrpcService service = new GameSessionGrpcService(
            new GameSessionCatalog(context),
            Database.Coordinator, _identities, new TestRoomSessionService(),
            NullLogger<GameSessionGrpcService>.Instance);
        GameSessionTestCallContext call = new GameSessionTestCallContext(
            identity.Credential, Token);
        return RunConnectionAsync(service, transport, call);
    }

    private static async Task RunConnectionAsync(GameSessionGrpcService service,
        ControlledGameSessionTransport transport, GameSessionTestCallContext call)
    {
        try
        {
            await service.Connect(transport, transport, call);
        }
        finally
        {
            transport.CompleteResponses();
        }
    }

    private ValueTask SendJoinAsync(ControlledGameSessionTransport transport)
    {
        return transport.SendAsync(new GameSessionClientEvent
        {
            JoinGame = new JoinGame { GameId = Database.GameId }
        }, Token);
    }

    private async Task ObserveCompletionAsync(Task completion, bool failureObserved)
    {
        try
        {
            await completion.WaitAsync(TimeSpan.FromSeconds(OperationTimeoutSeconds));
        }
        catch (OperationCanceledException) when (Token.IsCancellationRequested)
        {
            return;
        }
        catch (RpcException) when (failureObserved)
        {
            return;
        }
    }
}
