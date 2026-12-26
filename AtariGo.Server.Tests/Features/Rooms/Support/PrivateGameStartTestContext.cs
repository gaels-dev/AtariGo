using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Tests.Features.Moderation.Support;
using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Tests.Features.Rooms.Support;

internal sealed class PrivateGameStartTestContext : IAsyncDisposable
{
    private PrivateGameStartTestContext(GameplayTestDatabase database)
    {
        Database = database;
        Context = database.CreateContext();
        Connections = new SessionConnectionRegistry();
        Rooms = new RoomsService(database.Time, Connections, NullLogger<RoomsService>.Instance);
        PrivateRoom created = Rooms.CreatePrivateRoom(new LobbyParticipant(1, "Host"),
            new LobbyConfiguration(5, 600, 30)).Room
            ?? throw new InvalidOperationException("The private test room was not created.");
        Room = Rooms.JoinRoom(new LobbyParticipant(2, "Opponent"),
            new RoomLocator(0, created.InvitationCode)).Room
            ?? throw new InvalidOperationException("The test opponent did not join.");
        StartRequest = new RoomStartRequest(Room.RoomId, Room.Version, Room.Host.UserId);
        ConfirmationService = new FailingRoomConfirmationService(Rooms);
    }

    public GameplayTestDatabase Database { get; }

    public AtariGoDbContext Context { get; }

    public SessionConnectionRegistry Connections { get; }

    public RoomsService Rooms { get; }

    public PrivateRoom Room { get; }

    public RoomStartRequest StartRequest { get; }

    public FailingRoomConfirmationService ConfirmationService { get; }

    public static async Task<PrivateGameStartTestContext> CreateAsync(
        DbCommandInterceptor? interceptor = null)
    {
        GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync(interceptor);
        PrivateGameStartTestContext context = new PrivateGameStartTestContext(database);
        bool prepared = false;
        try
        {
            await context.SeedPlayersAsync();
            prepared = true;
            return context;
        }
        finally
        {
            if (!prepared)
            {
                await context.DisposeAsync();
            }
        }
    }

    public GameLifecycleService CreateLifecycle(AtariGoDbContext dbContext)
    {
        return new GameLifecycleService(ConfirmationService, dbContext, Database.Time,
            new AllowAllAccountSanctionService(), Database.Registry);
    }

    public async Task<PrivateGameConfirmationException> SaveUnconfirmedGameAsync()
    {
        try
        {
            await CreateLifecycle(Context).StartGameAsync(StartRequest, CancellationToken.None);
        }
        catch (PrivateGameConfirmationException failure)
        {
            return failure;
        }
        throw new InvalidOperationException("The test room confirmation was expected to fail.");
    }

    public async Task<Game> ReadSavedGameAsync()
    {
        await using AtariGoDbContext verification = Database.CreateContext();
        return await verification.Games.AsNoTracking()
            .SingleAsync(game => game.GameType == "Private");
    }

    public async ValueTask DisposeAsync()
    {
        await using GameplayTestDatabase database = Database;
        using SessionConnectionRegistry connections = Connections;
        await Context.DisposeAsync();
    }

    private async Task SeedPlayersAsync()
    {
        DateTime now = Database.Time.GetUtcNow().UtcDateTime;
        Context.Users.AddRange(
            new User
            {
                UserId = 1, UserName = "Host", Email = "host@example.test",
                State = "Active", RegistrationDate = now
            },
            new User
            {
                UserId = 2, UserName = "Opponent", Email = "opponent@example.test",
                State = "Active", RegistrationDate = now
            });
        await Context.SaveChangesAsync();
    }
}
