using Microsoft.Extensions.Logging;
using Grpc.Core;
using Grpc.Net.Client;
using AtariGo.Contracts;

namespace AtariGo.Server.Tests.Games;
public sealed partial class GameSessionClosureTests
{
    [TestMethod]
    [DataRow("HasBlackResponseStreamCurrent")]
    [DataRow("HasWhiteResponseStreamCurrent")]
    public async Task Connect_RepeatedSurrender_ProvidesExpectedValuesAsync(string observationName)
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
        GameSessionClientEvent surrender = await FinishGameAsync(black, white, timeout.Token);
        await black.RequestStream.WriteAsync(surrender);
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

        int accepted = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            {
            }

            if (message.StartsWith("Surrender accepted.", StringComparison.Ordinal))
            {
                accepted++;
            }
        }

        _ = (await host.Database.ReadAsync()).EndReason;
        List<object?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value is not null));
    }


    [TestMethod]
    [DataRow("RejectsMessageContainsPlayerKeyStringComparison")]
    [DataRow("RejectsMessageContainsGamePlayerIdStringComparison")]
    [DataRow("RejectsMessageContainsUserStringComparison")]
    [DataRow("RejectsMessageContainsGuestStringComparison")]
    [DataRow("RejectsHostBlackIdentityCredentialStringComparison")]
    [DataRow("RejectsHostWhiteIdentityCredentialStringComparison")]
    [DataRow("RejectsGuestIdToStringNStringComparison")]
    [DataRow("RejectsGuestIdToStringNStringComparison2")]
    [DataRow("RejectsGuestIdToStringDStringComparison")]
    [DataRow("RejectsGuestIdToStringDStringComparison2")]
    public async Task Connect_RepeatedSurrender_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, List<bool?>>
        {
            ["RejectsMessageContainsPlayerKeyStringComparison"] = new List<bool?>(),
            ["RejectsMessageContainsGamePlayerIdStringComparison"] = new List<bool?>(),
            ["RejectsMessageContainsUserStringComparison"] = new List<bool?>(),
            ["RejectsMessageContainsGuestStringComparison"] = new List<bool?>(),
            ["RejectsHostBlackIdentityCredentialStringComparison"] = new List<bool?>(),
            ["RejectsHostWhiteIdentityCredentialStringComparison"] = new List<bool?>(),
            ["RejectsGuestIdToStringNStringComparison"] = new List<bool?>(),
            ["RejectsGuestIdToStringNStringComparison2"] = new List<bool?>(),
            ["RejectsGuestIdToStringDStringComparison"] = new List<bool?>(),
            ["RejectsGuestIdToStringDStringComparison2"] = new List<bool?>()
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
        GameSessionClientEvent surrender = await FinishGameAsync(black, white, timeout.Token);
        await black.RequestStream.WriteAsync(surrender);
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

        int accepted = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            {
                observations["RejectsMessageContainsPlayerKeyStringComparison"].Add(
                    message.Contains("PlayerKey", StringComparison.Ordinal));
                observations["RejectsMessageContainsGamePlayerIdStringComparison"].Add(
                    message.Contains("GamePlayerId", StringComparison.Ordinal));
                observations["RejectsMessageContainsUserStringComparison"].Add(
                    message.Contains("user:", StringComparison.Ordinal));
                observations["RejectsMessageContainsGuestStringComparison"].Add(
                    message.Contains("guest:", StringComparison.Ordinal));
                observations["RejectsHostBlackIdentityCredentialStringComparison"].Add(
                    message.Contains(host.BlackIdentity.Credential, StringComparison.Ordinal));
                observations["RejectsHostWhiteIdentityCredentialStringComparison"].Add(
                    message.Contains(host.WhiteIdentity.Credential, StringComparison.Ordinal));
                observations["RejectsGuestIdToStringNStringComparison"].Add(
                    message.Contains(
                        host.BlackIdentity.Identity.GuestId.ToString("N"),
                        StringComparison.Ordinal));
                observations["RejectsGuestIdToStringNStringComparison2"].Add(
                    message.Contains(
                        host.WhiteIdentity.Identity.GuestId.ToString("N"),
                        StringComparison.Ordinal));
                observations["RejectsGuestIdToStringDStringComparison"].Add(
                    message.Contains(
                        host.BlackIdentity.Identity.GuestId.ToString("D"),
                        StringComparison.Ordinal));
                observations["RejectsGuestIdToStringDStringComparison2"].Add(
                    message.Contains(
                        host.WhiteIdentity.Identity.GuestId.ToString("D"),
                        StringComparison.Ordinal));
            }

            if (message.StartsWith("Surrender accepted.", StringComparison.Ordinal))
            {
                accepted++;
            }
        }

        _ = (await host.Database.ReadAsync()).EndReason;
        List<bool?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value == false));
    }


    [TestMethod]
    public async Task Connect_RepeatedSurrender_MatchesLevelAsync()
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
        GameSessionClientEvent surrender = await FinishGameAsync(black, white, timeout.Token);
        await black.RequestStream.WriteAsync(surrender);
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

        int accepted = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            {
            }

            if (message.StartsWith("Surrender accepted.", StringComparison.Ordinal))
            {
                Assert.AreEqual(LogLevel.Information, level);
                accepted++;
            }
        }

        _ = (await host.Database.ReadAsync()).EndReason;
    }


    [TestMethod]
    [DataRow("AcceptsContainsStoneColorBlackStringComparison")]
    [DataRow("AcceptsContainsWinnerWhiteStringComparison")]
    public async Task Connect_RepeatedSurrender_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, List<bool?>>
        {
            ["AcceptsContainsStoneColorBlackStringComparison"] = new List<bool?>(),
            ["AcceptsContainsWinnerWhiteStringComparison"] = new List<bool?>()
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
        GameSessionClientEvent surrender = await FinishGameAsync(black, white, timeout.Token);
        await black.RequestStream.WriteAsync(surrender);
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

        int accepted = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            {
            }

            if (message.StartsWith("Surrender accepted.", StringComparison.Ordinal))
            {
                observations["AcceptsContainsStoneColorBlackStringComparison"].Add(
                    message.Contains("StoneColor: Black", StringComparison.Ordinal));
                observations["AcceptsContainsWinnerWhiteStringComparison"].Add(
                    message.Contains("Winner: White", StringComparison.Ordinal));
                accepted++;
            }
        }

        _ = (await host.Database.ReadAsync()).EndReason;
        List<bool?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value == true));
    }


    [TestMethod]
    [DataRow("MatchesAccepted")]
    [DataRow("MatchesHostDatabaseReadAsyncEndReason")]
    public async Task Connect_RepeatedSurrender_MatchesExpectedValues5Async(string observationName)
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
        GameSessionClientEvent surrender = await FinishGameAsync(black, white, timeout.Token);
        await black.RequestStream.WriteAsync(surrender);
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

        int accepted = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            {
            }

            if (message.StartsWith("Surrender accepted.", StringComparison.Ordinal))
            {
                accepted++;
            }
        }

        observations["MatchesAccepted"] = ((object? )(1), (object? )(accepted));
        observations["MatchesHostDatabaseReadAsyncEndReason"] = (
            (object? )("Surrender"),
            (object? )((await host.Database.ReadAsync()).EndReason));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task Connect_InterruptedGame_HasWhiteResponseStreamCurrentAsync()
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
        await ReadStatusAsync(black.ResponseStream, "InProgress", timeout.Token);
        await ReadStatusAsync(white.ResponseStream, "InProgress", timeout.Token);
        black.Dispose();
        await logs.DisconnectWarning.WaitAsync(timeout.Token);
        host.Database.Time.Advance(TimeSpan.FromSeconds(30));
        await host.Coordinator.AdvanceAsync(host.Database.GameId, timeout.Token);
        await ReadStatusAsync(white.ResponseStream, "Completed", timeout.Token);
        await white.RequestStream.CompleteAsync();
        {
            while (await white.ResponseStream.MoveNext(timeout.Token))
            {
                Assert.IsNotNull(white.ResponseStream.Current);
            }
        }

        int warnings = 0;
        int finishes = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            {
            }

            if (level == LogLevel.Warning)
            {
                warnings++;
            }

            if (message.StartsWith("Game finished.", StringComparison.Ordinal))
            {
                finishes++;
            }
        }

        _ = (await host.Database.ReadAsync()).EndReason;
    }


    [TestMethod]
    [DataRow("RejectsMessageContainsPlayerKeyStringComparison")]
    [DataRow("RejectsMessageContainsGamePlayerIdStringComparison")]
    [DataRow("RejectsMessageContainsUserStringComparison")]
    [DataRow("RejectsMessageContainsGuestStringComparison")]
    [DataRow("RejectsHostBlackIdentityCredentialStringComparison")]
    [DataRow("RejectsHostWhiteIdentityCredentialStringComparison")]
    [DataRow("RejectsGuestIdToStringNStringComparison")]
    [DataRow("RejectsGuestIdToStringNStringComparison2")]
    [DataRow("RejectsGuestIdToStringDStringComparison")]
    [DataRow("RejectsGuestIdToStringDStringComparison2")]
    [DataRow("RejectsErrorReadingMessageStringComparison")]
    public async Task Connect_InterruptedGame_RejectsExpectedConditionsAsync(string observationName)
    {
        var observations = new Dictionary<string, List<bool?>>
        {
            ["RejectsMessageContainsPlayerKeyStringComparison"] = new List<bool?>(),
            ["RejectsMessageContainsGamePlayerIdStringComparison"] = new List<bool?>(),
            ["RejectsMessageContainsUserStringComparison"] = new List<bool?>(),
            ["RejectsMessageContainsGuestStringComparison"] = new List<bool?>(),
            ["RejectsHostBlackIdentityCredentialStringComparison"] = new List<bool?>(),
            ["RejectsHostWhiteIdentityCredentialStringComparison"] = new List<bool?>(),
            ["RejectsGuestIdToStringNStringComparison"] = new List<bool?>(),
            ["RejectsGuestIdToStringNStringComparison2"] = new List<bool?>(),
            ["RejectsGuestIdToStringDStringComparison"] = new List<bool?>(),
            ["RejectsGuestIdToStringDStringComparison2"] = new List<bool?>(),
            ["RejectsErrorReadingMessageStringComparison"] = new List<bool?>()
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
        await ReadStatusAsync(black.ResponseStream, "InProgress", timeout.Token);
        await ReadStatusAsync(white.ResponseStream, "InProgress", timeout.Token);
        black.Dispose();
        await logs.DisconnectWarning.WaitAsync(timeout.Token);
        host.Database.Time.Advance(TimeSpan.FromSeconds(30));
        await host.Coordinator.AdvanceAsync(host.Database.GameId, timeout.Token);
        await ReadStatusAsync(white.ResponseStream, "Completed", timeout.Token);
        await white.RequestStream.CompleteAsync();
        {
            while (await white.ResponseStream.MoveNext(timeout.Token))
            {
            }
        }

        int warnings = 0;
        int finishes = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            {
                observations["RejectsMessageContainsPlayerKeyStringComparison"].Add(
                    message.Contains("PlayerKey", StringComparison.Ordinal));
                observations["RejectsMessageContainsGamePlayerIdStringComparison"].Add(
                    message.Contains("GamePlayerId", StringComparison.Ordinal));
                observations["RejectsMessageContainsUserStringComparison"].Add(
                    message.Contains("user:", StringComparison.Ordinal));
                observations["RejectsMessageContainsGuestStringComparison"].Add(
                    message.Contains("guest:", StringComparison.Ordinal));
                observations["RejectsHostBlackIdentityCredentialStringComparison"].Add(
                    message.Contains(host.BlackIdentity.Credential, StringComparison.Ordinal));
                observations["RejectsHostWhiteIdentityCredentialStringComparison"].Add(
                    message.Contains(host.WhiteIdentity.Credential, StringComparison.Ordinal));
                observations["RejectsGuestIdToStringNStringComparison"].Add(
                    message.Contains(
                        host.BlackIdentity.Identity.GuestId.ToString("N"),
                        StringComparison.Ordinal));
                observations["RejectsGuestIdToStringNStringComparison2"].Add(
                    message.Contains(
                        host.WhiteIdentity.Identity.GuestId.ToString("N"),
                        StringComparison.Ordinal));
                observations["RejectsGuestIdToStringDStringComparison"].Add(
                    message.Contains(
                        host.BlackIdentity.Identity.GuestId.ToString("D"),
                        StringComparison.Ordinal));
                observations["RejectsGuestIdToStringDStringComparison2"].Add(
                    message.Contains(
                        host.WhiteIdentity.Identity.GuestId.ToString("D"),
                        StringComparison.Ordinal));
            }

            if (level == LogLevel.Warning)
            {
                warnings++;
            }

            if (message.StartsWith("Game finished.", StringComparison.Ordinal))
            {
                finishes++;
            }

            observations["RejectsErrorReadingMessageStringComparison"].Add(
                message.Contains("Error reading message", StringComparison.Ordinal));
        }

        _ = (await host.Database.ReadAsync()).EndReason;
        List<bool?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value == false));
    }


    [TestMethod]
    [DataRow("AcceptsContainsStoneColorBlackStringComparison")]
    [DataRow("AcceptsMessageContainsBlackReconnectDeadlineUtcStringComparison")]
    [DataRow("AcceptsMessageContainsDisconnectionTimeoutStringComparison")]
    [DataRow("AcceptsContainsWinnerWhiteStringComparison")]
    public async Task Connect_InterruptedGame_AcceptsExpectedConditionsAsync(string observationName)
    {
        var observations = new Dictionary<string, List<bool?>>
        {
            ["AcceptsContainsStoneColorBlackStringComparison"] = new List<bool?>(),
            ["AcceptsMessageContainsBlackReconnectDeadlineUtcStringComparison"] = new List<bool?>(),
            ["AcceptsMessageContainsDisconnectionTimeoutStringComparison"] = new List<bool?>(),
            ["AcceptsContainsWinnerWhiteStringComparison"] = new List<bool?>()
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
        await ReadStatusAsync(black.ResponseStream, "InProgress", timeout.Token);
        await ReadStatusAsync(white.ResponseStream, "InProgress", timeout.Token);
        black.Dispose();
        await logs.DisconnectWarning.WaitAsync(timeout.Token);
        host.Database.Time.Advance(TimeSpan.FromSeconds(30));
        await host.Coordinator.AdvanceAsync(host.Database.GameId, timeout.Token);
        await ReadStatusAsync(white.ResponseStream, "Completed", timeout.Token);
        await white.RequestStream.CompleteAsync();
        {
            while (await white.ResponseStream.MoveNext(timeout.Token))
            {
            }
        }

        int warnings = 0;
        int finishes = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            {
            }

            if (level == LogLevel.Warning)
            {
                observations["AcceptsContainsStoneColorBlackStringComparison"].Add(
                    message.Contains("StoneColor: Black", StringComparison.Ordinal));
                observations["AcceptsMessageContainsBlackReconnectDeadlineUtcStringComparison"].Add(
                    message.Contains("BlackReconnectDeadlineUtc:", StringComparison.Ordinal));
                warnings++;
            }

            if (message.StartsWith("Game finished.", StringComparison.Ordinal))
            {
                observations["AcceptsMessageContainsDisconnectionTimeoutStringComparison"].Add(
                    message.Contains("DisconnectionTimeout", StringComparison.Ordinal));
                observations["AcceptsContainsWinnerWhiteStringComparison"].Add(
                    message.Contains("Winner: White", StringComparison.Ordinal));
                finishes++;
            }
        }

        _ = (await host.Database.ReadAsync()).EndReason;
        List<bool?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value == true));
    }


    [TestMethod]
    public async Task Connect_InterruptedGame_OmitsExceptionAsync()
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
        await ReadStatusAsync(black.ResponseStream, "InProgress", timeout.Token);
        await ReadStatusAsync(white.ResponseStream, "InProgress", timeout.Token);
        black.Dispose();
        await logs.DisconnectWarning.WaitAsync(timeout.Token);
        host.Database.Time.Advance(TimeSpan.FromSeconds(30));
        await host.Coordinator.AdvanceAsync(host.Database.GameId, timeout.Token);
        await ReadStatusAsync(white.ResponseStream, "Completed", timeout.Token);
        await white.RequestStream.CompleteAsync();
        {
            while (await white.ResponseStream.MoveNext(timeout.Token))
            {
            }
        }

        int warnings = 0;
        int finishes = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            {
            }

            if (level == LogLevel.Warning)
            {
                Assert.IsNull(exception);
                warnings++;
            }

            if (message.StartsWith("Game finished.", StringComparison.Ordinal))
            {
                finishes++;
            }
        }

        _ = (await host.Database.ReadAsync()).EndReason;
    }


    [TestMethod]
    public async Task Connect_InterruptedGame_MatchesLevelAsync()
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
        await ReadStatusAsync(black.ResponseStream, "InProgress", timeout.Token);
        await ReadStatusAsync(white.ResponseStream, "InProgress", timeout.Token);
        black.Dispose();
        await logs.DisconnectWarning.WaitAsync(timeout.Token);
        host.Database.Time.Advance(TimeSpan.FromSeconds(30));
        await host.Coordinator.AdvanceAsync(host.Database.GameId, timeout.Token);
        await ReadStatusAsync(white.ResponseStream, "Completed", timeout.Token);
        await white.RequestStream.CompleteAsync();
        {
            while (await white.ResponseStream.MoveNext(timeout.Token))
            {
            }
        }

        int warnings = 0;
        int finishes = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            {
            }

            if (level == LogLevel.Warning)
            {
                warnings++;
            }

            if (message.StartsWith("Game finished.", StringComparison.Ordinal))
            {
                Assert.AreEqual(LogLevel.Information, level);
                finishes++;
            }
        }

        _ = (await host.Database.ReadAsync()).EndReason;
    }


    [TestMethod]
    [DataRow("MatchesWarnings")]
    [DataRow("MatchesFinishes")]
    [DataRow("MatchesHostDatabaseReadAsyncEndReason")]
    public async Task Connect_InterruptedGame_MatchesExpectedValues6Async(string observationName)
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
        await ReadStatusAsync(black.ResponseStream, "InProgress", timeout.Token);
        await ReadStatusAsync(white.ResponseStream, "InProgress", timeout.Token);
        black.Dispose();
        await logs.DisconnectWarning.WaitAsync(timeout.Token);
        host.Database.Time.Advance(TimeSpan.FromSeconds(30));
        await host.Coordinator.AdvanceAsync(host.Database.GameId, timeout.Token);
        await ReadStatusAsync(white.ResponseStream, "Completed", timeout.Token);
        await white.RequestStream.CompleteAsync();
        {
            while (await white.ResponseStream.MoveNext(timeout.Token))
            {
            }
        }

        int warnings = 0;
        int finishes = 0;
        foreach ((LogLevel level, string message, Exception? exception)in logs.Entries)
        {
            {
            }

            if (level == LogLevel.Warning)
            {
                warnings++;
            }

            if (message.StartsWith("Game finished.", StringComparison.Ordinal))
            {
                finishes++;
            }
        }

        observations["MatchesWarnings"] = ((object? )(1), (object? )(warnings));
        observations["MatchesFinishes"] = ((object? )(1), (object? )(finishes));
        observations["MatchesHostDatabaseReadAsyncEndReason"] = (
            (object? )("DisconnectionTimeout"),
            (object? )((await host.Database.ReadAsync()).EndReason));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }
}