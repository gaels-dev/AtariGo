using Microsoft.Extensions.Logging;
using Grpc.Core;
using Grpc.Net.Client;
using AtariGo.Contracts;

namespace AtariGo.Server.Tests.Games;
[TestClass]
[TestCategory("Integration")]
public sealed partial class GameSessionClosureTests
{
    private static readonly TimeSpan streamTimeout = TimeSpan.FromSeconds(30);

    [TestMethod]
    [DataRow("HasBlackResponseStreamCurrent")]
    [DataRow("HasWhiteResponseStreamCurrent")]
    public async Task Connect_CompletedGameAndRequestCompleted_ProvidesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, List<object?>>
        {
            ["HasBlackResponseStreamCurrent"] = new List<object?>(),
            ["HasWhiteResponseStreamCurrent"] = new List<object?>()
        };
        GameStreamLogProvider logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(streamTimeout);
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await JoinGameAsync(host.Database.GameId, black, white);
        await FinishGameAsync(black, white, timeout.Token);
        long version = (await host.Database.ReadAsync()).StateVersion;
        await black.RequestStream.CompleteAsync();
        {
            while (await black.ResponseStream.MoveNext(timeout.Token))
            {
                observations["HasBlackResponseStreamCurrent"].Add(black.ResponseStream.Current);
            }
        }

        await white.RequestStream.CompleteAsync();
        {
            while (await white.ResponseStream.MoveNext(timeout.Token))
            {
                observations["HasWhiteResponseStreamCurrent"].Add(white.ResponseStream.Current);
            }
        }

