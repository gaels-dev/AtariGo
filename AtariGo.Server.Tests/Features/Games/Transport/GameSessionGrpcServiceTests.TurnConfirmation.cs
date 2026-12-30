using Grpc.Core;
using Grpc.Net.Client;

using AtariGo.Contracts;
using AtariGo.Server.Tests.Features.Games.Support;

namespace AtariGo.Server.Tests.Features.Games.Transport;

public sealed partial class GameSessionGrpcServiceTests
{
    private const int TurnConfirmationTestTimeoutSeconds = 15;

    [TestMethod]
    public async Task Connect_AcceptedMove_RequestsOpponentTurnConfirmationAsync()
    {
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync();
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(TurnConfirmationTestTimeoutSeconds));
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black =
            client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white =
            client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await black.RequestStream.WriteAsync(Join(host.Database.GameId));
        await white.RequestStream.WriteAsync(Join(host.Database.GameId));
        GameSessionSnapshot initial = await ReadSnapshotAsync(
            black.ResponseStream,
            "InProgress",
            timeout.Token);
        await ReadSnapshotAsync(white.ResponseStream, "InProgress", timeout.Token);
        await SendMoveAsync(black, initial.Version, (0, 1));
        GameSessionSnapshot pending = await ReadBoardAsync(white.ResponseStream, 2, timeout.Token);

        Assert.IsTrue(pending.TurnConfirmationPending);
    }
}
