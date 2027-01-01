using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Grpc.Core;

using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Transport;
using AtariGo.Server.Features.Matchmaking.Application;
using AtariGo.Server.Tests.Features.Games.Support;
using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Games.Transport;

[TestClass]
[TestCategory("Integration")]
public sealed partial class GameSessionGrpcServiceTests
{
    [TestMethod]
    public async Task Connect_StreamRevokedGuest_ReturnsUnauthenticatedAsync()
    {
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync();

        await test.RevokeBlackAsync();
        RpcException? failure = await test.ReadBlackFailureAsync();

        Assert.AreEqual(StatusCode.Unauthenticated, failure?.StatusCode);
    }

    [TestMethod]
    public async Task Connect_StreamReplacement_RejectsPreviousConnectionAsync()
    {
        await using GameSessionActionTestContext test =
            await GameSessionActionTestContext.CreateAsync();

        await test.ReconnectBlackAsync();
        RpcException? failure = await test.ReadBlackFailureAsync();

        Assert.AreEqual(StatusCode.AlreadyExists, failure?.StatusCode);
    }

    [TestMethod]
    public async Task Connect_StreamPairedFailure_PreservesPrimaryStatusAsync()
    {
        await using GameplayTestDatabase database = await GameplayTestDatabase.CreateAsync();
        using AtariGoDbContext context = database.CreateContext();
        GuestIdentityRegistry identities = new GuestIdentityRegistry(TimeProvider.System,
            database.Registry, NullLogger<GuestIdentityRegistry>.Instance);
        IssuedGuestIdentity identity = identities.Create("Black");
        await AssignGuestAsync(context, identity);
        GameSessionGrpcService service = CreateService(context, database, identities);
        GameSessionTestCallContext callContext = new GameSessionTestCallContext(
            identity.Credential);
        FailingGameSessionTransport transport = new FailingGameSessionTransport(
            database.GameId, new RpcException(new Status(StatusCode.InvalidArgument,
                "Invalid event.")))
        {
            WriteFailure = new IOException("Simulated paired write failure.")
        };

        RpcException? exception = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => service.Connect(transport, transport, callContext));

        Assert.AreEqual(StatusCode.InvalidArgument, exception?.StatusCode);
    }

    private static GameSessionGrpcService CreateService(AtariGoDbContext context,
        GameplayTestDatabase database, IGuestIdentityRegistry identities)
    {
        return new GameSessionGrpcService(new GameSessionCatalog(context), database.Coordinator,
            identities, new TestRoomSessionService(), NullLogger<GameSessionGrpcService>.Instance);
    }

    private static async Task AssignGuestAsync(AtariGoDbContext context,
        IssuedGuestIdentity identity)
    {
        GamePlayer player = await context.GamePlayers.SingleAsync(
            player => player.StoneColor == DatabaseValues.StoneColors.Black);
        player.GuestIdentityId = identity.Identity.GuestId;
        await context.SaveChangesAsync();
    }
}
