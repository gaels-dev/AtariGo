using Microsoft.Extensions.Logging;
using Grpc.Core;
using Grpc.Net.Client;
using AtariGo.Contracts;

namespace AtariGo.Server.Tests.Games;
public sealed partial class GameSessionClosureTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task DisposeAsync_CancelledStreams_AcceptsLevelLogLevelErrorAsync(
        bool completedGame)
    {
        GameStreamLogProvider logs = new GameStreamLogProvider();
        await using (GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs))
        {
            using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
            using CancellationTokenSource timeout = new CancellationTokenSource(streamTimeout);
            GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
            using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
                Options(host.BlackIdentity.Credential, timeout.Token));
            using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
                Options(host.WhiteIdentity.Credential, timeout.Token));
            await JoinGameAsync(host.Database.GameId, black, white);
            if (completedGame)
            {
                await FinishGameAsync(black, white, timeout.Token);
            }
            else
            {
                await ReadStatusAsync(black.ResponseStream, "InProgress", timeout.Token);
                await ReadStatusAsync(white.ResponseStream, "InProgress", timeout.Token);
            }

            black.Dispose();
            white.Dispose();
        }

        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            Assert.IsTrue(level < LogLevel.Error, $"{message}{Environment.NewLine}{exception}");
        }

        int disconnections = logs.Entries.Count(
            entry => entry.Message.StartsWith(
                "Game stream disconnected.",
                StringComparison.Ordinal));
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task DisposeAsync_CancelledStreams_MatchesDisconnectionsAsync(bool completedGame)
    {
        GameStreamLogProvider logs = new GameStreamLogProvider();
        await using (GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs))
        {
            using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
            using CancellationTokenSource timeout = new CancellationTokenSource(streamTimeout);
            GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
            using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
                Options(host.BlackIdentity.Credential, timeout.Token));
            using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
                Options(host.WhiteIdentity.Credential, timeout.Token));
            await JoinGameAsync(host.Database.GameId, black, white);
            if (completedGame)
            {
                await FinishGameAsync(black, white, timeout.Token);
            }
            else
            {
                await ReadStatusAsync(black.ResponseStream, "InProgress", timeout.Token);
                await ReadStatusAsync(white.ResponseStream, "InProgress", timeout.Token);
            }

            black.Dispose();
            white.Dispose();
        }

        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
        }

        int disconnections = logs.Entries.Count(
            entry => entry.Message.StartsWith(
                "Game stream disconnected.",
                StringComparison.Ordinal));
        Assert.AreEqual(2, disconnections);
    }
}