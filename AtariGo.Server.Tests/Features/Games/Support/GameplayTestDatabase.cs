using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

using AtariGo.GameLogic.Models;
using AtariGo.GameLogic.Rules;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Persistence;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Tests.RoomInvitations;

namespace AtariGo.Server.Tests.Features.Games.Support;

internal sealed class GameplayTestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    private GameplayTestDatabase(SqliteConnection connection, ServiceProvider services)
    {
        _connection = connection;
        Services = services;
    }

    public ServiceProvider Services
    {
        get;
    }

    public ManualTimeProvider Time => Services.GetRequiredService<ManualTimeProvider>();

    public GameCoordinator Coordinator => Services.GetRequiredService<GameCoordinator>();

    public IGameSessionRegistry Registry => Services.GetRequiredService<IGameSessionRegistry>();

    public long GameId
    {
        get; private set;
    }

    public Guid BlackGuestId { get; } = Guid.NewGuid();

    public Guid WhiteGuestId { get; } = Guid.NewGuid();

    public static async Task<GameplayTestDatabase> CreateAsync(
        DbCommandInterceptor? interceptor = null)
    {
        SqliteConnectionStringBuilder connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = "AtariGoGameplay_" + Guid.NewGuid().ToString("N"),
            Mode = SqliteOpenMode.Memory,
            Cache = SqliteCacheMode.Shared,
            Pooling = false
        };
        SqliteConnection connection = CreateConnection(connectionString.ToString());
        await connection.OpenAsync();
        ServiceCollection services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<AtariGoDbContext>(
            _ => CreateContext(connection.ConnectionString, interceptor));
        services.AddSingleton<ManualTimeProvider>();
        services.AddSingleton<TimeProvider>(
            provider => provider.GetRequiredService<ManualTimeProvider>());
        services.AddSingleton<IGameSessionRegistry, GameSessionRegistry>();
        services.AddSingleton<GameRulesEngine>();
        services.AddSingleton<GameReplayService>();
        services.AddSingleton<GameOperationGate>();
        services.AddSingleton<GameCoordinator>();
        services.AddScoped<GameCommandService>();
        services.AddScoped<GameActionProcessor>();
        services.AddScoped<GamePersistenceService>();
        GameplayTestDatabase database = new GameplayTestDatabase(connection,
            services.BuildServiceProvider());
        await database.SeedAsync();
        return database;
    }

    public Task<GameSessionConnection> ConnectAsync(string color)
    {
        bool black = color == "Black";
        GameSessionParticipant blackPlayer = new GameSessionParticipant(
            GameSessionRules.CreateGuestKey(BlackGuestId), "Black player", "Black");
        GameSessionParticipant whitePlayer = new GameSessionParticipant(
            GameSessionRules.CreateGuestKey(WhiteGuestId), "White player", "White");
        return Coordinator.ConnectAsync(new GameSessionDefinition
        {
            GameId = GameId,
            CaptureGoal = 1,
            TurnTimeSeconds = 30,
            Player = black ? blackPlayer : whitePlayer,
            Opponent = black ? whitePlayer : blackPlayer
        }, CancellationToken.None);
    }

    public async Task<Game> ReadAsync()
    {
        using IServiceScope scope = Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<GamePersistenceService>()
            .LoadAsync(GameId, CancellationToken.None);
    }

    public async Task<GameRuntimeState> ReadProgressAsync()
    {
        using IServiceScope scope = Services.CreateScope();
        GamePersistenceService store = scope.ServiceProvider
            .GetRequiredService<GamePersistenceService>();
        Game game = await store.LoadAsync(GameId, CancellationToken.None);
        return await store.ReadAsync(game, CancellationToken.None);
    }

    public async Task<GameActionCommand> CreateMoveAsync(BoardPosition position)
    {
        Game progress = await ReadAsync();
        return new GameActionCommand
        {
            ActionId = Guid.NewGuid().ToString("N"),
            ExpectedVersion = progress.StateVersion,
            Row = position.Row,
            Column = position.Column
        };
    }

    public async Task AcknowledgeTurnAsync(GameSessionConnection connection)
    {
        Game game = await ReadAsync();
        GameRuntimeState? progress = Registry.GetProgress(GameId, game.StateVersion);
        if (progress?.PendingTurnVersion is long version)
        {
            await Coordinator.AcknowledgeTurnAsync(connection, version, CancellationToken.None);
        }
    }

    public AtariGoDbContext CreateContext()
    {
        return CreateContext(_connection.ConnectionString, null);
    }

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private static GameplayTestDbContext CreateContext(string connectionString,
        DbCommandInterceptor? interceptor)
    {
        DbContextOptionsBuilder<AtariGoDbContext> options =
            new DbContextOptionsBuilder<AtariGoDbContext>()
                .UseSqlite(CreateConnection(connectionString), contextOwnsConnection: true);
        if (interceptor is not null)
        {
            options.AddInterceptors(interceptor);
        }
        return new GameplayTestDbContext(options.Options);
    }

    private static SqliteConnection CreateConnection(string connectionString)
    {
        SqliteConnection connection = new SqliteConnection(connectionString);
        connection.CreateCollation("Latin1_General_100_CI_AI_SC",
            StringComparer.OrdinalIgnoreCase.Compare);
        connection.CreateFunction("sysutcdatetime", () => DateTime.UtcNow.ToString("O"));
        return connection;
    }

    private async Task SeedAsync()
    {
        using IServiceScope scope = Services.CreateScope();
        AtariGoDbContext context = scope.ServiceProvider.GetRequiredService<AtariGoDbContext>();
        await context.Database.EnsureCreatedAsync();
        DateTime now = Time.GetUtcNow().UtcDateTime;
        Game game = new Game
        {
            GameType = "Public",
            State = "InProgress",
            StartedAt = now,
            GameConfiguration = new GameConfiguration { CaptureGoal = 1, TurnTimeSeconds = 30 }
        };
        game.GamePlayers.Add(new GamePlayer
        {
            GuestIdentityId = BlackGuestId,
            GuestName = "Black player",
            StoneColor = "Black",
            TurnOrder = 1,
            JoinedAt = now,
            Result = "Pending"
        });
        game.GamePlayers.Add(new GamePlayer
        {
            GuestIdentityId = WhiteGuestId,
            GuestName = "White player",
            StoneColor = "White",
            TurnOrder = 2,
            JoinedAt = now,
            Result = "Pending"
        });
        game.State = GameRuntimeState.Waiting;
        context.Games.Add(game);
        await context.SaveChangesAsync();
        GameId = game.GameId;
        Registry.StoreProgress(GameId, GameRuntimeState.CreateInitial(1, now), game.StateVersion);
    }
}
