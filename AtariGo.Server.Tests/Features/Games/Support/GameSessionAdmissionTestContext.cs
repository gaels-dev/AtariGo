using System.Net;

using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Contracts;
using AtariGo.Server.Data;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Games.Transport;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Support;

internal sealed class GameSessionAdmissionTestContext : IDisposable
{
    public const string PeerAddress = "192.0.2.10";
    private const long GameId = 1;
    private readonly ServiceProvider _services;
    private readonly LoggerFactory _loggerFactory;
    private readonly AtariGoDbContext _database;
    private readonly GameCoordinator _coordinator;

    public GameSessionAdmissionTestContext(IGameSessionCatalog? catalog = null)
    {
        _services = new ServiceCollection().BuildServiceProvider();
        _loggerFactory = new LoggerFactory();
        _loggerFactory.AddProvider(Logs);
        _database = new AtariGoDbContext(new DbContextOptionsBuilder<AtariGoDbContext>().Options);
        GameOperationGate operations = new GameOperationGate();
        GameSessionRegistry registry = new GameSessionRegistry(TimeProvider.System, operations);
        _coordinator = new GameCoordinator(_services.GetRequiredService<IServiceScopeFactory>(),
            registry, operations, NullLogger<GameCoordinator>.Instance);
        GuestIdentityRegistry identities = new GuestIdentityRegistry(TimeProvider.System,
            registry, NullLogger<GuestIdentityRegistry>.Instance);
        Service = new GameSessionGrpcService(catalog ?? new GameSessionCatalog(_database),
            _coordinator,
            identities, new TestRoomSessionService(),
            _loggerFactory.CreateLogger<GameSessionGrpcService>());
        Call = new GameSessionTestCallContext("unused");
        Call.RequestHeaders.Clear();
        Call.RequestHeaders.Add("authorization", "Bearer host");
        DefaultHttpContext http = new DefaultHttpContext();
        http.Connection.RemoteIpAddress = IPAddress.Parse(PeerAddress);
        Call.UserState["TestHttpContext"] = http;
        Transport = new GameSessionAdmissionTransport(new GameSessionClientEvent
        {
            JoinGame = new JoinGame { GameId = GameId }
        });
    }

    public GameStreamLogProvider Logs { get; } = new GameStreamLogProvider();

    public GameSessionGrpcService Service { get; }

    public GameSessionTestCallContext Call { get; }

    public GameSessionAdmissionTransport Transport { get; }

    public void Dispose()
    {
        _coordinator.Dispose();
        _database.Dispose();
        _services.Dispose();
        _loggerFactory.Dispose();
        GC.SuppressFinalize(this);
    }
}