        _ = black.GetStatus().StatusCode;
        _ = white.GetStatus().StatusCode;
        _ = (await host.Database.ReadAsync()).StateVersion;
        int cleanClosures = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            if (message.StartsWith(
                "Completed game stream closed gracefully.",
                StringComparison.Ordinal))
            {
                cleanClosures++;
            }
        }

        List<object?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value is not null));
    }


    [TestMethod]
    [DataRow("MatchesBlackGetStatusStatusCode")]
    [DataRow("MatchesWhiteGetStatusStatusCode")]
    [DataRow("MatchesHostDatabaseReadAsyncStateVersion")]
    [DataRow("MatchesCleanClosures")]
    public async Task Connect_CompletedGameAndRequestCompleted_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        GameStreamLogProvider logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(streamTimeout);
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await JoinGameAsync(host.Database.GameId, black, white);
        await FinishGameAsync(black, white, timeout.Token);
        long version = (await host.Database.ReadAsync()).StateVersion;
        await black.RequestStream.CompleteAsync();
        {
            while (await black.ResponseStream.MoveNext(timeout.Token))
            {
            }
        }

        await white.RequestStream.CompleteAsync();
        {
            while (await white.ResponseStream.MoveNext(timeout.Token))
            {
            }
        }

        observations["MatchesBlackGetStatusStatusCode"] = (
            (object? )(StatusCode.OK),
            (object? )(black.GetStatus().StatusCode));
        observations["MatchesWhiteGetStatusStatusCode"] = (
            (object? )(StatusCode.OK),
            (object? )(white.GetStatus().StatusCode));
        observations["MatchesHostDatabaseReadAsyncStateVersion"] = (
            (object? )(version),
            (object? )((await host.Database.ReadAsync()).StateVersion));
        int cleanClosures = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            if (message.StartsWith(
                "Completed game stream closed gracefully.",
                StringComparison.Ordinal))
            {
                cleanClosures++;
            }
        }

        observations["MatchesCleanClosures"] = ((object? )(2), (object? )(cleanClosures));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task Connect_CompletedGameAndRequestCompleted_AcceptsLevelLogLevelWarningAsync()
    {
        GameStreamLogProvider logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(streamTimeout);
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await JoinGameAsync(host.Database.GameId, black, white);
        await FinishGameAsync(black, white, timeout.Token);
        long version = (await host.Database.ReadAsync()).StateVersion;
        await black.RequestStream.CompleteAsync();
        {
            while (await black.ResponseStream.MoveNext(timeout.Token))
            {
            }
        }

        await white.RequestStream.CompleteAsync();
        {
            while (await white.ResponseStream.MoveNext(timeout.Token))
            {
            }
        }

        _ = black.GetStatus().StatusCode;
        _ = white.GetStatus().StatusCode;
        _ = (await host.Database.ReadAsync()).StateVersion;
        int cleanClosures = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            Assert.IsTrue(level < LogLevel.Warning, message);
            if (message.StartsWith(
                "Completed game stream closed gracefully.",
                StringComparison.Ordinal))
            {
                cleanClosures++;
            }
        }
    }


    [TestMethod]
    public async Task Connect_CompletedGameAndRequestCompleted_OmitsExceptionAsync()
    {
        GameStreamLogProvider logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(streamTimeout);
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await JoinGameAsync(host.Database.GameId, black, white);
        await FinishGameAsync(black, white, timeout.Token);
        long version = (await host.Database.ReadAsync()).StateVersion;
        await black.RequestStream.CompleteAsync();
        {
            while (await black.ResponseStream.MoveNext(timeout.Token))
            {
            }
        }

        await white.RequestStream.CompleteAsync();
        {
            while (await white.ResponseStream.MoveNext(timeout.Token))
            {
            }
        }

        _ = black.GetStatus().StatusCode;
        _ = white.GetStatus().StatusCode;
        _ = (await host.Database.ReadAsync()).StateVersion;
        int cleanClosures = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            Assert.IsNull(exception, message);
            if (message.StartsWith(
                "Completed game stream closed gracefully.",
                StringComparison.Ordinal))
            {
                cleanClosures++;
            }
        }
    }


    [TestMethod]
    public async Task
        Connect_CompletedGameAndRequestCompleted_RejectsErrorReadingMessageStringComparisonAsync()
    {
        GameStreamLogProvider logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(streamTimeout);
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await JoinGameAsync(host.Database.GameId, black, white);
        await FinishGameAsync(black, white, timeout.Token);
        long version = (await host.Database.ReadAsync()).StateVersion;
        await black.RequestStream.CompleteAsync();
        {
            while (await black.ResponseStream.MoveNext(timeout.Token))
            {
            }
        }

        await white.RequestStream.CompleteAsync();
        {
            while (await white.ResponseStream.MoveNext(timeout.Token))
            {
            }
        }

        _ = black.GetStatus().StatusCode;
        _ = white.GetStatus().StatusCode;
        _ = (await host.Database.ReadAsync()).StateVersion;
        int cleanClosures = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            Assert.IsFalse(message.Contains("Error reading message", StringComparison.Ordinal));
            if (message.StartsWith(
                "Completed game stream closed gracefully.",
                StringComparison.Ordinal))
            {
                cleanClosures++;
            }
        }
    }


    [TestMethod]
    public async Task Connect_CompletedGameAndTransportAborted_HasWhiteResponseStreamCurrentAsync()
    {
        GameStreamLogProvider logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(streamTimeout);
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await JoinGameAsync(host.Database.GameId, black, white);
        await FinishGameAsync(black, white, timeout.Token);
        long version = (await host.Database.ReadAsync()).StateVersion;
        black.Dispose();
        await logs.DisconnectWarning.WaitAsync(timeout.Token);
        await white.RequestStream.CompleteAsync();
        {
            while (await white.ResponseStream.MoveNext(timeout.Token))
            {
                Assert.IsNotNull(white.ResponseStream.Current);
            }
        }

        _ = (await host.Database.ReadAsync()).StateVersion;
        _ = (await host.Database.ReadAsync()).State;
    }


    [TestMethod]
    [DataRow("MatchesHostDatabaseReadAsyncStateVersion")]
    [DataRow("MatchesHostDatabaseReadAsyncState")]
    public async Task Connect_CompletedGameAndTransportAborted_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        GameStreamLogProvider logs = new GameStreamLogProvider();
        await using GameplayGrpcTestHost host = await GameplayGrpcTestHost.StartAsync(logs);
        using GrpcChannel channel = GrpcChannel.ForAddress(host.Address);
        using CancellationTokenSource timeout = new CancellationTokenSource(streamTimeout);
        GameSession.GameSessionClient client = new GameSession.GameSessionClient(channel);
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black = client.Connect(
            Options(host.BlackIdentity.Credential, timeout.Token));
        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white = client.Connect(
            Options(host.WhiteIdentity.Credential, timeout.Token));
        await JoinGameAsync(host.Database.GameId, black, white);
        await FinishGameAsync(black, white, timeout.Token);
        long version = (await host.Database.ReadAsync()).StateVersion;
        black.Dispose();
        await logs.DisconnectWarning.WaitAsync(timeout.Token);
        await white.RequestStream.CompleteAsync();
        {
            while (await white.ResponseStream.MoveNext(timeout.Token))
            {
            }
        }

        observations["MatchesHostDatabaseReadAsyncStateVersion"] = (
            (object? )(version),
            (object? )((await host.Database.ReadAsync()).StateVersion));
        observations["MatchesHostDatabaseReadAsyncState"] = (
            (object? )("Completed"),
            (object? )((await host.Database.ReadAsync()).State));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static async Task JoinGameAsync(
        long gameId,
        AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black,
        AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white)
    {
        GameSessionClientEvent join = new GameSessionClientEvent
        {
            JoinGame = new JoinGame
            {
                GameId = gameId
            }
        };
        await black.RequestStream.WriteAsync(join);
        await white.RequestStream.WriteAsync(join);
    }


    private static async Task<GameSessionClientEvent> FinishGameAsync(
        AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> black,
        AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> white,
        CancellationToken cancellationToken)
    {
        await ReadStatusAsync(black.ResponseStream, "InProgress", cancellationToken);
        await ReadStatusAsync(white.ResponseStream, "InProgress", cancellationToken);
        GameSessionClientEvent surrender = new GameSessionClientEvent
        {
            Surrender = new SurrenderGame
            {
                ActionId = Guid.NewGuid().ToString("N")
            }
        };
        await black.RequestStream.WriteAsync(surrender);
        await ReadStatusAsync(black.ResponseStream, "Completed", cancellationToken);
        await ReadStatusAsync(white.ResponseStream, "Completed", cancellationToken);
        return surrender;
    }


    private static async Task ReadStatusAsync(
        IAsyncStreamReader<GameSessionServerEvent> reader,
        string status,
        CancellationToken cancellationToken)
    {
        while (await reader.MoveNext(cancellationToken))
        {
            if (reader.Current.Snapshot?.Status == status)
            {
                return;
            }
        }

        throw new InvalidOperationException("The expected game state was not received.");
    }


    private static CallOptions Options(string credential, CancellationToken cancellationToken)
    {
        Metadata headers = new Metadata
        {
            {
                "x-guest-credential",
                credential
            }
        };
        return new CallOptions(headers, cancellationToken: cancellationToken);
    }
}