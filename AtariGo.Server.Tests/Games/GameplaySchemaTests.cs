using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Grpc.Core;
using Grpc.Net.Client;
using AtariGo.Contracts;
using AtariGo.Contracts.Validation;
using AtariGo.Server.Configuration;
using AtariGo.Server.Data;

namespace AtariGo.Server.Tests.Games;
[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed class GameplaySchemaTests
{
    [TestMethod]
    public async Task
        Runtime_DatabaseRemoved_ThrowsAsyncGetTopPlayersRequestDeadlineRuntimeDatabaseRejectedDeaAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await database.DisposeAsync();
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await Assert.ThrowsAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                {
                    var runtimeStreamsRejectedHeaders = new Metadata
                    {
                        {
                            "authorization",
                            "Bearer runtime-probe"
                        }
                    };
                    DateTime runtimeStreamsRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    var runtimeStreamsRejectedMatchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
                        channel);
                    using AsyncServerStreamingCall<MatchmakingEvent> runtimeStreamsRejectedSearch = runtimeStreamsRejectedMatchmaking.SearchPublicMatch(
                        new SearchPublicMatchRequest(),
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    RpcException runtimeStreamsRejectedSearching = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedSearch.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedPresence = new Session.SessionClient(channel);
                    using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> runtimeStreamsRejectedSession = runtimeStreamsRejectedPresence.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedSession.RequestStream.WriteAsync(
                        new SessionClientEvent { ClientConnected = new ClientConnected() });
                    RpcException runtimeStreamsRejectedConnecting = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedSession.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedGames = new GameSession.GameSessionClient(channel);
                    using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> runtimeStreamsRejectedGame = runtimeStreamsRejectedGames.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedGame.RequestStream.WriteAsync(
                        new GameSessionClientEvent { JoinGame = new JoinGame { GameId = 1 } });
                    RpcException runtimeStreamsRejectedPlaying = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedGame.ResponseStream.MoveNext(
                            CancellationToken.None));
                    foreach (RpcException runtimeStreamsRejectedFailure in new[]
                    {
                        runtimeStreamsRejectedSearching,
                        runtimeStreamsRejectedConnecting,
                        runtimeStreamsRejectedPlaying
                    }

                    )
                    {
                    }
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
        }
    }


    [TestMethod]
    public async Task
        Runtime_DatabaseRemoved_ThrowsAsyncDoNotLogPassword9DeadlineRuntimeDatabaseRejectedDeadli2Async()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await database.DisposeAsync();
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await Assert.ThrowsAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                {
                    var runtimeStreamsRejectedHeaders = new Metadata
                    {
                        {
                            "authorization",
                            "Bearer runtime-probe"
                        }
                    };
                    DateTime runtimeStreamsRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    var runtimeStreamsRejectedMatchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
                        channel);
                    using AsyncServerStreamingCall<MatchmakingEvent> runtimeStreamsRejectedSearch = runtimeStreamsRejectedMatchmaking.SearchPublicMatch(
                        new SearchPublicMatchRequest(),
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    RpcException runtimeStreamsRejectedSearching = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedSearch.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedPresence = new Session.SessionClient(channel);
                    using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> runtimeStreamsRejectedSession = runtimeStreamsRejectedPresence.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedSession.RequestStream.WriteAsync(
                        new SessionClientEvent { ClientConnected = new ClientConnected() });
                    RpcException runtimeStreamsRejectedConnecting = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedSession.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedGames = new GameSession.GameSessionClient(channel);
                    using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> runtimeStreamsRejectedGame = runtimeStreamsRejectedGames.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedGame.RequestStream.WriteAsync(
                        new GameSessionClientEvent { JoinGame = new JoinGame { GameId = 1 } });
                    RpcException runtimeStreamsRejectedPlaying = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedGame.ResponseStream.MoveNext(
                            CancellationToken.None));
                    foreach (RpcException runtimeStreamsRejectedFailure in new[]
                    {
                        runtimeStreamsRejectedSearching,
                        runtimeStreamsRejectedConnecting,
                        runtimeStreamsRejectedPlaying
                    }

                    )
                    {
                    }
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
        }
    }


    [TestMethod]
    [DataRow("MatchesRuntimeDatabaseRejectedFailureStatusCode")]
    [DataRow("MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow("MatchesRuntimeDatabaseRejectedFailureStatusDetail")]
    [DataRow("MatchesRuntimeStreamsRejectedFailureStatusCode")]
    [DataRow("MatchesTrailersGetValueGrpcFailureCodesTrailerKey2")]
    [DataRow("MatchesRuntimeStreamsRejectedFailureStatusDetail")]
    public async Task Runtime_DatabaseRemoved_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, List<(object? Value0, object? Value1)>>
        {
            ["MatchesRuntimeDatabaseRejectedFailureStatusCode"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesRuntimeDatabaseRejectedFailureStatusDetail"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesRuntimeStreamsRejectedFailureStatusCode"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesTrailersGetValueGrpcFailureCodesTrailerKey2"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesRuntimeStreamsRejectedFailureStatusDetail"] = new List<(object? Value0, object? Value1)>(
                )
        };
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await database.DisposeAsync();
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                        observations["MatchesRuntimeDatabaseRejectedFailureStatusCode"].Add(
                            (
                                (object? )(StatusCode.Unavailable),
                                (object? )(runtimeDatabaseRejectedFailure.StatusCode)));
                        observations["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"].Add(
                            (
                                (object? )(GrpcFailureCodes.ServerUnavailable),
                                (object? )(runtimeDatabaseRejectedFailure.Trailers.GetValue(
                                    GrpcFailureCodes.TrailerKey))));
                        observations["MatchesRuntimeDatabaseRejectedFailureStatusDetail"].Add(
                            (
                                (object? )(DatabaseConnectionSettings.OperationFailureMessage),
                                (object? )(runtimeDatabaseRejectedFailure.Status.Detail)));
                    }
                }

                {
                    var runtimeStreamsRejectedHeaders = new Metadata
                    {
                        {
                            "authorization",
                            "Bearer runtime-probe"
                        }
                    };
                    DateTime runtimeStreamsRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    var runtimeStreamsRejectedMatchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
                        channel);
                    using AsyncServerStreamingCall<MatchmakingEvent> runtimeStreamsRejectedSearch = runtimeStreamsRejectedMatchmaking.SearchPublicMatch(
                        new SearchPublicMatchRequest(),
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    RpcException runtimeStreamsRejectedSearching = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedSearch.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedPresence = new Session.SessionClient(channel);
                    using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> runtimeStreamsRejectedSession = runtimeStreamsRejectedPresence.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedSession.RequestStream.WriteAsync(
                        new SessionClientEvent { ClientConnected = new ClientConnected() });
                    RpcException runtimeStreamsRejectedConnecting = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedSession.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedGames = new GameSession.GameSessionClient(channel);
                    using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> runtimeStreamsRejectedGame = runtimeStreamsRejectedGames.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedGame.RequestStream.WriteAsync(
                        new GameSessionClientEvent { JoinGame = new JoinGame { GameId = 1 } });
                    RpcException runtimeStreamsRejectedPlaying = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedGame.ResponseStream.MoveNext(
                            CancellationToken.None));
                    foreach (RpcException runtimeStreamsRejectedFailure in new[]
                    {
                        runtimeStreamsRejectedSearching,
                        runtimeStreamsRejectedConnecting,
                        runtimeStreamsRejectedPlaying
                    }

                    )
                    {
                        observations["MatchesRuntimeStreamsRejectedFailureStatusCode"].Add(
                            (
                                (object? )(StatusCode.Unavailable),
                                (object? )(runtimeStreamsRejectedFailure.StatusCode)));
                        observations["MatchesTrailersGetValueGrpcFailureCodesTrailerKey2"].Add(
                            (
                                (object? )(GrpcFailureCodes.ServerUnavailable),
                                (object? )(runtimeStreamsRejectedFailure.Trailers.GetValue(
                                    GrpcFailureCodes.TrailerKey))));
                        observations["MatchesRuntimeStreamsRejectedFailureStatusDetail"].Add(
                            (
                                (object? )(DatabaseConnectionSettings.OperationFailureMessage),
                                (object? )(runtimeStreamsRejectedFailure.Status.Detail)));
                    }
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
        }

        List<object?> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<object?> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    public async Task
        Runtime_DatabaseRemoved_ThrowsAsyncResponseStreamMoveNextCancellationTokenNone4Async()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await database.DisposeAsync();
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                {
                    var runtimeStreamsRejectedHeaders = new Metadata
                    {
                        {
                            "authorization",
                            "Bearer runtime-probe"
                        }
                    };
                    DateTime runtimeStreamsRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    var runtimeStreamsRejectedMatchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
                        channel);
                    using AsyncServerStreamingCall<MatchmakingEvent> runtimeStreamsRejectedSearch = runtimeStreamsRejectedMatchmaking.SearchPublicMatch(
                        new SearchPublicMatchRequest(),
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    RpcException runtimeStreamsRejectedSearching = await Assert.ThrowsAsync<RpcException>(
                        () => runtimeStreamsRejectedSearch.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedPresence = new Session.SessionClient(channel);
                    using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> runtimeStreamsRejectedSession = runtimeStreamsRejectedPresence.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedSession.RequestStream.WriteAsync(
                        new SessionClientEvent { ClientConnected = new ClientConnected() });
                    RpcException runtimeStreamsRejectedConnecting = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedSession.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedGames = new GameSession.GameSessionClient(channel);
                    using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> runtimeStreamsRejectedGame = runtimeStreamsRejectedGames.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedGame.RequestStream.WriteAsync(
                        new GameSessionClientEvent { JoinGame = new JoinGame { GameId = 1 } });
                    RpcException runtimeStreamsRejectedPlaying = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedGame.ResponseStream.MoveNext(
                            CancellationToken.None));
                    foreach (RpcException runtimeStreamsRejectedFailure in new[]
                    {
                        runtimeStreamsRejectedSearching,
                        runtimeStreamsRejectedConnecting,
                        runtimeStreamsRejectedPlaying
                    }

                    )
                    {
                    }
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
        }
    }


    [TestMethod]
    public async Task
        Runtime_DatabaseRemoved_ThrowsAsyncResponseStreamMoveNextCancellationTokenNone5Async()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await database.DisposeAsync();
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                {
                    var runtimeStreamsRejectedHeaders = new Metadata
                    {
                        {
                            "authorization",
                            "Bearer runtime-probe"
                        }
                    };
                    DateTime runtimeStreamsRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    var runtimeStreamsRejectedMatchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
                        channel);
                    using AsyncServerStreamingCall<MatchmakingEvent> runtimeStreamsRejectedSearch = runtimeStreamsRejectedMatchmaking.SearchPublicMatch(
                        new SearchPublicMatchRequest(),
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    RpcException runtimeStreamsRejectedSearching = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedSearch.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedPresence = new Session.SessionClient(channel);
                    using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> runtimeStreamsRejectedSession = runtimeStreamsRejectedPresence.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedSession.RequestStream.WriteAsync(
                        new SessionClientEvent { ClientConnected = new ClientConnected() });
                    RpcException runtimeStreamsRejectedConnecting = await Assert.ThrowsAsync<RpcException>(
                        () => runtimeStreamsRejectedSession.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedGames = new GameSession.GameSessionClient(channel);
                    using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> runtimeStreamsRejectedGame = runtimeStreamsRejectedGames.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedGame.RequestStream.WriteAsync(
                        new GameSessionClientEvent { JoinGame = new JoinGame { GameId = 1 } });
                    RpcException runtimeStreamsRejectedPlaying = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedGame.ResponseStream.MoveNext(
                            CancellationToken.None));
                    foreach (RpcException runtimeStreamsRejectedFailure in new[]
                    {
                        runtimeStreamsRejectedSearching,
                        runtimeStreamsRejectedConnecting,
                        runtimeStreamsRejectedPlaying
                    }

                    )
                    {
                    }
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
        }
    }


    [TestMethod]
    public async Task
        Runtime_DatabaseRemoved_ThrowsAsyncResponseStreamMoveNextCancellationTokenNone6Async()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await database.DisposeAsync();
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                {
                    var runtimeStreamsRejectedHeaders = new Metadata
                    {
                        {
                            "authorization",
                            "Bearer runtime-probe"
                        }
                    };
                    DateTime runtimeStreamsRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    var runtimeStreamsRejectedMatchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
                        channel);
                    using AsyncServerStreamingCall<MatchmakingEvent> runtimeStreamsRejectedSearch = runtimeStreamsRejectedMatchmaking.SearchPublicMatch(
                        new SearchPublicMatchRequest(),
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    RpcException runtimeStreamsRejectedSearching = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedSearch.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedPresence = new Session.SessionClient(channel);
                    using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> runtimeStreamsRejectedSession = runtimeStreamsRejectedPresence.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedSession.RequestStream.WriteAsync(
                        new SessionClientEvent { ClientConnected = new ClientConnected() });
                    RpcException runtimeStreamsRejectedConnecting = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedSession.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedGames = new GameSession.GameSessionClient(channel);
                    using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> runtimeStreamsRejectedGame = runtimeStreamsRejectedGames.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedGame.RequestStream.WriteAsync(
                        new GameSessionClientEvent { JoinGame = new JoinGame { GameId = 1 } });
                    RpcException runtimeStreamsRejectedPlaying = await Assert.ThrowsAsync<RpcException>(
                        () => runtimeStreamsRejectedGame.ResponseStream.MoveNext(
                            CancellationToken.None));
                    foreach (RpcException runtimeStreamsRejectedFailure in new[]
                    {
                        runtimeStreamsRejectedSearching,
                        runtimeStreamsRejectedConnecting,
                        runtimeStreamsRejectedPlaying
                    }

                    )
                    {
                    }
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
        }
    }


    [TestMethod]
    [DataRow("RejectsServerHasExited")]
    [DataRow("RejectsLogContainsDoNotLogPassword9StringComparison")]
    public async Task Runtime_DatabaseRemoved_RejectsExpectedConditionsAsync(string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await database.DisposeAsync();
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                {
                    var runtimeStreamsRejectedHeaders = new Metadata
                    {
                        {
                            "authorization",
                            "Bearer runtime-probe"
                        }
                    };
                    DateTime runtimeStreamsRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    var runtimeStreamsRejectedMatchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
                        channel);
                    using AsyncServerStreamingCall<MatchmakingEvent> runtimeStreamsRejectedSearch = runtimeStreamsRejectedMatchmaking.SearchPublicMatch(
                        new SearchPublicMatchRequest(),
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    RpcException runtimeStreamsRejectedSearching = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedSearch.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedPresence = new Session.SessionClient(channel);
                    using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> runtimeStreamsRejectedSession = runtimeStreamsRejectedPresence.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedSession.RequestStream.WriteAsync(
                        new SessionClientEvent { ClientConnected = new ClientConnected() });
                    RpcException runtimeStreamsRejectedConnecting = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedSession.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedGames = new GameSession.GameSessionClient(channel);
                    using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> runtimeStreamsRejectedGame = runtimeStreamsRejectedGames.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedGame.RequestStream.WriteAsync(
                        new GameSessionClientEvent { JoinGame = new JoinGame { GameId = 1 } });
                    RpcException runtimeStreamsRejectedPlaying = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedGame.ResponseStream.MoveNext(
                            CancellationToken.None));
                    foreach (RpcException runtimeStreamsRejectedFailure in new[]
                    {
                        runtimeStreamsRejectedSearching,
                        runtimeStreamsRejectedConnecting,
                        runtimeStreamsRejectedPlaying
                    }

                    )
                    {
                    }
                }

                observations["RejectsServerHasExited"] = server.HasExited;
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
            observations["RejectsLogContainsDoNotLogPassword9StringComparison"] = log.Contains(
                "DoNotLogPassword9",
                StringComparison.Ordinal);
        }

        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public async Task Runtime_DatabaseRemoved_AcceptsDatabaseOperationFailedStringComparisonAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await database.DisposeAsync();
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                {
                    var runtimeStreamsRejectedHeaders = new Metadata
                    {
                        {
                            "authorization",
                            "Bearer runtime-probe"
                        }
                    };
                    DateTime runtimeStreamsRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    var runtimeStreamsRejectedMatchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
                        channel);
                    using AsyncServerStreamingCall<MatchmakingEvent> runtimeStreamsRejectedSearch = runtimeStreamsRejectedMatchmaking.SearchPublicMatch(
                        new SearchPublicMatchRequest(),
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    RpcException runtimeStreamsRejectedSearching = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedSearch.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedPresence = new Session.SessionClient(channel);
                    using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> runtimeStreamsRejectedSession = runtimeStreamsRejectedPresence.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedSession.RequestStream.WriteAsync(
                        new SessionClientEvent { ClientConnected = new ClientConnected() });
                    RpcException runtimeStreamsRejectedConnecting = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedSession.ResponseStream.MoveNext(
                            CancellationToken.None));
                    var runtimeStreamsRejectedGames = new GameSession.GameSessionClient(channel);
                    using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> runtimeStreamsRejectedGame = runtimeStreamsRejectedGames.Connect(
                        runtimeStreamsRejectedHeaders,
                        runtimeStreamsRejectedDeadline);
                    await runtimeStreamsRejectedGame.RequestStream.WriteAsync(
                        new GameSessionClientEvent { JoinGame = new JoinGame { GameId = 1 } });
                    RpcException runtimeStreamsRejectedPlaying = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeStreamsRejectedGame.ResponseStream.MoveNext(
                            CancellationToken.None));
                    foreach (RpcException runtimeStreamsRejectedFailure in new[]
                    {
                        runtimeStreamsRejectedSearching,
                        runtimeStreamsRejectedConnecting,
                        runtimeStreamsRejectedPlaying
                    }

                    )
                    {
                    }
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
            Assert.IsTrue(log.Contains("Database operation failed", StringComparison.Ordinal));
        }
    }


    [TestMethod]
    public async Task
        Runtime_PermissionsRemoved_ThrowsAsyncGetTopPlayersRequestDeadlineRuntimeDatabaseRejectedDeaAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = "AtariGoRuntime_" + Guid.NewGuid().ToString("N");
        await ExecuteLoginSqlAsync(
            owner,
            "CREATE LOGIN {login} " + "WITH PASSWORD = 'IsolatedTestPassword9!', CHECK_POLICY = OFF; " + "CREATE USER {login} FOR LOGIN {login}; " + "ALTER ROLE db_datareader ADD MEMBER {login}; " + "ALTER ROLE db_datawriter ADD MEMBER {login};",
            login);
        try
        {
            {
                var runtimePermissionRecoverySettings = new SqlConnectionStringBuilder(
                    database.ConnectionString)
                {
                    IntegratedSecurity = false,
                    UserID = login,
                    Password = "IsolatedTestPassword9!"
                };
                await using AtariGoDbContext runtimePermissionRecoveryOwner = database.CreateContext(
                    );
                (
                    Process runtimePermissionRecoveryServer,
                    Uri runtimePermissionRecoveryAddress,
                    List<string> _) = await StartDatabaseServerAsync(
                        runtimePermissionRecoverySettings.ConnectionString);
                using (runtimePermissionRecoveryServer)
                {
                    Task<string> runtimePermissionRecoveryOutput = runtimePermissionRecoveryServer.StandardOutput.ReadToEndAsync(
                        );
                    try
                    {
                        using GrpcChannel runtimePermissionRecoveryChannel = GrpcChannel.ForAddress(
                            runtimePermissionRecoveryAddress);
                        await ExecuteLoginSqlAsync(
                            runtimePermissionRecoveryOwner,
                            "DENY SELECT, INSERT ON OBJECT::dbo.Profiles TO {login}",
                            login);
                        {
                            var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(
                                runtimePermissionRecoveryChannel);
                            var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                                runtimePermissionRecoveryChannel);
                            DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(
                                15);
                            RpcException runtimeDatabaseRejectedRead = await Assert.ThrowsAsync<RpcException>(
                                () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                                    new GetTopPlayersRequest(),
                                    deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                            RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                                () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                                    new RegisterAccountRequest {
                                        UserName = "RuntimePlayer",
                                        Email = "runtime@example.test",
                                        Password = "DoNotLogPassword9",
                                        PasswordConfirmation = "DoNotLogPassword9" },
                                    deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                            foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                            {
                                runtimeDatabaseRejectedRead,
                                runtimeDatabaseRejectedWrite
                            }

                            )
                            {
                            }
                        }

                        await ExecuteLoginSqlAsync(
                            runtimePermissionRecoveryOwner,
                            "REVOKE SELECT, INSERT ON OBJECT::dbo.Profiles FROM {login}",
                            login);
                        var runtimePermissionRecoveryRanking = new Leaderboard.LeaderboardClient(
                            runtimePermissionRecoveryChannel);
                        GetTopPlayersResponse runtimePermissionRecoveryRecovered = await runtimePermissionRecoveryRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest());
                    }
                    finally
                    {
                        if (!runtimePermissionRecoveryServer.HasExited)
                        {
                            runtimePermissionRecoveryServer.Kill();
                        }

                        await runtimePermissionRecoveryServer.WaitForExitAsync();
                    }

                    string runtimePermissionRecoveryLog = await runtimePermissionRecoveryOutput;
                }
            }
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteLoginSqlAsync(
                owner,
                "DROP USER IF EXISTS {login}; DROP LOGIN {login};",
                login);
        }
    }


    [TestMethod]
    public async Task
        Runtime_PermissionsRemoved_ThrowsAsyncDoNotLogPassword9DeadlineRuntimeDatabaseRejectedDeadli2Async()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = "AtariGoRuntime_" + Guid.NewGuid().ToString("N");
        await ExecuteLoginSqlAsync(
            owner,
            "CREATE LOGIN {login} " + "WITH PASSWORD = 'IsolatedTestPassword9!', CHECK_POLICY = OFF; " + "CREATE USER {login} FOR LOGIN {login}; " + "ALTER ROLE db_datareader ADD MEMBER {login}; " + "ALTER ROLE db_datawriter ADD MEMBER {login};",
            login);
        try
        {
            {
                var runtimePermissionRecoverySettings = new SqlConnectionStringBuilder(
                    database.ConnectionString)
                {
                    IntegratedSecurity = false,
                    UserID = login,
                    Password = "IsolatedTestPassword9!"
                };
                await using AtariGoDbContext runtimePermissionRecoveryOwner = database.CreateContext(
                    );
                (
                    Process runtimePermissionRecoveryServer,
                    Uri runtimePermissionRecoveryAddress,
                    List<string> _) = await StartDatabaseServerAsync(
                        runtimePermissionRecoverySettings.ConnectionString);
                using (runtimePermissionRecoveryServer)
                {
                    Task<string> runtimePermissionRecoveryOutput = runtimePermissionRecoveryServer.StandardOutput.ReadToEndAsync(
                        );
                    try
                    {
                        using GrpcChannel runtimePermissionRecoveryChannel = GrpcChannel.ForAddress(
                            runtimePermissionRecoveryAddress);
                        await ExecuteLoginSqlAsync(
                            runtimePermissionRecoveryOwner,
                            "DENY SELECT, INSERT ON OBJECT::dbo.Profiles TO {login}",
                            login);
                        {
                            var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(
                                runtimePermissionRecoveryChannel);
                            var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                                runtimePermissionRecoveryChannel);
                            DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(
                                15);
                            RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                                () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                                    new GetTopPlayersRequest(),
                                    deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                            RpcException runtimeDatabaseRejectedWrite = await Assert.ThrowsAsync<RpcException>(
                                () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                                    new RegisterAccountRequest {
                                        UserName = "RuntimePlayer",
                                        Email = "runtime@example.test",
                                        Password = "DoNotLogPassword9",
                                        PasswordConfirmation = "DoNotLogPassword9" },
                                    deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                            foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                            {
                                runtimeDatabaseRejectedRead,
                                runtimeDatabaseRejectedWrite
                            }

                            )
                            {
                            }
                        }

                        await ExecuteLoginSqlAsync(
                            runtimePermissionRecoveryOwner,
                            "REVOKE SELECT, INSERT ON OBJECT::dbo.Profiles FROM {login}",
                            login);
                        var runtimePermissionRecoveryRanking = new Leaderboard.LeaderboardClient(
                            runtimePermissionRecoveryChannel);
                        GetTopPlayersResponse runtimePermissionRecoveryRecovered = await runtimePermissionRecoveryRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest());
                    }
                    finally
                    {
                        if (!runtimePermissionRecoveryServer.HasExited)
                        {
                            runtimePermissionRecoveryServer.Kill();
                        }

                        await runtimePermissionRecoveryServer.WaitForExitAsync();
                    }

                    string runtimePermissionRecoveryLog = await runtimePermissionRecoveryOutput;
                }
            }
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteLoginSqlAsync(
                owner,
                "DROP USER IF EXISTS {login}; DROP LOGIN {login};",
                login);
        }
    }


    [TestMethod]
    [DataRow("MatchesRuntimeDatabaseRejectedFailureStatusCode")]
    [DataRow("MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow("MatchesRuntimeDatabaseRejectedFailureStatusDetail")]
    public async Task Runtime_PermissionsRemoved_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, List<(object? Value0, object? Value1)>>
        {
            ["MatchesRuntimeDatabaseRejectedFailureStatusCode"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesRuntimeDatabaseRejectedFailureStatusDetail"] = new List<(object? Value0, object? Value1)>(
                )
        };
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = "AtariGoRuntime_" + Guid.NewGuid().ToString("N");
        await ExecuteLoginSqlAsync(
            owner,
            "CREATE LOGIN {login} " + "WITH PASSWORD = 'IsolatedTestPassword9!', CHECK_POLICY = OFF; " + "CREATE USER {login} FOR LOGIN {login}; " + "ALTER ROLE db_datareader ADD MEMBER {login}; " + "ALTER ROLE db_datawriter ADD MEMBER {login};",
            login);
        try
        {
            {
                var runtimePermissionRecoverySettings = new SqlConnectionStringBuilder(
                    database.ConnectionString)
                {
                    IntegratedSecurity = false,
                    UserID = login,
                    Password = "IsolatedTestPassword9!"
                };
                await using AtariGoDbContext runtimePermissionRecoveryOwner = database.CreateContext(
                    );
                (
                    Process runtimePermissionRecoveryServer,
                    Uri runtimePermissionRecoveryAddress,
                    List<string> _) = await StartDatabaseServerAsync(
                        runtimePermissionRecoverySettings.ConnectionString);
                using (runtimePermissionRecoveryServer)
                {
                    Task<string> runtimePermissionRecoveryOutput = runtimePermissionRecoveryServer.StandardOutput.ReadToEndAsync(
                        );
                    try
                    {
                        using GrpcChannel runtimePermissionRecoveryChannel = GrpcChannel.ForAddress(
                            runtimePermissionRecoveryAddress);
                        await ExecuteLoginSqlAsync(
                            runtimePermissionRecoveryOwner,
                            "DENY SELECT, INSERT ON OBJECT::dbo.Profiles TO {login}",
                            login);
                        {
                            var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(
                                runtimePermissionRecoveryChannel);
                            var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                                runtimePermissionRecoveryChannel);
                            DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(
                                15);
                            RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                                () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                                    new GetTopPlayersRequest(),
                                    deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                            RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                                () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                                    new RegisterAccountRequest {
                                        UserName = "RuntimePlayer",
                                        Email = "runtime@example.test",
                                        Password = "DoNotLogPassword9",
                                        PasswordConfirmation = "DoNotLogPassword9" },
                                    deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                            foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                            {
                                runtimeDatabaseRejectedRead,
                                runtimeDatabaseRejectedWrite
                            }

                            )
                            {
                                observations["MatchesRuntimeDatabaseRejectedFailureStatusCode"].Add(
                                    (
                                        (object? )(StatusCode.Unavailable),
                                        (object? )(runtimeDatabaseRejectedFailure.StatusCode)));
                                observations["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"].Add(
                                    (
                                        (object? )(GrpcFailureCodes.ServerUnavailable),
                                        (object? )(runtimeDatabaseRejectedFailure.Trailers.GetValue(
                                            GrpcFailureCodes.TrailerKey))));
                                observations["MatchesRuntimeDatabaseRejectedFailureStatusDetail"].Add(
                                    (
                                        (object? )(DatabaseConnectionSettings.OperationFailureMessage),
                                        (object? )(runtimeDatabaseRejectedFailure.Status.Detail)));
                            }
                        }

                        await ExecuteLoginSqlAsync(
                            runtimePermissionRecoveryOwner,
                            "REVOKE SELECT, INSERT ON OBJECT::dbo.Profiles FROM {login}",
                            login);
                        var runtimePermissionRecoveryRanking = new Leaderboard.LeaderboardClient(
                            runtimePermissionRecoveryChannel);
                        GetTopPlayersResponse runtimePermissionRecoveryRecovered = await runtimePermissionRecoveryRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest());
                    }
                    finally
                    {
                        if (!runtimePermissionRecoveryServer.HasExited)
                        {
                            runtimePermissionRecoveryServer.Kill();
                        }

                        await runtimePermissionRecoveryServer.WaitForExitAsync();
                    }

                    string runtimePermissionRecoveryLog = await runtimePermissionRecoveryOutput;
                }
            }
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteLoginSqlAsync(
                owner,
                "DROP USER IF EXISTS {login}; DROP LOGIN {login};",
                login);
        }

        List<object?> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<object?> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    public async Task
        Runtime_PermissionsRemoved_MatchesRuntimePermissionRecoveryRecoveredEntriesCount4Async()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = "AtariGoRuntime_" + Guid.NewGuid().ToString("N");
        await ExecuteLoginSqlAsync(
            owner,
            "CREATE LOGIN {login} " + "WITH PASSWORD = 'IsolatedTestPassword9!', CHECK_POLICY = OFF; " + "CREATE USER {login} FOR LOGIN {login}; " + "ALTER ROLE db_datareader ADD MEMBER {login}; " + "ALTER ROLE db_datawriter ADD MEMBER {login};",
            login);
        try
        {
            {
                var runtimePermissionRecoverySettings = new SqlConnectionStringBuilder(
                    database.ConnectionString)
                {
                    IntegratedSecurity = false,
                    UserID = login,
                    Password = "IsolatedTestPassword9!"
                };
                await using AtariGoDbContext runtimePermissionRecoveryOwner = database.CreateContext(
                    );
                (
                    Process runtimePermissionRecoveryServer,
                    Uri runtimePermissionRecoveryAddress,
                    List<string> _) = await StartDatabaseServerAsync(
                        runtimePermissionRecoverySettings.ConnectionString);
                using (runtimePermissionRecoveryServer)
                {
                    Task<string> runtimePermissionRecoveryOutput = runtimePermissionRecoveryServer.StandardOutput.ReadToEndAsync(
                        );
                    try
                    {
                        using GrpcChannel runtimePermissionRecoveryChannel = GrpcChannel.ForAddress(
                            runtimePermissionRecoveryAddress);
                        await ExecuteLoginSqlAsync(
                            runtimePermissionRecoveryOwner,
                            "DENY SELECT, INSERT ON OBJECT::dbo.Profiles TO {login}",
                            login);
                        {
                            var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(
                                runtimePermissionRecoveryChannel);
                            var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                                runtimePermissionRecoveryChannel);
                            DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(
                                15);
                            RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                                () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                                    new GetTopPlayersRequest(),
                                    deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                            RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                                () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                                    new RegisterAccountRequest {
                                        UserName = "RuntimePlayer",
                                        Email = "runtime@example.test",
                                        Password = "DoNotLogPassword9",
                                        PasswordConfirmation = "DoNotLogPassword9" },
                                    deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                            foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                            {
                                runtimeDatabaseRejectedRead,
                                runtimeDatabaseRejectedWrite
                            }

                            )
                            {
                            }
                        }

                        await ExecuteLoginSqlAsync(
                            runtimePermissionRecoveryOwner,
                            "REVOKE SELECT, INSERT ON OBJECT::dbo.Profiles FROM {login}",
                            login);
                        var runtimePermissionRecoveryRanking = new Leaderboard.LeaderboardClient(
                            runtimePermissionRecoveryChannel);
                        GetTopPlayersResponse runtimePermissionRecoveryRecovered = await runtimePermissionRecoveryRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest());
                        Assert.AreEqual(0, runtimePermissionRecoveryRecovered.Entries.Count);
                    }
                    finally
                    {
                        if (!runtimePermissionRecoveryServer.HasExited)
                        {
                            runtimePermissionRecoveryServer.Kill();
                        }

                        await runtimePermissionRecoveryServer.WaitForExitAsync();
                    }

                    string runtimePermissionRecoveryLog = await runtimePermissionRecoveryOutput;
                }
            }
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteLoginSqlAsync(
                owner,
                "DROP USER IF EXISTS {login}; DROP LOGIN {login};",
                login);
        }
    }


    [TestMethod]
    [DataRow("RejectsRuntimePermissionRecoveryServerHasExited")]
    [DataRow("RejectsRuntimePermissionRecoveryLogContainsIsolatedTestPassword9S")]
    public async Task Runtime_PermissionsRemoved_RejectsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = "AtariGoRuntime_" + Guid.NewGuid().ToString("N");
        await ExecuteLoginSqlAsync(
            owner,
            "CREATE LOGIN {login} " + "WITH PASSWORD = 'IsolatedTestPassword9!', CHECK_POLICY = OFF; " + "CREATE USER {login} FOR LOGIN {login}; " + "ALTER ROLE db_datareader ADD MEMBER {login}; " + "ALTER ROLE db_datawriter ADD MEMBER {login};",
            login);
        try
        {
            {
                var runtimePermissionRecoverySettings = new SqlConnectionStringBuilder(
                    database.ConnectionString)
                {
                    IntegratedSecurity = false,
                    UserID = login,
                    Password = "IsolatedTestPassword9!"
                };
                await using AtariGoDbContext runtimePermissionRecoveryOwner = database.CreateContext(
                    );
                (
                    Process runtimePermissionRecoveryServer,
                    Uri runtimePermissionRecoveryAddress,
                    List<string> _) = await StartDatabaseServerAsync(
                        runtimePermissionRecoverySettings.ConnectionString);
                using (runtimePermissionRecoveryServer)
                {
                    Task<string> runtimePermissionRecoveryOutput = runtimePermissionRecoveryServer.StandardOutput.ReadToEndAsync(
                        );
                    try
                    {
                        using GrpcChannel runtimePermissionRecoveryChannel = GrpcChannel.ForAddress(
                            runtimePermissionRecoveryAddress);
                        await ExecuteLoginSqlAsync(
                            runtimePermissionRecoveryOwner,
                            "DENY SELECT, INSERT ON OBJECT::dbo.Profiles TO {login}",
                            login);
                        {
                            var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(
                                runtimePermissionRecoveryChannel);
                            var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                                runtimePermissionRecoveryChannel);
                            DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(
                                15);
                            RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                                () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                                    new GetTopPlayersRequest(),
                                    deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                            RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                                () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                                    new RegisterAccountRequest {
                                        UserName = "RuntimePlayer",
                                        Email = "runtime@example.test",
                                        Password = "DoNotLogPassword9",
                                        PasswordConfirmation = "DoNotLogPassword9" },
                                    deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                            foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                            {
                                runtimeDatabaseRejectedRead,
                                runtimeDatabaseRejectedWrite
                            }

                            )
                            {
                            }
                        }

                        await ExecuteLoginSqlAsync(
                            runtimePermissionRecoveryOwner,
                            "REVOKE SELECT, INSERT ON OBJECT::dbo.Profiles FROM {login}",
                            login);
                        var runtimePermissionRecoveryRanking = new Leaderboard.LeaderboardClient(
                            runtimePermissionRecoveryChannel);
                        GetTopPlayersResponse runtimePermissionRecoveryRecovered = await runtimePermissionRecoveryRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest());
                        observations["RejectsRuntimePermissionRecoveryServerHasExited"] = runtimePermissionRecoveryServer.HasExited;
                    }
                    finally
                    {
                        if (!runtimePermissionRecoveryServer.HasExited)
                        {
                            runtimePermissionRecoveryServer.Kill();
                        }

                        await runtimePermissionRecoveryServer.WaitForExitAsync();
                    }

                    string runtimePermissionRecoveryLog = await runtimePermissionRecoveryOutput;
                    observations["RejectsRuntimePermissionRecoveryLogContainsIsolatedTestPassword9S"] = runtimePermissionRecoveryLog.Contains(
                        "IsolatedTestPassword9!",
                        StringComparison.Ordinal);
                }
            }
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteLoginSqlAsync(
                owner,
                "DROP USER IF EXISTS {login}; DROP LOGIN {login};",
                login);
        }

        bool? actualObservation = observations[observationName];
        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    public async Task
        Runtime_PermissionsRemoved_AcceptsRequiredDatabasePermissionStringComparisonAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = "AtariGoRuntime_" + Guid.NewGuid().ToString("N");
        await ExecuteLoginSqlAsync(
            owner,
            "CREATE LOGIN {login} " + "WITH PASSWORD = 'IsolatedTestPassword9!', CHECK_POLICY = OFF; " + "CREATE USER {login} FOR LOGIN {login}; " + "ALTER ROLE db_datareader ADD MEMBER {login}; " + "ALTER ROLE db_datawriter ADD MEMBER {login};",
            login);
        try
        {
            {
                var runtimePermissionRecoverySettings = new SqlConnectionStringBuilder(
                    database.ConnectionString)
                {
                    IntegratedSecurity = false,
                    UserID = login,
                    Password = "IsolatedTestPassword9!"
                };
                await using AtariGoDbContext runtimePermissionRecoveryOwner = database.CreateContext(
                    );
                (
                    Process runtimePermissionRecoveryServer,
                    Uri runtimePermissionRecoveryAddress,
                    List<string> _) = await StartDatabaseServerAsync(
                        runtimePermissionRecoverySettings.ConnectionString);
                using (runtimePermissionRecoveryServer)
                {
                    Task<string> runtimePermissionRecoveryOutput = runtimePermissionRecoveryServer.StandardOutput.ReadToEndAsync(
                        );
                    try
                    {
                        using GrpcChannel runtimePermissionRecoveryChannel = GrpcChannel.ForAddress(
                            runtimePermissionRecoveryAddress);
                        await ExecuteLoginSqlAsync(
                            runtimePermissionRecoveryOwner,
                            "DENY SELECT, INSERT ON OBJECT::dbo.Profiles TO {login}",
                            login);
                        {
                            var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(
                                runtimePermissionRecoveryChannel);
                            var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                                runtimePermissionRecoveryChannel);
                            DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(
                                15);
                            RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                                () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                                    new GetTopPlayersRequest(),
                                    deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                            RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                                () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                                    new RegisterAccountRequest {
                                        UserName = "RuntimePlayer",
                                        Email = "runtime@example.test",
                                        Password = "DoNotLogPassword9",
                                        PasswordConfirmation = "DoNotLogPassword9" },
                                    deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                            foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                            {
                                runtimeDatabaseRejectedRead,
                                runtimeDatabaseRejectedWrite
                            }

                            )
                            {
                            }
                        }

                        await ExecuteLoginSqlAsync(
                            runtimePermissionRecoveryOwner,
                            "REVOKE SELECT, INSERT ON OBJECT::dbo.Profiles FROM {login}",
                            login);
                        var runtimePermissionRecoveryRanking = new Leaderboard.LeaderboardClient(
                            runtimePermissionRecoveryChannel);
                        GetTopPlayersResponse runtimePermissionRecoveryRecovered = await runtimePermissionRecoveryRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest());
                    }
                    finally
                    {
                        if (!runtimePermissionRecoveryServer.HasExited)
                        {
                            runtimePermissionRecoveryServer.Kill();
                        }

                        await runtimePermissionRecoveryServer.WaitForExitAsync();
                    }

                    string runtimePermissionRecoveryLog = await runtimePermissionRecoveryOutput;
                    Assert.IsTrue(
                        runtimePermissionRecoveryLog.Contains(
                            "lacks a required database permission",
                            StringComparison.Ordinal));
                }
            }
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteLoginSqlAsync(
                owner,
                "DROP USER IF EXISTS {login}; DROP LOGIN {login};",
                login);
        }
    }


    [TestMethod]
    [DataRow(
        "EXEC sp_rename 'dbo.Profiles', 'UnavailableProfiles'",
        "EXEC sp_rename 'dbo.UnavailableProfiles', 'Profiles'",
        208)]
    [DataRow(
        "ALTER TABLE dbo.Profiles DROP CONSTRAINT CK_Profiles_AvatarId; " + "ALTER TABLE dbo.Profiles DROP CONSTRAINT DF_Profiles_AvatarId; " + "EXEC sp_rename 'dbo.Profiles.AvatarId', 'UnavailableAvatar', 'COLUMN'",
        "EXEC sp_rename 'dbo.Profiles.UnavailableAvatar', 'AvatarId', 'COLUMN'; " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT CK_Profiles_AvatarId " + "CHECK (AvatarId BETWEEN 1 AND 20); " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR AvatarId",
        207)]
    public async Task
        Runtime_SchemaChanges_ThrowsAsyncGetTopPlayersRequestDeadlineRuntimeDatabaseRejectedDeaAsync(
        string breakSql,
        string repairSql,
        int sqlError)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await context.Database.ExecuteSqlRawAsync(breakSql);
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await Assert.ThrowsAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                foreach (string statement in repairSql.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    await context.Database.ExecuteSqlRawAsync(statement);
                }

                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                _ = await context.Users.CountAsync();
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
        }
    }


    [TestMethod]
    [DataRow(
        "EXEC sp_rename 'dbo.Profiles', 'UnavailableProfiles'",
        "EXEC sp_rename 'dbo.UnavailableProfiles', 'Profiles'",
        208)]
    [DataRow(
        "ALTER TABLE dbo.Profiles DROP CONSTRAINT CK_Profiles_AvatarId; " + "ALTER TABLE dbo.Profiles DROP CONSTRAINT DF_Profiles_AvatarId; " + "EXEC sp_rename 'dbo.Profiles.AvatarId', 'UnavailableAvatar', 'COLUMN'",
        "EXEC sp_rename 'dbo.Profiles.UnavailableAvatar', 'AvatarId', 'COLUMN'; " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT CK_Profiles_AvatarId " + "CHECK (AvatarId BETWEEN 1 AND 20); " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR AvatarId",
        207)]
    public async Task
        Runtime_SchemaChanges_ThrowsAsyncDoNotLogPassword9DeadlineRuntimeDatabaseRejectedDeadli2Async(
        string breakSql,
        string repairSql,
        int sqlError)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await context.Database.ExecuteSqlRawAsync(breakSql);
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await Assert.ThrowsAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                foreach (string statement in repairSql.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    await context.Database.ExecuteSqlRawAsync(statement);
                }

                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                _ = await context.Users.CountAsync();
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
        }
    }


    [TestMethod]
    [DataRow(
        "EXEC sp_rename 'dbo.Profiles', 'UnavailableProfiles'",
        "EXEC sp_rename 'dbo.UnavailableProfiles', 'Profiles'",
        208)]
    [DataRow(
        "ALTER TABLE dbo.Profiles DROP CONSTRAINT CK_Profiles_AvatarId; " + "ALTER TABLE dbo.Profiles DROP CONSTRAINT DF_Profiles_AvatarId; " + "EXEC sp_rename 'dbo.Profiles.AvatarId', 'UnavailableAvatar', 'COLUMN'",
        "EXEC sp_rename 'dbo.Profiles.UnavailableAvatar', 'AvatarId', 'COLUMN'; " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT CK_Profiles_AvatarId " + "CHECK (AvatarId BETWEEN 1 AND 20); " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR AvatarId",
        207)]
    public async Task Runtime_SchemaChanges_MatchesRuntimeDatabaseRejectedFailureStatusCodeAsync(
        string breakSql,
        string repairSql,
        int sqlError)
    {
        var expectedObservation = new List<object?>();
        var actualObservation = new List<object?>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await context.Database.ExecuteSqlRawAsync(breakSql);
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                        {
                            expectedObservation.Add((object? )(StatusCode.Unavailable));
                            actualObservation.Add(
                                (object? )(runtimeDatabaseRejectedFailure.StatusCode));
                        }

                        {
                        }
                    }
                }

                foreach (string statement in repairSql.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    await context.Database.ExecuteSqlRawAsync(statement);
                }

                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                _ = await context.Users.CountAsync();
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
        }

        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    [DataRow(
        "EXEC sp_rename 'dbo.Profiles', 'UnavailableProfiles'",
        "EXEC sp_rename 'dbo.UnavailableProfiles', 'Profiles'",
        208)]
    [DataRow(
        "ALTER TABLE dbo.Profiles DROP CONSTRAINT CK_Profiles_AvatarId; " + "ALTER TABLE dbo.Profiles DROP CONSTRAINT DF_Profiles_AvatarId; " + "EXEC sp_rename 'dbo.Profiles.AvatarId', 'UnavailableAvatar', 'COLUMN'",
        "EXEC sp_rename 'dbo.Profiles.UnavailableAvatar', 'AvatarId', 'COLUMN'; " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT CK_Profiles_AvatarId " + "CHECK (AvatarId BETWEEN 1 AND 20); " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR AvatarId",
        207)]
    public async Task Runtime_SchemaChanges_MatchesTrailersGetValueGrpcFailureCodesTrailerKeyAsync(
        string breakSql,
        string repairSql,
        int sqlError)
    {
        var expectedObservation = new List<object?>();
        var actualObservation = new List<object?>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await context.Database.ExecuteSqlRawAsync(breakSql);
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                        {
                            expectedObservation.Add((object? )(GrpcFailureCodes.ServerUnavailable));
                            actualObservation.Add(
                                (object? )(runtimeDatabaseRejectedFailure.Trailers.GetValue(
                                    GrpcFailureCodes.TrailerKey)));
                        }
                    }
                }

                foreach (string statement in repairSql.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    await context.Database.ExecuteSqlRawAsync(statement);
                }

                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                _ = await context.Users.CountAsync();
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
        }

        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    [DataRow(
        "EXEC sp_rename 'dbo.Profiles', 'UnavailableProfiles'",
        "EXEC sp_rename 'dbo.UnavailableProfiles', 'Profiles'",
        208)]
    [DataRow(
        "ALTER TABLE dbo.Profiles DROP CONSTRAINT CK_Profiles_AvatarId; " + "ALTER TABLE dbo.Profiles DROP CONSTRAINT DF_Profiles_AvatarId; " + "EXEC sp_rename 'dbo.Profiles.AvatarId', 'UnavailableAvatar', 'COLUMN'",
        "EXEC sp_rename 'dbo.Profiles.UnavailableAvatar', 'AvatarId', 'COLUMN'; " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT CK_Profiles_AvatarId " + "CHECK (AvatarId BETWEEN 1 AND 20); " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR AvatarId",
        207)]
    public async Task Runtime_SchemaChanges_MatchesRuntimeDatabaseRejectedFailureStatusDetailAsync(
        string breakSql,
        string repairSql,
        int sqlError)
    {
        var expectedObservation = new List<object?>();
        var actualObservation = new List<object?>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await context.Database.ExecuteSqlRawAsync(breakSql);
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                        {
                        }

                        {
                            expectedObservation.Add(
                                (object? )(DatabaseConnectionSettings.OperationFailureMessage));
                            actualObservation.Add(
                                (object? )(runtimeDatabaseRejectedFailure.Status.Detail));
                        }
                    }
                }

                foreach (string statement in repairSql.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    await context.Database.ExecuteSqlRawAsync(statement);
                }

                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                _ = await context.Users.CountAsync();
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
        }

        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    [DataRow(
        "EXEC sp_rename 'dbo.Profiles', 'UnavailableProfiles'",
        "EXEC sp_rename 'dbo.UnavailableProfiles', 'Profiles'",
        208)]
    [DataRow(
        "ALTER TABLE dbo.Profiles DROP CONSTRAINT CK_Profiles_AvatarId; " + "ALTER TABLE dbo.Profiles DROP CONSTRAINT DF_Profiles_AvatarId; " + "EXEC sp_rename 'dbo.Profiles.AvatarId', 'UnavailableAvatar', 'COLUMN'",
        "EXEC sp_rename 'dbo.Profiles.UnavailableAvatar', 'AvatarId', 'COLUMN'; " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT CK_Profiles_AvatarId " + "CHECK (AvatarId BETWEEN 1 AND 20); " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR AvatarId",
        207)]
    public async Task Runtime_SchemaChanges_MatchesRecoveredEntriesCountAsync(
        string breakSql,
        string repairSql,
        int sqlError)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await context.Database.ExecuteSqlRawAsync(breakSql);
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                foreach (string statement in repairSql.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    await context.Database.ExecuteSqlRawAsync(statement);
                }

                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                {
                    expectedObservation = (object? )(0);
                    actualObservation = (object? )(recovered.Entries.Count);
                }

                {
                    _ = await context.Users.CountAsync();
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(
        "EXEC sp_rename 'dbo.Profiles', 'UnavailableProfiles'",
        "EXEC sp_rename 'dbo.UnavailableProfiles', 'Profiles'",
        208)]
    [DataRow(
        "ALTER TABLE dbo.Profiles DROP CONSTRAINT CK_Profiles_AvatarId; " + "ALTER TABLE dbo.Profiles DROP CONSTRAINT DF_Profiles_AvatarId; " + "EXEC sp_rename 'dbo.Profiles.AvatarId', 'UnavailableAvatar', 'COLUMN'",
        "EXEC sp_rename 'dbo.Profiles.UnavailableAvatar', 'AvatarId', 'COLUMN'; " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT CK_Profiles_AvatarId " + "CHECK (AvatarId BETWEEN 1 AND 20); " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR AvatarId",
        207)]
    public async Task Runtime_SchemaChanges_MatchesContextUsersCountAsyncAsync(
        string breakSql,
        string repairSql,
        int sqlError)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await context.Database.ExecuteSqlRawAsync(breakSql);
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                foreach (string statement in repairSql.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    await context.Database.ExecuteSqlRawAsync(statement);
                }

                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                {
                    expectedObservation = (object? )(0);
                    actualObservation = (object? )(await context.Users.CountAsync());
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(
        "EXEC sp_rename 'dbo.Profiles', 'UnavailableProfiles'",
        "EXEC sp_rename 'dbo.UnavailableProfiles', 'Profiles'",
        208)]
    [DataRow(
        "ALTER TABLE dbo.Profiles DROP CONSTRAINT CK_Profiles_AvatarId; " + "ALTER TABLE dbo.Profiles DROP CONSTRAINT DF_Profiles_AvatarId; " + "EXEC sp_rename 'dbo.Profiles.AvatarId', 'UnavailableAvatar', 'COLUMN'",
        "EXEC sp_rename 'dbo.Profiles.UnavailableAvatar', 'AvatarId', 'COLUMN'; " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT CK_Profiles_AvatarId " + "CHECK (AvatarId BETWEEN 1 AND 20); " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR AvatarId",
        207)]
    public async Task Runtime_SchemaChanges_RejectsServerHasExitedAsync(
        string breakSql,
        string repairSql,
        int sqlError)
    {
        bool? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await context.Database.ExecuteSqlRawAsync(breakSql);
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                foreach (string statement in repairSql.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    await context.Database.ExecuteSqlRawAsync(statement);
                }

                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                _ = await context.Users.CountAsync();
                {
                    actualObservation = server.HasExited;
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
            {
            }
        }

        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    [DataRow(
        "EXEC sp_rename 'dbo.Profiles', 'UnavailableProfiles'",
        "EXEC sp_rename 'dbo.UnavailableProfiles', 'Profiles'",
        208)]
    [DataRow(
        "ALTER TABLE dbo.Profiles DROP CONSTRAINT CK_Profiles_AvatarId; " + "ALTER TABLE dbo.Profiles DROP CONSTRAINT DF_Profiles_AvatarId; " + "EXEC sp_rename 'dbo.Profiles.AvatarId', 'UnavailableAvatar', 'COLUMN'",
        "EXEC sp_rename 'dbo.Profiles.UnavailableAvatar', 'AvatarId', 'COLUMN'; " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT CK_Profiles_AvatarId " + "CHECK (AvatarId BETWEEN 1 AND 20); " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR AvatarId",
        207)]
    public async Task
        Runtime_SchemaChanges_RejectsLogContainsDoNotLogPassword9StringComparisonAsync(
        string breakSql,
        string repairSql,
        int sqlError)
    {
        bool? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await context.Database.ExecuteSqlRawAsync(breakSql);
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                foreach (string statement in repairSql.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    await context.Database.ExecuteSqlRawAsync(statement);
                }

                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                _ = await context.Users.CountAsync();
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
            {
                actualObservation = log.Contains("DoNotLogPassword9", StringComparison.Ordinal);
            }
        }

        Assert.IsFalse(actualObservation);
    }


    [TestMethod]
    [DataRow(
        "EXEC sp_rename 'dbo.Profiles', 'UnavailableProfiles'",
        "EXEC sp_rename 'dbo.UnavailableProfiles', 'Profiles'",
        208)]
    [DataRow(
        "ALTER TABLE dbo.Profiles DROP CONSTRAINT CK_Profiles_AvatarId; " + "ALTER TABLE dbo.Profiles DROP CONSTRAINT DF_Profiles_AvatarId; " + "EXEC sp_rename 'dbo.Profiles.AvatarId', 'UnavailableAvatar', 'COLUMN'",
        "EXEC sp_rename 'dbo.Profiles.UnavailableAvatar', 'AvatarId', 'COLUMN'; " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT CK_Profiles_AvatarId " + "CHECK (AvatarId BETWEEN 1 AND 20); " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR AvatarId",
        207)]
    public async Task Runtime_SchemaChanges_AcceptsDatabaseOperationFailedStringComparisonAsync(
        string breakSql,
        string repairSql,
        int sqlError)
    {
        bool? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await context.Database.ExecuteSqlRawAsync(breakSql);
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                foreach (string statement in repairSql.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    await context.Database.ExecuteSqlRawAsync(statement);
                }

                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                _ = await context.Users.CountAsync();
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
            {
                actualObservation = log.Contains(
                    "Database operation failed",
                    StringComparison.Ordinal);
            }

            {
            }

            {
            }

            {
            }
        }

        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow(
        "EXEC sp_rename 'dbo.Profiles', 'UnavailableProfiles'",
        "EXEC sp_rename 'dbo.UnavailableProfiles', 'Profiles'",
        208)]
    [DataRow(
        "ALTER TABLE dbo.Profiles DROP CONSTRAINT CK_Profiles_AvatarId; " + "ALTER TABLE dbo.Profiles DROP CONSTRAINT DF_Profiles_AvatarId; " + "EXEC sp_rename 'dbo.Profiles.AvatarId', 'UnavailableAvatar', 'COLUMN'",
        "EXEC sp_rename 'dbo.Profiles.UnavailableAvatar', 'AvatarId', 'COLUMN'; " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT CK_Profiles_AvatarId " + "CHECK (AvatarId BETWEEN 1 AND 20); " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR AvatarId",
        207)]
    public async Task Runtime_SchemaChanges_AcceptsColumnIsMissingStringComparisonAsync(
        string breakSql,
        string repairSql,
        int sqlError)
    {
        bool? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await context.Database.ExecuteSqlRawAsync(breakSql);
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                foreach (string statement in repairSql.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    await context.Database.ExecuteSqlRawAsync(statement);
                }

                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                _ = await context.Users.CountAsync();
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
            {
            }

            {
                actualObservation = log.Contains(
                    "A required table or column is missing",
                    StringComparison.Ordinal);
            }

            {
            }

            {
            }
        }

        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow(
        "EXEC sp_rename 'dbo.Profiles', 'UnavailableProfiles'",
        "EXEC sp_rename 'dbo.UnavailableProfiles', 'Profiles'",
        208)]
    [DataRow(
        "ALTER TABLE dbo.Profiles DROP CONSTRAINT CK_Profiles_AvatarId; " + "ALTER TABLE dbo.Profiles DROP CONSTRAINT DF_Profiles_AvatarId; " + "EXEC sp_rename 'dbo.Profiles.AvatarId', 'UnavailableAvatar', 'COLUMN'",
        "EXEC sp_rename 'dbo.Profiles.UnavailableAvatar', 'AvatarId', 'COLUMN'; " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT CK_Profiles_AvatarId " + "CHECK (AvatarId BETWEEN 1 AND 20); " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR AvatarId",
        207)]
    public async Task Runtime_SchemaChanges_AcceptsSQLErrorSqlErrorStringComparisonAsync(
        string breakSql,
        string repairSql,
        int sqlError)
    {
        bool? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await context.Database.ExecuteSqlRawAsync(breakSql);
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                foreach (string statement in repairSql.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    await context.Database.ExecuteSqlRawAsync(statement);
                }

                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                _ = await context.Users.CountAsync();
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
            {
            }

            {
            }

            {
                actualObservation = log.Contains(
                    "SQL error: " + sqlError,
                    StringComparison.Ordinal);
            }

            {
            }
        }

        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow(
        "EXEC sp_rename 'dbo.Profiles', 'UnavailableProfiles'",
        "EXEC sp_rename 'dbo.UnavailableProfiles', 'Profiles'",
        208)]
    [DataRow(
        "ALTER TABLE dbo.Profiles DROP CONSTRAINT CK_Profiles_AvatarId; " + "ALTER TABLE dbo.Profiles DROP CONSTRAINT DF_Profiles_AvatarId; " + "EXEC sp_rename 'dbo.Profiles.AvatarId', 'UnavailableAvatar', 'COLUMN'",
        "EXEC sp_rename 'dbo.Profiles.UnavailableAvatar', 'AvatarId', 'COLUMN'; " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT CK_Profiles_AvatarId " + "CHECK (AvatarId BETWEEN 1 AND 20); " + "ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR AvatarId",
        207)]
    public async Task Runtime_SchemaChanges_AcceptsSqlErrorProfilesAvatarIdStringComparisonAsync(
        string breakSql,
        string repairSql,
        int sqlError)
    {
        bool? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (
            Process server,
            Uri address,
            List<string> _) = await StartDatabaseServerAsync(database.ConnectionString);
        using (server)
        {
            Task<string> output = server.StandardOutput.ReadToEndAsync();
            try
            {
                using GrpcChannel channel = GrpcChannel.ForAddress(address);
                var ranking = new Leaderboard.LeaderboardClient(channel);
                await ranking.GetTopPlayersAsync(new GetTopPlayersRequest());
                await context.Database.ExecuteSqlRawAsync(breakSql);
                {
                    var runtimeDatabaseRejectedRanking = new Leaderboard.LeaderboardClient(channel);
                    var runtimeDatabaseRejectedRegistration = new Registration.RegistrationClient(
                        channel);
                    DateTime runtimeDatabaseRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                    RpcException runtimeDatabaseRejectedRead = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRanking.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    RpcException runtimeDatabaseRejectedWrite = await ExceptionRecorder.RecordAsync<RpcException>(
                        () => runtimeDatabaseRejectedRegistration.RegisterAccountAsync(
                            new RegisterAccountRequest {
                                UserName = "RuntimePlayer",
                                Email = "runtime@example.test",
                                Password = "DoNotLogPassword9",
                                PasswordConfirmation = "DoNotLogPassword9" },
                            deadline: runtimeDatabaseRejectedDeadline).ResponseAsync);
                    foreach (RpcException runtimeDatabaseRejectedFailure in new[]
                    {
                        runtimeDatabaseRejectedRead,
                        runtimeDatabaseRejectedWrite
                    }

                    )
                    {
                    }
                }

                foreach (string statement in repairSql.Split(
                    ';',
                    StringSplitOptions.RemoveEmptyEntries))
                {
                    await context.Database.ExecuteSqlRawAsync(statement);
                }

                GetTopPlayersResponse recovered = await ranking.GetTopPlayersAsync(
                    new GetTopPlayersRequest());
                _ = await context.Users.CountAsync();
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }

            string log = await output;
            {
            }

            {
            }

            {
            }

            {
                actualObservation = log.Contains(
                    sqlError == 208 ? "Profiles" : "AvatarId",
                    StringComparison.Ordinal);
            }
        }

        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("WAITFOR DELAY '00:00:04'", "exceeded its time limit")]
    [DataRow("THROW 51000, 'PRIVATE_RUNTIME_VALUE', 1", "database read or write failed")]
    public async Task Runtime_SqlFailure_ThrowsAsyncCommandExecuteNonQueryAsyncAsync(
        string sql,
        string expectedCause)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync(false);
        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection)
        {
            CommandTimeout = 1
        };
        SqlException failure = await Assert.ThrowsAsync<SqlException>(
            () => command.ExecuteNonQueryAsync());
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        DatabaseConnectionSettings.ReportOperationFailure(
            failure,
            factory.CreateLogger("Runtime"),
            "Read leaderboard");
        string message = logs.Entries.Single().Message;
    }


    [TestMethod]
    [DataRow(
        "WAITFOR DELAY '00:00:04'",
        "exceeded its time limit",
        "AcceptsMessageContainsExpectedCauseStringComparison")]
    [DataRow(
        "THROW 51000, 'PRIVATE_RUNTIME_VALUE', 1",
        "database read or write failed",
        "AcceptsMessageContainsExpectedCauseStringComparison")]
    [DataRow(
        "WAITFOR DELAY '00:00:04'",
        "exceeded its time limit",
        "AcceptsContainsReadLeaderboardStringComparison")]
    [DataRow(
        "THROW 51000, 'PRIVATE_RUNTIME_VALUE', 1",
        "database read or write failed",
        "AcceptsContainsReadLeaderboardStringComparison")]
    [DataRow(
        "WAITFOR DELAY '00:00:04'",
        "exceeded its time limit",
        "AcceptsErrorFailureNumberStringComparison")]
    [DataRow(
        "THROW 51000, 'PRIVATE_RUNTIME_VALUE', 1",
        "database read or write failed",
        "AcceptsErrorFailureNumberStringComparison")]
    public async Task Runtime_SqlFailure_AcceptsExpectedConditionsAsync(
        string sql,
        string expectedCause,
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync(false);
        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection)
        {
            CommandTimeout = 1
        };
        SqlException failure = await ExceptionRecorder.RecordAsync<SqlException>(
            () => command.ExecuteNonQueryAsync());
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        DatabaseConnectionSettings.ReportOperationFailure(
            failure,
            factory.CreateLogger("Runtime"),
            "Read leaderboard");
        string message = logs.Entries.Single().Message;
        observations["AcceptsMessageContainsExpectedCauseStringComparison"] = message.Contains(
            expectedCause,
            StringComparison.Ordinal);
        observations["AcceptsContainsReadLeaderboardStringComparison"] = message.Contains(
            "Read leaderboard",
            StringComparison.Ordinal);
        observations["AcceptsErrorFailureNumberStringComparison"] = message.Contains(
            "SQL error: " + failure.Number,
            StringComparison.Ordinal);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("WAITFOR DELAY '00:00:04'", "exceeded its time limit")]
    [DataRow("THROW 51000, 'PRIVATE_RUNTIME_VALUE', 1", "database read or write failed")]
    public async Task Runtime_SqlFailure_RejectsPRIVATERUNTIMEVALUEStringComparisonAsync(
        string sql,
        string expectedCause)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync(false);
        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection)
        {
            CommandTimeout = 1
        };
        SqlException failure = await ExceptionRecorder.RecordAsync<SqlException>(
            () => command.ExecuteNonQueryAsync());
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        DatabaseConnectionSettings.ReportOperationFailure(
            failure,
            factory.CreateLogger("Runtime"),
            "Read leaderboard");
        string message = logs.Entries.Single().Message;
        Assert.IsFalse(message.Contains("PRIVATE_RUNTIME_VALUE", StringComparison.Ordinal));
    }


    [TestMethod]
    [DataRow("WAITFOR DELAY '00:00:04'", "exceeded its time limit")]
    [DataRow("THROW 51000, 'PRIVATE_RUNTIME_VALUE', 1", "database read or write failed")]
    public async Task Runtime_SqlFailure_OmitsLogsEntriesSingleExceptionAsync(
        string sql,
        string expectedCause)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync(false);
        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection)
        {
            CommandTimeout = 1
        };
        SqlException failure = await ExceptionRecorder.RecordAsync<SqlException>(
            () => command.ExecuteNonQueryAsync());
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        DatabaseConnectionSettings.ReportOperationFailure(
            failure,
            factory.CreateLogger("Runtime"),
            "Read leaderboard");
        string message = logs.Entries.Single().Message;
        Assert.IsNull(logs.Entries.Single().Exception);
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task
        CheckDatabaseAsync_RestrictedAccount_AcceptsRequiredDatabasePermissionStringComparisonAsync(
        bool visibleMetadata)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = "AtariGoProbe_" + Guid.NewGuid().ToString("N");
        await ExecuteLoginSqlAsync(
            owner,
            "CREATE LOGIN {login} " + "WITH PASSWORD = 'IsolatedTestPassword9!', CHECK_POLICY = OFF;",
            login);
        try
        {
            await ExecuteLoginSqlAsync(
                owner,
                "CREATE USER {login} FOR LOGIN {login}; " + "DECLARE @Sql nvarchar(max); SELECT @Sql = STRING_AGG(CONVERT(nvarchar(max), " + "N'GRANT SELECT ON OBJECT::dbo.' + QUOTENAME(name) + N' TO {login};'), " + "NCHAR(10)) FROM sys.tables " + "WHERE name NOT IN ('Invitations', 'UserPreferences'); " + "EXEC sys.sp_executesql @Sql;",
                login);
            if (visibleMetadata)
            {
                await ExecuteLoginSqlAsync(owner, "GRANT VIEW DEFINITION TO {login}", login);
            }

            var settings = new SqlConnectionStringBuilder(database.ConnectionString)
            {
                IntegratedSecurity = false,
                UserID = login,
                Password = "IsolatedTestPassword9!"
            };
            var options = new DbContextOptionsBuilder<AtariGoDbContext>().UseSqlServer(
                settings.ConnectionString);
            await using var restricted = new AtariGoDbContext(options.Options);
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            string? failure = await DatabaseConnectionSettings.CheckDatabaseAsync(
                restricted,
                CancellationToken.None,
                factory.CreateLogger("Startup"));
            Assert.IsTrue(
                logs.Entries.Single().Message.Contains(
                    "lacks a required database permission",
                    StringComparison.Ordinal));
            string grant = await ReadDatabaseScriptAsync("Grant-ServerDatabaseReadPermissions.sql");
            await owner.Database.ExecuteSqlRawAsync(
                grant.Replace(
                    "DECLARE @ServerUser SYSNAME = N'REPLACE_WITH_SERVER_DATABASE_USER';",
                    "DECLARE @ServerUser SYSNAME = @TestUser;"),
                new SqlParameter("@TestUser", login));
            string? repaired = await DatabaseConnectionSettings.CheckDatabaseAsync(
                restricted,
                CancellationToken.None);
            _ = await owner.Users.CountAsync();
            await ExecuteLoginSqlAsync(
                owner,
                "DENY SELECT ON OBJECT::dbo.Profiles (Description) TO {login};",
                login);
            _ = await DatabaseConnectionSettings.CheckDatabaseAsync(
                restricted,
                CancellationToken.None);
            await ExecuteLoginSqlAsync(
                owner,
                "REVOKE SELECT ON OBJECT::dbo.Invitations FROM {login}; " + "CREATE ROLE DeniedReader; ALTER ROLE DeniedReader ADD MEMBER {login}; " + "DENY SELECT ON OBJECT::dbo.UserPreferences TO DeniedReader;",
                login);
            SqlException deniedGrant = await ExceptionRecorder.RecordAsync<SqlException>(
                () => owner.Database.ExecuteSqlRawAsync(
                    grant.Replace(
                        "DECLARE @ServerUser SYSNAME = N'REPLACE_WITH_SERVER_DATABASE_USER';",
                        "DECLARE @ServerUser SYSNAME = @TestUser;"),
                    new SqlParameter("@TestUser", login)));
            _ = await owner.Database.SqlQuery<int>($"""
                SELECT COUNT(*) AS Value FROM sys.database_permissions
                WHERE grantee_principal_id = DATABASE_PRINCIPAL_ID({login})
                    AND major_id = OBJECT_ID('dbo.Invitations')
                    AND permission_name = 'SELECT' AND state = 'G'
                """).SingleAsync();
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteLoginSqlAsync(
                owner,
                "DROP USER IF EXISTS {login}; DROP LOGIN {login};",
                login);
        }
    }


    [TestMethod]
    [DataRow(false, "MatchesFailure")]
    [DataRow(true, "MatchesFailure")]
    [DataRow(false, "MatchesOwnerUsersCountAsync")]
    [DataRow(true, "MatchesOwnerUsersCountAsync")]
    [DataRow(false, "MatchesCheckDatabaseAsyncRestrictedCancellationTokenNone")]
    [DataRow(true, "MatchesCheckDatabaseAsyncRestrictedCancellationTokenNone")]
    [DataRow(false, "MatchesDeniedGrantNumber")]
    [DataRow(true, "MatchesDeniedGrantNumber")]
    [DataRow(false, "MatchesANDStateGSingleAsync")]
    [DataRow(true, "MatchesANDStateGSingleAsync")]
    public async Task CheckDatabaseAsync_RestrictedAccount_MatchesExpectedValuesAsync(
        bool visibleMetadata,
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = "AtariGoProbe_" + Guid.NewGuid().ToString("N");
        await ExecuteLoginSqlAsync(
            owner,
            "CREATE LOGIN {login} " + "WITH PASSWORD = 'IsolatedTestPassword9!', CHECK_POLICY = OFF;",
            login);
        try
        {
            await ExecuteLoginSqlAsync(
                owner,
                "CREATE USER {login} FOR LOGIN {login}; " + "DECLARE @Sql nvarchar(max); SELECT @Sql = STRING_AGG(CONVERT(nvarchar(max), " + "N'GRANT SELECT ON OBJECT::dbo.' + QUOTENAME(name) + N' TO {login};'), " + "NCHAR(10)) FROM sys.tables " + "WHERE name NOT IN ('Invitations', 'UserPreferences'); " + "EXEC sys.sp_executesql @Sql;",
                login);
            if (visibleMetadata)
            {
                await ExecuteLoginSqlAsync(owner, "GRANT VIEW DEFINITION TO {login}", login);
            }

            var settings = new SqlConnectionStringBuilder(database.ConnectionString)
            {
                IntegratedSecurity = false,
                UserID = login,
                Password = "IsolatedTestPassword9!"
            };
            var options = new DbContextOptionsBuilder<AtariGoDbContext>().UseSqlServer(
                settings.ConnectionString);
            await using var restricted = new AtariGoDbContext(options.Options);
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            string? failure = await DatabaseConnectionSettings.CheckDatabaseAsync(
                restricted,
                CancellationToken.None,
                factory.CreateLogger("Startup"));
            string grant = await ReadDatabaseScriptAsync("Grant-ServerDatabaseReadPermissions.sql");
            await owner.Database.ExecuteSqlRawAsync(
                grant.Replace(
                    "DECLARE @ServerUser SYSNAME = N'REPLACE_WITH_SERVER_DATABASE_USER';",
                    "DECLARE @ServerUser SYSNAME = @TestUser;"),
                new SqlParameter("@TestUser", login));
            string? repaired = await DatabaseConnectionSettings.CheckDatabaseAsync(
                restricted,
                CancellationToken.None);
            observations["MatchesFailure"] = (
                (object? )(DatabaseConnectionSettings.PermissionDeniedFailure),
                (object? )(failure));
            observations["MatchesOwnerUsersCountAsync"] = (
                (object? )(0),
                (object? )(await owner.Users.CountAsync()));
            await ExecuteLoginSqlAsync(
                owner,
                "DENY SELECT ON OBJECT::dbo.Profiles (Description) TO {login};",
                login);
            observations["MatchesCheckDatabaseAsyncRestrictedCancellationTokenNone"] = (
                (object? )(DatabaseConnectionSettings.PermissionDeniedFailure),
                (object? )(await DatabaseConnectionSettings.CheckDatabaseAsync(
                    restricted,
                    CancellationToken.None)));
            await ExecuteLoginSqlAsync(
                owner,
                "REVOKE SELECT ON OBJECT::dbo.Invitations FROM {login}; " + "CREATE ROLE DeniedReader; ALTER ROLE DeniedReader ADD MEMBER {login}; " + "DENY SELECT ON OBJECT::dbo.UserPreferences TO DeniedReader;",
                login);
            SqlException deniedGrant = await ExceptionRecorder.RecordAsync<SqlException>(
                () => owner.Database.ExecuteSqlRawAsync(
                    grant.Replace(
                        "DECLARE @ServerUser SYSNAME = N'REPLACE_WITH_SERVER_DATABASE_USER';",
                        "DECLARE @ServerUser SYSNAME = @TestUser;"),
                    new SqlParameter("@TestUser", login)));
            observations["MatchesDeniedGrantNumber"] = (
                (object? )(51000),
                (object? )(deniedGrant.Number));
            observations["MatchesANDStateGSingleAsync"] = ((object? )(0), (object? )(await owner.Database.SqlQuery<int>($"""
                SELECT COUNT(*) AS Value FROM sys.database_permissions
                WHERE grantee_principal_id = DATABASE_PRINCIPAL_ID({login})
                    AND major_id = OBJECT_ID('dbo.Invitations')
                    AND permission_name = 'SELECT' AND state = 'G'
                """).SingleAsync()));
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteLoginSqlAsync(
                owner,
                "DROP USER IF EXISTS {login}; DROP LOGIN {login};",
                login);
        }

        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task CheckDatabaseAsync_RestrictedAccount_OmitsRepairedAsync(bool visibleMetadata)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = "AtariGoProbe_" + Guid.NewGuid().ToString("N");
        await ExecuteLoginSqlAsync(
            owner,
            "CREATE LOGIN {login} " + "WITH PASSWORD = 'IsolatedTestPassword9!', CHECK_POLICY = OFF;",
            login);
        try
        {
            await ExecuteLoginSqlAsync(
                owner,
                "CREATE USER {login} FOR LOGIN {login}; " + "DECLARE @Sql nvarchar(max); SELECT @Sql = STRING_AGG(CONVERT(nvarchar(max), " + "N'GRANT SELECT ON OBJECT::dbo.' + QUOTENAME(name) + N' TO {login};'), " + "NCHAR(10)) FROM sys.tables " + "WHERE name NOT IN ('Invitations', 'UserPreferences'); " + "EXEC sys.sp_executesql @Sql;",
                login);
            if (visibleMetadata)
            {
                await ExecuteLoginSqlAsync(owner, "GRANT VIEW DEFINITION TO {login}", login);
            }

            var settings = new SqlConnectionStringBuilder(database.ConnectionString)
            {
                IntegratedSecurity = false,
                UserID = login,
                Password = "IsolatedTestPassword9!"
            };
            var options = new DbContextOptionsBuilder<AtariGoDbContext>().UseSqlServer(
                settings.ConnectionString);
            await using var restricted = new AtariGoDbContext(options.Options);
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            string? failure = await DatabaseConnectionSettings.CheckDatabaseAsync(
                restricted,
                CancellationToken.None,
                factory.CreateLogger("Startup"));
            string grant = await ReadDatabaseScriptAsync("Grant-ServerDatabaseReadPermissions.sql");
            await owner.Database.ExecuteSqlRawAsync(
                grant.Replace(
                    "DECLARE @ServerUser SYSNAME = N'REPLACE_WITH_SERVER_DATABASE_USER';",
                    "DECLARE @ServerUser SYSNAME = @TestUser;"),
                new SqlParameter("@TestUser", login));
            string? repaired = await DatabaseConnectionSettings.CheckDatabaseAsync(
                restricted,
                CancellationToken.None);
            Assert.IsNull(repaired);
            _ = await owner.Users.CountAsync();
            await ExecuteLoginSqlAsync(
                owner,
                "DENY SELECT ON OBJECT::dbo.Profiles (Description) TO {login};",
                login);
            _ = await DatabaseConnectionSettings.CheckDatabaseAsync(
                restricted,
                CancellationToken.None);
            await ExecuteLoginSqlAsync(
                owner,
                "REVOKE SELECT ON OBJECT::dbo.Invitations FROM {login}; " + "CREATE ROLE DeniedReader; ALTER ROLE DeniedReader ADD MEMBER {login}; " + "DENY SELECT ON OBJECT::dbo.UserPreferences TO DeniedReader;",
                login);
            SqlException deniedGrant = await ExceptionRecorder.RecordAsync<SqlException>(
                () => owner.Database.ExecuteSqlRawAsync(
                    grant.Replace(
                        "DECLARE @ServerUser SYSNAME = N'REPLACE_WITH_SERVER_DATABASE_USER';",
                        "DECLARE @ServerUser SYSNAME = @TestUser;"),
                    new SqlParameter("@TestUser", login)));
            _ = await owner.Database.SqlQuery<int>($"""
                SELECT COUNT(*) AS Value FROM sys.database_permissions
                WHERE grantee_principal_id = DATABASE_PRINCIPAL_ID({login})
                    AND major_id = OBJECT_ID('dbo.Invitations')
                    AND permission_name = 'SELECT' AND state = 'G'
                """).SingleAsync();
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteLoginSqlAsync(
                owner,
                "DROP USER IF EXISTS {login}; DROP LOGIN {login};",
                login);
        }
    }


    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task
        CheckDatabaseAsync_RestrictedAccount_ThrowsAsyncNewSqlParameterTestUserLoginAsync(
        bool visibleMetadata)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext owner = database.CreateContext();
        string login = "AtariGoProbe_" + Guid.NewGuid().ToString("N");
        await ExecuteLoginSqlAsync(
            owner,
            "CREATE LOGIN {login} " + "WITH PASSWORD = 'IsolatedTestPassword9!', CHECK_POLICY = OFF;",
            login);
        try
        {
            await ExecuteLoginSqlAsync(
                owner,
                "CREATE USER {login} FOR LOGIN {login}; " + "DECLARE @Sql nvarchar(max); SELECT @Sql = STRING_AGG(CONVERT(nvarchar(max), " + "N'GRANT SELECT ON OBJECT::dbo.' + QUOTENAME(name) + N' TO {login};'), " + "NCHAR(10)) FROM sys.tables " + "WHERE name NOT IN ('Invitations', 'UserPreferences'); " + "EXEC sys.sp_executesql @Sql;",
                login);
            if (visibleMetadata)
            {
                await ExecuteLoginSqlAsync(owner, "GRANT VIEW DEFINITION TO {login}", login);
            }

            var settings = new SqlConnectionStringBuilder(database.ConnectionString)
            {
                IntegratedSecurity = false,
                UserID = login,
                Password = "IsolatedTestPassword9!"
            };
            var options = new DbContextOptionsBuilder<AtariGoDbContext>().UseSqlServer(
                settings.ConnectionString);
            await using var restricted = new AtariGoDbContext(options.Options);
            using var logs = new GameStreamLogProvider();
            using var factory = new LoggerFactory();
            factory.AddProvider(logs);
            string? failure = await DatabaseConnectionSettings.CheckDatabaseAsync(
                restricted,
                CancellationToken.None,
                factory.CreateLogger("Startup"));
            string grant = await ReadDatabaseScriptAsync("Grant-ServerDatabaseReadPermissions.sql");
            await owner.Database.ExecuteSqlRawAsync(
                grant.Replace(
                    "DECLARE @ServerUser SYSNAME = N'REPLACE_WITH_SERVER_DATABASE_USER';",
                    "DECLARE @ServerUser SYSNAME = @TestUser;"),
                new SqlParameter("@TestUser", login));
            string? repaired = await DatabaseConnectionSettings.CheckDatabaseAsync(
                restricted,
                CancellationToken.None);
            _ = await owner.Users.CountAsync();
            await ExecuteLoginSqlAsync(
                owner,
                "DENY SELECT ON OBJECT::dbo.Profiles (Description) TO {login};",
                login);
            _ = await DatabaseConnectionSettings.CheckDatabaseAsync(
                restricted,
                CancellationToken.None);
            await ExecuteLoginSqlAsync(
                owner,
                "REVOKE SELECT ON OBJECT::dbo.Invitations FROM {login}; " + "CREATE ROLE DeniedReader; ALTER ROLE DeniedReader ADD MEMBER {login}; " + "DENY SELECT ON OBJECT::dbo.UserPreferences TO DeniedReader;",
                login);
            SqlException deniedGrant = await Assert.ThrowsAsync<SqlException>(
                () => owner.Database.ExecuteSqlRawAsync(
                    grant.Replace(
                        "DECLARE @ServerUser SYSNAME = N'REPLACE_WITH_SERVER_DATABASE_USER';",
                        "DECLARE @ServerUser SYSNAME = @TestUser;"),
                    new SqlParameter("@TestUser", login)));
            _ = await owner.Database.SqlQuery<int>($"""
                SELECT COUNT(*) AS Value FROM sys.database_permissions
                WHERE grantee_principal_id = DATABASE_PRINCIPAL_ID({login})
                    AND major_id = OBJECT_ID('dbo.Invitations')
                    AND permission_name = 'SELECT' AND state = 'G'
                """).SingleAsync();
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await ExecuteLoginSqlAsync(
                owner,
                "DROP USER IF EXISTS {login}; DROP LOGIN {login};",
                login);
        }
    }


    [TestMethod]
    [DataRow("MatchesCountLegacyColumnsAsyncContext")]
    [DataRow("MatchesContextGamesCountAsync")]
    [DataRow("MatchesGameEventGameEventDescriptionSingleAsync")]
    public async Task Cleanup_LegacyColumns_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            INSERT INTO dbo.GameConfigurations (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
            VALUES (1, 0, 30);
            INSERT INTO dbo.Games (GameConfigurationId, GameType, State)
            VALUES (SCOPE_IDENTITY(), 'Public', 'Waiting');
            INSERT INTO dbo.GameEvents (GameId, EventType, Description)
            VALUES (SCOPE_IDENTITY(), 'GameStarted', N'Preserved event');
            ALTER TABLE dbo.Games ADD BoardStateJson nvarchar(max) NULL,
                CurrentTurnGamePlayerId bigint NULL, TurnDeadlineUtc datetime2(3) NULL;
            ALTER TABLE dbo.GameEvents ADD ActionId varchar(64) NULL,
                ActionRequestJson nvarchar(max) NULL, ActionResultJson nvarchar(max) NULL;
            """);
        await context.Database.ExecuteSqlRawAsync("""
            ALTER TABLE dbo.Games ADD CONSTRAINT CK_Test_Board CHECK
                (BoardStateJson IS NULL OR ISJSON(BoardStateJson) = 1);
            ALTER TABLE dbo.Games ADD CONSTRAINT CK_Test_Deadline CHECK
                ((BoardStateJson IS NULL AND TurnDeadlineUtc IS NULL)
                OR (BoardStateJson IS NOT NULL AND TurnDeadlineUtc IS NOT NULL));
            ALTER TABLE dbo.Games ADD CONSTRAINT FK_Test_Turn FOREIGN KEY
                (CurrentTurnGamePlayerId) REFERENCES dbo.GamePlayers(GamePlayerId);
            ALTER TABLE dbo.GameEvents ADD CONSTRAINT DF_Test_Action DEFAULT NULL FOR ActionId;
            ALTER TABLE dbo.GameEvents ADD CONSTRAINT CK_Test_Action CHECK
                (ActionId IS NULL OR
                    (ActionRequestJson IS NOT NULL AND ActionResultJson IS NOT NULL));
            CREATE INDEX IX_Test_Deadline ON dbo.Games(State, TurnDeadlineUtc);
            CREATE UNIQUE INDEX UX_Test_Action ON dbo.GameEvents(GameId, GamePlayerId, ActionId)
                WHERE ActionId IS NOT NULL;
            CREATE INDEX IX_Test_Filter ON dbo.GameEvents(EventType) WHERE ActionId IS NOT NULL;
            """);
        string script = await ReadDatabaseScriptAsync("Remove-LegacyGameplayColumns.sql");
        await context.Database.ExecuteSqlRawAsync(script);
        await context.Database.ExecuteSqlRawAsync(script);
        observations["MatchesCountLegacyColumnsAsyncContext"] = (
            (object? )(0),
            (object? )(await CountLegacyColumnsAsync(context)));
        observations["MatchesContextGamesCountAsync"] = (
            (object? )(1),
            (object? )(await context.Games.CountAsync()));
        observations["MatchesGameEventGameEventDescriptionSingleAsync"] = (
            (object? )("Preserved event"),
            (object? )(await context.GameEvents.Select(
                gameEvent => gameEvent.Description).SingleAsync()));
        _ = await DatabaseConnectionSettings.CheckDatabaseAsync(context, CancellationToken.None);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        Cleanup_LegacyColumns_OmitsCheckDatabaseAsyncContextCancellationTokenNoneAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            INSERT INTO dbo.GameConfigurations (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
            VALUES (1, 0, 30);
            INSERT INTO dbo.Games (GameConfigurationId, GameType, State)
            VALUES (SCOPE_IDENTITY(), 'Public', 'Waiting');
            INSERT INTO dbo.GameEvents (GameId, EventType, Description)
            VALUES (SCOPE_IDENTITY(), 'GameStarted', N'Preserved event');
            ALTER TABLE dbo.Games ADD BoardStateJson nvarchar(max) NULL,
                CurrentTurnGamePlayerId bigint NULL, TurnDeadlineUtc datetime2(3) NULL;
            ALTER TABLE dbo.GameEvents ADD ActionId varchar(64) NULL,
                ActionRequestJson nvarchar(max) NULL, ActionResultJson nvarchar(max) NULL;
            """);
        await context.Database.ExecuteSqlRawAsync("""
            ALTER TABLE dbo.Games ADD CONSTRAINT CK_Test_Board CHECK
                (BoardStateJson IS NULL OR ISJSON(BoardStateJson) = 1);
            ALTER TABLE dbo.Games ADD CONSTRAINT CK_Test_Deadline CHECK
                ((BoardStateJson IS NULL AND TurnDeadlineUtc IS NULL)
                OR (BoardStateJson IS NOT NULL AND TurnDeadlineUtc IS NOT NULL));
            ALTER TABLE dbo.Games ADD CONSTRAINT FK_Test_Turn FOREIGN KEY
                (CurrentTurnGamePlayerId) REFERENCES dbo.GamePlayers(GamePlayerId);
            ALTER TABLE dbo.GameEvents ADD CONSTRAINT DF_Test_Action DEFAULT NULL FOR ActionId;
            ALTER TABLE dbo.GameEvents ADD CONSTRAINT CK_Test_Action CHECK
                (ActionId IS NULL OR
                    (ActionRequestJson IS NOT NULL AND ActionResultJson IS NOT NULL));
            CREATE INDEX IX_Test_Deadline ON dbo.Games(State, TurnDeadlineUtc);
            CREATE UNIQUE INDEX UX_Test_Action ON dbo.GameEvents(GameId, GamePlayerId, ActionId)
                WHERE ActionId IS NOT NULL;
            CREATE INDEX IX_Test_Filter ON dbo.GameEvents(EventType) WHERE ActionId IS NOT NULL;
            """);
        string script = await ReadDatabaseScriptAsync("Remove-LegacyGameplayColumns.sql");
        await context.Database.ExecuteSqlRawAsync(script);
        await context.Database.ExecuteSqlRawAsync(script);
        _ = await CountLegacyColumnsAsync(context);
        _ = await context.Games.CountAsync();
        _ = await context.GameEvents.Select(gameEvent => gameEvent.Description).SingleAsync();
        Assert.IsNull(
            await DatabaseConnectionSettings.CheckDatabaseAsync(context, CancellationToken.None));
    }


    [TestMethod]
    public async Task
        Cleanup_UnexpectedDependency_ThrowsAsyncContextDatabaseExecuteSqlRawAsyncScriptAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "ALTER TABLE dbo.Games ADD BoardStateJson nvarchar(max) NULL;");
        await context.Database.ExecuteSqlRawAsync(
            "CREATE VIEW dbo.LegacyBoard AS SELECT BoardStateJson FROM dbo.Games;");
        string script = await ReadDatabaseScriptAsync("Remove-LegacyGameplayColumns.sql");
        SqlException failure = await Assert.ThrowsAsync<SqlException>(
            () => context.Database.ExecuteSqlRawAsync(script));
        _ = await CountLegacyColumnsAsync(context);
    }


    [TestMethod]
    [DataRow("MatchesFailureNumber")]
    [DataRow("MatchesCountLegacyColumnsAsyncContext")]
    public async Task Cleanup_UnexpectedDependency_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "ALTER TABLE dbo.Games ADD BoardStateJson nvarchar(max) NULL;");
        await context.Database.ExecuteSqlRawAsync(
            "CREATE VIEW dbo.LegacyBoard AS SELECT BoardStateJson FROM dbo.Games;");
        string script = await ReadDatabaseScriptAsync("Remove-LegacyGameplayColumns.sql");
        SqlException failure = await ExceptionRecorder.RecordAsync<SqlException>(
            () => context.Database.ExecuteSqlRawAsync(script));
        observations["MatchesFailureNumber"] = ((object? )(51000), (object? )(failure.Number));
        observations["MatchesCountLegacyColumnsAsyncContext"] = (
            (object? )(1),
            (object? )(await CountLegacyColumnsAsync(context)));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        Cleanup_UnexpectedKey_ThrowsAsyncContextDatabaseExecuteSqlRawAsyncScriptAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "ALTER TABLE dbo.GameEvents ADD ActionId varchar(64) NULL;");
        await context.Database.ExecuteSqlRawAsync("""
            ALTER TABLE dbo.GameEvents ADD CONSTRAINT UQ_Test_Action UNIQUE (ActionId);
            ALTER TABLE dbo.GameEvents ADD CONSTRAINT DF_Test_Action DEFAULT NULL FOR ActionId;
            CREATE INDEX IX_Test_Action ON dbo.GameEvents(ActionId);
            """);
        string script = await ReadDatabaseScriptAsync("Remove-LegacyGameplayColumns.sql");
        await Assert.ThrowsAsync<SqlException>(() => context.Database.ExecuteSqlRawAsync(script));
        _ = await CountLegacyColumnsAsync(context);
        _ = await context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sys.default_constraints " + "WHERE name = 'DF_Test_Action'").SingleAsync(
                );
        _ = await context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sys.indexes " + "WHERE name = 'IX_Test_Action'").SingleAsync(
                );
    }


    [TestMethod]
    [DataRow("MatchesCountLegacyColumnsAsyncContext")]
    [DataRow("MatchesDFTestActionSingleAsync")]
    [DataRow("MatchesIXTestActionSingleAsync")]
    public async Task Cleanup_UnexpectedKey_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(
            "ALTER TABLE dbo.GameEvents ADD ActionId varchar(64) NULL;");
        await context.Database.ExecuteSqlRawAsync("""
            ALTER TABLE dbo.GameEvents ADD CONSTRAINT UQ_Test_Action UNIQUE (ActionId);
            ALTER TABLE dbo.GameEvents ADD CONSTRAINT DF_Test_Action DEFAULT NULL FOR ActionId;
            CREATE INDEX IX_Test_Action ON dbo.GameEvents(ActionId);
            """);
        string script = await ReadDatabaseScriptAsync("Remove-LegacyGameplayColumns.sql");
        await ExceptionRecorder.RecordAsync<SqlException>(
            () => context.Database.ExecuteSqlRawAsync(script));
        observations["MatchesCountLegacyColumnsAsyncContext"] = (
            (object? )(1),
            (object? )(await CountLegacyColumnsAsync(context)));
        observations["MatchesDFTestActionSingleAsync"] = (
            (object? )(1),
            (object? )(await context.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS Value FROM sys.default_constraints " + "WHERE name = 'DF_Test_Action'").SingleAsync(
                    )));
        observations["MatchesIXTestActionSingleAsync"] = (
            (object? )(1),
            (object? )(await context.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS Value FROM sys.indexes " + "WHERE name = 'IX_Test_Action'").SingleAsync(
                    )));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("healthy", "MatchesEmptyDatabaseUsableEmptyEntriesCount")]
    [DataRow("healthy", "MatchesEmptyDatabaseUsableUnknownResult")]
    [DataRow("healthy", "MatchesEmptyDatabaseUsableCreatedResult")]
    [DataRow("healthy", "MatchesEmptyDatabaseUsableContextUsersCountAsync")]
    [DataRow("healthy", "MatchesEmptyDatabaseUsableContextCredentialsCountAsync")]
    [DataRow("healthy", "MatchesEmptyDatabaseUsableContextProfilesCountAsync")]
    [DataRow("blank", "MatchesDatabaseCallsRejectedFailureStatusCode")]
    [DataRow("missing", "MatchesDatabaseCallsRejectedFailureStatusCode")]
    [DataRow("recovery", "MatchesDatabaseCallsRejectedFailureStatusCode")]
    [DataRow("blank", "MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow("missing", "MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow("recovery", "MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow("blank", "MatchesDatabaseCallsRejectedFailureStatusDetail")]
    [DataRow("missing", "MatchesDatabaseCallsRejectedFailureStatusDetail")]
    [DataRow("recovery", "MatchesDatabaseCallsRejectedFailureStatusDetail")]
    [DataRow("recovery", "MatchesGameGameStateSingleAsync")]
    [DataRow("blank", "MatchesFROMSysTablesSingleAsync")]
    [DataRow("missing", "MatchesFROMSysTablesSingleAsync")]
    public async Task ServerStartup_EmptyDatabase_MatchesExpectedValuesAsync(
        string scenario,
        string observationName)
    {
        var observations = new Dictionary<string, List<(object? Value0, object? Value1)>>
        {
            ["MatchesEmptyDatabaseUsableEmptyEntriesCount"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesEmptyDatabaseUsableUnknownResult"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesEmptyDatabaseUsableCreatedResult"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesEmptyDatabaseUsableContextUsersCountAsync"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesEmptyDatabaseUsableContextCredentialsCountAsync"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesEmptyDatabaseUsableContextProfilesCountAsync"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesDatabaseCallsRejectedFailureStatusCode"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesDatabaseCallsRejectedFailureStatusDetail"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesGameGameStateSingleAsync"] = new List<(object? Value0, object? Value1)>(),
            ["MatchesFROMSysTablesSingleAsync"] = new List<(object? Value0, object? Value1)>()
        };
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync(
            scenario is "healthy" or "recovery");
        string connection = scenario == "missing" ? new SqlConnectionStringBuilder(
            database.ConnectionString)
        {
            InitialCatalog = "AtariGoMissing_" + Guid.NewGuid().ToString("N")
        }.ConnectionString : database.ConnectionString;
        if (scenario == "recovery")
        {
            await using AtariGoDbContext seed = database.CreateContext();
            await seed.Database.ExecuteSqlRawAsync("""
                INSERT INTO dbo.GameConfigurations (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
                VALUES (1, 0, 30);
                INSERT INTO dbo.Games (GameConfigurationId, GameType, State)
                VALUES (SCOPE_IDENTITY(), 'Public', 'Waiting');
                """);
            await seed.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER dbo.FailRecovery ON dbo.Games AFTER UPDATE AS
                THROW 51000, 'Simulated recovery failure.', 1;
                """);
        }

        (
            Process server,
            Uri address,
            List<string> startupLogs) = await StartDatabaseServerAsync(connection);
        using (server)
        using (GrpcChannel channel = GrpcChannel.ForAddress(address))
        {
            try
            {
                var request = new RegisterAccountRequest
                {
                    UserName = "FirstPlayer",
                    Email = "first@example.test",
                    Password = "ValidPassword9",
                    PasswordConfirmation = "ValidPassword9"
                };
                if (scenario == "healthy")
                {
                    {
                        var emptyDatabaseUsableRegistration = new Registration.RegistrationClient(
                            channel);
                        DateTime emptyDatabaseUsableDeadline = DateTime.UtcNow.AddSeconds(15);
                        var emptyDatabaseUsableLeaderboard = new Leaderboard.LeaderboardClient(
                            channel);
                        GetTopPlayersResponse emptyDatabaseUsableEmpty = await emptyDatabaseUsableLeaderboard.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: emptyDatabaseUsableDeadline);
                        var emptyDatabaseUsableAuthentication = new AtariGo.Contracts.Authentication.AuthenticationClient(
                            channel);
                        LoginResponse emptyDatabaseUsableUnknown = await emptyDatabaseUsableAuthentication.LoginAsync(
                            new LoginRequest {
                                Identifier = "Missing",
                                Password = "ValidPassword9" },
                            deadline: emptyDatabaseUsableDeadline);
                        RegisterAccountResponse emptyDatabaseUsableCreated = await emptyDatabaseUsableRegistration.RegisterAccountAsync(
                            request,
                            deadline: emptyDatabaseUsableDeadline);
                        observations["MatchesEmptyDatabaseUsableEmptyEntriesCount"].Add(
                            ((object? )(0), (object? )(emptyDatabaseUsableEmpty.Entries.Count)));
                        observations["MatchesEmptyDatabaseUsableUnknownResult"].Add(
                            (
                                (object? )(LoginResult.InvalidCredentials),
                                (object? )(emptyDatabaseUsableUnknown.Result)));
                        observations["MatchesEmptyDatabaseUsableCreatedResult"].Add(
                            (
                                (object? )(RegistrationResult.Success),
                                (object? )(emptyDatabaseUsableCreated.Result)));
                        await using AtariGoDbContext emptyDatabaseUsableContext = database.CreateContext(
                            );
                        observations["MatchesEmptyDatabaseUsableContextUsersCountAsync"].Add(
                            (
                                (object? )(1),
                                (object? )(await emptyDatabaseUsableContext.Users.CountAsync())));
                        observations["MatchesEmptyDatabaseUsableContextCredentialsCountAsync"].Add(
                            (
                                (object? )(1),
                                (object? )(await emptyDatabaseUsableContext.Credentials.CountAsync(
                                    ))));
                        observations["MatchesEmptyDatabaseUsableContextProfilesCountAsync"].Add(
                            (
                                (object? )(1),
                                (object? )(await emptyDatabaseUsableContext.Profiles.CountAsync(
                                    ))));
                    }
                }
                else
                {
                    {
                        var databaseCallsRejectedRegistration = new Registration.RegistrationClient(
                            channel);
                        DateTime databaseCallsRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                        RpcException databaseCallsRejectedUnary = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedRegistration.RegisterAccountAsync(
                                request,
                                deadline: databaseCallsRejectedDeadline).ResponseAsync);
                        var databaseCallsRejectedMatchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
                            channel);
                        using AsyncServerStreamingCall<MatchmakingEvent> databaseCallsRejectedStream = databaseCallsRejectedMatchmaking.SearchPublicMatch(
                            new SearchPublicMatchRequest(),
                            deadline: databaseCallsRejectedDeadline);
                        RpcException databaseCallsRejectedStreaming = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedStream.ResponseStream.MoveNext(
                                CancellationToken.None));
                        var databaseCallsRejectedGames = new GameSession.GameSessionClient(channel);
                        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> databaseCallsRejectedDuplex = databaseCallsRejectedGames.Connect(
                            deadline: databaseCallsRejectedDeadline);
                        await databaseCallsRejectedDuplex.RequestStream.CompleteAsync();
                        RpcException databaseCallsRejectedBidirectional = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedDuplex.ResponseStream.MoveNext(
                                CancellationToken.None));
                        foreach (RpcException databaseCallsRejectedFailure in new[]
                        {
                            databaseCallsRejectedUnary,
                            databaseCallsRejectedStreaming,
                            databaseCallsRejectedBidirectional
                        }

                        )
                        {
                            observations["MatchesDatabaseCallsRejectedFailureStatusCode"].Add(
                                (
                                    (object? )(StatusCode.FailedPrecondition),
                                    (object? )(databaseCallsRejectedFailure.StatusCode)));
                            observations["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"].Add(
                                (
                                    (object? )(GrpcFailureCodes.ServerUnavailable),
                                    (object? )(databaseCallsRejectedFailure.Trailers.GetValue(
                                        GrpcFailureCodes.TrailerKey))));
                            observations["MatchesDatabaseCallsRejectedFailureStatusDetail"].Add(
                                (
                                    (object? )("The server cannot complete this operation. " + "Try again later."),
                                    (object? )(databaseCallsRejectedFailure.Status.Detail)));
                        }
                    }

                    await using AtariGoDbContext context = database.CreateContext();
                    if (scenario == "recovery")
                    {
                        _ = startupLogs.Any(
                            line => line.Contains(
                                "recovering interrupted games",
                                StringComparison.Ordinal));
                        _ = startupLogs.Any(
                            line => line.Contains("SQL error: 334", StringComparison.Ordinal));
                        _ = startupLogs.Any(
                            line => line.Contains("triggers", StringComparison.OrdinalIgnoreCase));
                        observations["MatchesGameGameStateSingleAsync"].Add(
                            (
                                (object? )("Waiting"),
                                (object? )(await context.Games.Select(
                                    game => game.State).SingleAsync())));
                    }
                    else
                    {
                        observations["MatchesFROMSysTablesSingleAsync"].Add(
                            (
                                (object? )(0),
                                (object? )(await context.Database.SqlQueryRaw<int>(
                                    "SELECT COUNT(*) AS [Value] FROM sys.tables").SingleAsync())));
                    }
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }
        }

        List<object?> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<object?> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    [DataRow("blank")]
    [DataRow("missing")]
    [DataRow("recovery")]
    public async Task
        ServerStartup_EmptyDatabase_ThrowsAsyncRequestDeadlineDatabaseCallsRejectedDeadlineResponseAsAsync(
        string scenario)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync(
            scenario is "healthy" or "recovery");
        string connection = scenario == "missing" ? new SqlConnectionStringBuilder(
            database.ConnectionString)
        {
            InitialCatalog = "AtariGoMissing_" + Guid.NewGuid().ToString("N")
        }.ConnectionString : database.ConnectionString;
        if (scenario == "recovery")
        {
            await using AtariGoDbContext seed = database.CreateContext();
            await seed.Database.ExecuteSqlRawAsync("""
                INSERT INTO dbo.GameConfigurations (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
                VALUES (1, 0, 30);
                INSERT INTO dbo.Games (GameConfigurationId, GameType, State)
                VALUES (SCOPE_IDENTITY(), 'Public', 'Waiting');
                """);
            await seed.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER dbo.FailRecovery ON dbo.Games AFTER UPDATE AS
                THROW 51000, 'Simulated recovery failure.', 1;
                """);
        }

        (
            Process server,
            Uri address,
            List<string> startupLogs) = await StartDatabaseServerAsync(connection);
        using (server)
        using (GrpcChannel channel = GrpcChannel.ForAddress(address))
        {
            try
            {
                var request = new RegisterAccountRequest
                {
                    UserName = "FirstPlayer",
                    Email = "first@example.test",
                    Password = "ValidPassword9",
                    PasswordConfirmation = "ValidPassword9"
                };
                if (scenario == "healthy")
                {
                    {
                        var emptyDatabaseUsableRegistration = new Registration.RegistrationClient(
                            channel);
                        DateTime emptyDatabaseUsableDeadline = DateTime.UtcNow.AddSeconds(15);
                        var emptyDatabaseUsableLeaderboard = new Leaderboard.LeaderboardClient(
                            channel);
                        GetTopPlayersResponse emptyDatabaseUsableEmpty = await emptyDatabaseUsableLeaderboard.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: emptyDatabaseUsableDeadline);
                        var emptyDatabaseUsableAuthentication = new AtariGo.Contracts.Authentication.AuthenticationClient(
                            channel);
                        LoginResponse emptyDatabaseUsableUnknown = await emptyDatabaseUsableAuthentication.LoginAsync(
                            new LoginRequest {
                                Identifier = "Missing",
                                Password = "ValidPassword9" },
                            deadline: emptyDatabaseUsableDeadline);
                        RegisterAccountResponse emptyDatabaseUsableCreated = await emptyDatabaseUsableRegistration.RegisterAccountAsync(
                            request,
                            deadline: emptyDatabaseUsableDeadline);
                        await using AtariGoDbContext emptyDatabaseUsableContext = database.CreateContext(
                            );
                        _ = await emptyDatabaseUsableContext.Users.CountAsync();
                        _ = await emptyDatabaseUsableContext.Credentials.CountAsync();
                        _ = await emptyDatabaseUsableContext.Profiles.CountAsync();
                    }
                }
                else
                {
                    {
                        var databaseCallsRejectedRegistration = new Registration.RegistrationClient(
                            channel);
                        DateTime databaseCallsRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                        RpcException databaseCallsRejectedUnary = await Assert.ThrowsAsync<RpcException>(
                            () => databaseCallsRejectedRegistration.RegisterAccountAsync(
                                request,
                                deadline: databaseCallsRejectedDeadline).ResponseAsync);
                        var databaseCallsRejectedMatchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
                            channel);
                        using AsyncServerStreamingCall<MatchmakingEvent> databaseCallsRejectedStream = databaseCallsRejectedMatchmaking.SearchPublicMatch(
                            new SearchPublicMatchRequest(),
                            deadline: databaseCallsRejectedDeadline);
                        RpcException databaseCallsRejectedStreaming = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedStream.ResponseStream.MoveNext(
                                CancellationToken.None));
                        var databaseCallsRejectedGames = new GameSession.GameSessionClient(channel);
                        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> databaseCallsRejectedDuplex = databaseCallsRejectedGames.Connect(
                            deadline: databaseCallsRejectedDeadline);
                        await databaseCallsRejectedDuplex.RequestStream.CompleteAsync();
                        RpcException databaseCallsRejectedBidirectional = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedDuplex.ResponseStream.MoveNext(
                                CancellationToken.None));
                        foreach (RpcException databaseCallsRejectedFailure in new[]
                        {
                            databaseCallsRejectedUnary,
                            databaseCallsRejectedStreaming,
                            databaseCallsRejectedBidirectional
                        }

                        )
                        {
                        }
                    }

                    await using AtariGoDbContext context = database.CreateContext();
                    if (scenario == "recovery")
                    {
                        _ = startupLogs.Any(
                            line => line.Contains(
                                "recovering interrupted games",
                                StringComparison.Ordinal));
                        _ = startupLogs.Any(
                            line => line.Contains("SQL error: 334", StringComparison.Ordinal));
                        _ = startupLogs.Any(
                            line => line.Contains("triggers", StringComparison.OrdinalIgnoreCase));
                        _ = await context.Games.Select(game => game.State).SingleAsync();
                    }
                    else
                    {
                        _ = await context.Database.SqlQueryRaw<int>(
                            "SELECT COUNT(*) AS [Value] FROM sys.tables").SingleAsync();
                    }
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }
        }
    }


    [TestMethod]
    [DataRow("blank")]
    [DataRow("missing")]
    [DataRow("recovery")]
    public async Task
        ServerStartup_EmptyDatabase_ThrowsAsyncResponseStreamMoveNextCancellationTokenNone3Async(
        string scenario)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync(
            scenario is "healthy" or "recovery");
        string connection = scenario == "missing" ? new SqlConnectionStringBuilder(
            database.ConnectionString)
        {
            InitialCatalog = "AtariGoMissing_" + Guid.NewGuid().ToString("N")
        }.ConnectionString : database.ConnectionString;
        if (scenario == "recovery")
        {
            await using AtariGoDbContext seed = database.CreateContext();
            await seed.Database.ExecuteSqlRawAsync("""
                INSERT INTO dbo.GameConfigurations (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
                VALUES (1, 0, 30);
                INSERT INTO dbo.Games (GameConfigurationId, GameType, State)
                VALUES (SCOPE_IDENTITY(), 'Public', 'Waiting');
                """);
            await seed.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER dbo.FailRecovery ON dbo.Games AFTER UPDATE AS
                THROW 51000, 'Simulated recovery failure.', 1;
                """);
        }

        (
            Process server,
            Uri address,
            List<string> startupLogs) = await StartDatabaseServerAsync(connection);
        using (server)
        using (GrpcChannel channel = GrpcChannel.ForAddress(address))
        {
            try
            {
                var request = new RegisterAccountRequest
                {
                    UserName = "FirstPlayer",
                    Email = "first@example.test",
                    Password = "ValidPassword9",
                    PasswordConfirmation = "ValidPassword9"
                };
                if (scenario == "healthy")
                {
                    {
                        var emptyDatabaseUsableRegistration = new Registration.RegistrationClient(
                            channel);
                        DateTime emptyDatabaseUsableDeadline = DateTime.UtcNow.AddSeconds(15);
                        var emptyDatabaseUsableLeaderboard = new Leaderboard.LeaderboardClient(
                            channel);
                        GetTopPlayersResponse emptyDatabaseUsableEmpty = await emptyDatabaseUsableLeaderboard.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: emptyDatabaseUsableDeadline);
                        var emptyDatabaseUsableAuthentication = new AtariGo.Contracts.Authentication.AuthenticationClient(
                            channel);
                        LoginResponse emptyDatabaseUsableUnknown = await emptyDatabaseUsableAuthentication.LoginAsync(
                            new LoginRequest {
                                Identifier = "Missing",
                                Password = "ValidPassword9" },
                            deadline: emptyDatabaseUsableDeadline);
                        RegisterAccountResponse emptyDatabaseUsableCreated = await emptyDatabaseUsableRegistration.RegisterAccountAsync(
                            request,
                            deadline: emptyDatabaseUsableDeadline);
                        await using AtariGoDbContext emptyDatabaseUsableContext = database.CreateContext(
                            );
                        _ = await emptyDatabaseUsableContext.Users.CountAsync();
                        _ = await emptyDatabaseUsableContext.Credentials.CountAsync();
                        _ = await emptyDatabaseUsableContext.Profiles.CountAsync();
                    }
                }
                else
                {
                    {
                        var databaseCallsRejectedRegistration = new Registration.RegistrationClient(
                            channel);
                        DateTime databaseCallsRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                        RpcException databaseCallsRejectedUnary = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedRegistration.RegisterAccountAsync(
                                request,
                                deadline: databaseCallsRejectedDeadline).ResponseAsync);
                        var databaseCallsRejectedMatchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
                            channel);
                        using AsyncServerStreamingCall<MatchmakingEvent> databaseCallsRejectedStream = databaseCallsRejectedMatchmaking.SearchPublicMatch(
                            new SearchPublicMatchRequest(),
                            deadline: databaseCallsRejectedDeadline);
                        RpcException databaseCallsRejectedStreaming = await Assert.ThrowsAsync<RpcException>(
                            () => databaseCallsRejectedStream.ResponseStream.MoveNext(
                                CancellationToken.None));
                        var databaseCallsRejectedGames = new GameSession.GameSessionClient(channel);
                        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> databaseCallsRejectedDuplex = databaseCallsRejectedGames.Connect(
                            deadline: databaseCallsRejectedDeadline);
                        await databaseCallsRejectedDuplex.RequestStream.CompleteAsync();
                        RpcException databaseCallsRejectedBidirectional = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedDuplex.ResponseStream.MoveNext(
                                CancellationToken.None));
                        foreach (RpcException databaseCallsRejectedFailure in new[]
                        {
                            databaseCallsRejectedUnary,
                            databaseCallsRejectedStreaming,
                            databaseCallsRejectedBidirectional
                        }

                        )
                        {
                        }
                    }

                    await using AtariGoDbContext context = database.CreateContext();
                    if (scenario == "recovery")
                    {
                        _ = startupLogs.Any(
                            line => line.Contains(
                                "recovering interrupted games",
                                StringComparison.Ordinal));
                        _ = startupLogs.Any(
                            line => line.Contains("SQL error: 334", StringComparison.Ordinal));
                        _ = startupLogs.Any(
                            line => line.Contains("triggers", StringComparison.OrdinalIgnoreCase));
                        _ = await context.Games.Select(game => game.State).SingleAsync();
                    }
                    else
                    {
                        _ = await context.Database.SqlQueryRaw<int>(
                            "SELECT COUNT(*) AS [Value] FROM sys.tables").SingleAsync();
                    }
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }
        }
    }


    [TestMethod]
    [DataRow("blank")]
    [DataRow("missing")]
    [DataRow("recovery")]
    public async Task
        ServerStartup_EmptyDatabase_ThrowsAsyncResponseStreamMoveNextCancellationTokenNone4Async(
        string scenario)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync(
            scenario is "healthy" or "recovery");
        string connection = scenario == "missing" ? new SqlConnectionStringBuilder(
            database.ConnectionString)
        {
            InitialCatalog = "AtariGoMissing_" + Guid.NewGuid().ToString("N")
        }.ConnectionString : database.ConnectionString;
        if (scenario == "recovery")
        {
            await using AtariGoDbContext seed = database.CreateContext();
            await seed.Database.ExecuteSqlRawAsync("""
                INSERT INTO dbo.GameConfigurations (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
                VALUES (1, 0, 30);
                INSERT INTO dbo.Games (GameConfigurationId, GameType, State)
                VALUES (SCOPE_IDENTITY(), 'Public', 'Waiting');
                """);
            await seed.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER dbo.FailRecovery ON dbo.Games AFTER UPDATE AS
                THROW 51000, 'Simulated recovery failure.', 1;
                """);
        }

        (
            Process server,
            Uri address,
            List<string> startupLogs) = await StartDatabaseServerAsync(connection);
        using (server)
        using (GrpcChannel channel = GrpcChannel.ForAddress(address))
        {
            try
            {
                var request = new RegisterAccountRequest
                {
                    UserName = "FirstPlayer",
                    Email = "first@example.test",
                    Password = "ValidPassword9",
                    PasswordConfirmation = "ValidPassword9"
                };
                if (scenario == "healthy")
                {
                    {
                        var emptyDatabaseUsableRegistration = new Registration.RegistrationClient(
                            channel);
                        DateTime emptyDatabaseUsableDeadline = DateTime.UtcNow.AddSeconds(15);
                        var emptyDatabaseUsableLeaderboard = new Leaderboard.LeaderboardClient(
                            channel);
                        GetTopPlayersResponse emptyDatabaseUsableEmpty = await emptyDatabaseUsableLeaderboard.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: emptyDatabaseUsableDeadline);
                        var emptyDatabaseUsableAuthentication = new AtariGo.Contracts.Authentication.AuthenticationClient(
                            channel);
                        LoginResponse emptyDatabaseUsableUnknown = await emptyDatabaseUsableAuthentication.LoginAsync(
                            new LoginRequest {
                                Identifier = "Missing",
                                Password = "ValidPassword9" },
                            deadline: emptyDatabaseUsableDeadline);
                        RegisterAccountResponse emptyDatabaseUsableCreated = await emptyDatabaseUsableRegistration.RegisterAccountAsync(
                            request,
                            deadline: emptyDatabaseUsableDeadline);
                        await using AtariGoDbContext emptyDatabaseUsableContext = database.CreateContext(
                            );
                        _ = await emptyDatabaseUsableContext.Users.CountAsync();
                        _ = await emptyDatabaseUsableContext.Credentials.CountAsync();
                        _ = await emptyDatabaseUsableContext.Profiles.CountAsync();
                    }
                }
                else
                {
                    {
                        var databaseCallsRejectedRegistration = new Registration.RegistrationClient(
                            channel);
                        DateTime databaseCallsRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                        RpcException databaseCallsRejectedUnary = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedRegistration.RegisterAccountAsync(
                                request,
                                deadline: databaseCallsRejectedDeadline).ResponseAsync);
                        var databaseCallsRejectedMatchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
                            channel);
                        using AsyncServerStreamingCall<MatchmakingEvent> databaseCallsRejectedStream = databaseCallsRejectedMatchmaking.SearchPublicMatch(
                            new SearchPublicMatchRequest(),
                            deadline: databaseCallsRejectedDeadline);
                        RpcException databaseCallsRejectedStreaming = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedStream.ResponseStream.MoveNext(
                                CancellationToken.None));
                        var databaseCallsRejectedGames = new GameSession.GameSessionClient(channel);
                        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> databaseCallsRejectedDuplex = databaseCallsRejectedGames.Connect(
                            deadline: databaseCallsRejectedDeadline);
                        await databaseCallsRejectedDuplex.RequestStream.CompleteAsync();
                        RpcException databaseCallsRejectedBidirectional = await Assert.ThrowsAsync<RpcException>(
                            () => databaseCallsRejectedDuplex.ResponseStream.MoveNext(
                                CancellationToken.None));
                        foreach (RpcException databaseCallsRejectedFailure in new[]
                        {
                            databaseCallsRejectedUnary,
                            databaseCallsRejectedStreaming,
                            databaseCallsRejectedBidirectional
                        }

                        )
                        {
                        }
                    }

                    await using AtariGoDbContext context = database.CreateContext();
                    if (scenario == "recovery")
                    {
                        _ = startupLogs.Any(
                            line => line.Contains(
                                "recovering interrupted games",
                                StringComparison.Ordinal));
                        _ = startupLogs.Any(
                            line => line.Contains("SQL error: 334", StringComparison.Ordinal));
                        _ = startupLogs.Any(
                            line => line.Contains("triggers", StringComparison.OrdinalIgnoreCase));
                        _ = await context.Games.Select(game => game.State).SingleAsync();
                    }
                    else
                    {
                        _ = await context.Database.SqlQueryRaw<int>(
                            "SELECT COUNT(*) AS [Value] FROM sys.tables").SingleAsync();
                    }
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }
        }
    }


    [TestMethod]
    [DataRow("recovery", "AcceptsRecoveringInterruptedGamesStringComparison")]
    [DataRow("recovery", "AcceptsContainsSQLErrorStringComparison")]
    [DataRow("recovery", "AcceptsContainsTriggersStringComparisonOrdinalIgnoreCase")]
    public async Task ServerStartup_EmptyDatabase_AcceptsExpectedConditionsAsync(
        string scenario,
        string observationName)
    {
        var observations = new Dictionary<string, List<bool?>>
        {
            ["AcceptsRecoveringInterruptedGamesStringComparison"] = new List<bool?>(),
            ["AcceptsContainsSQLErrorStringComparison"] = new List<bool?>(),
            ["AcceptsContainsTriggersStringComparisonOrdinalIgnoreCase"] = new List<bool?>()
        };
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync(
            scenario is "healthy" or "recovery");
        string connection = scenario == "missing" ? new SqlConnectionStringBuilder(
            database.ConnectionString)
        {
            InitialCatalog = "AtariGoMissing_" + Guid.NewGuid().ToString("N")
        }.ConnectionString : database.ConnectionString;
        if (scenario == "recovery")
        {
            await using AtariGoDbContext seed = database.CreateContext();
            await seed.Database.ExecuteSqlRawAsync("""
                INSERT INTO dbo.GameConfigurations (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
                VALUES (1, 0, 30);
                INSERT INTO dbo.Games (GameConfigurationId, GameType, State)
                VALUES (SCOPE_IDENTITY(), 'Public', 'Waiting');
                """);
            await seed.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER dbo.FailRecovery ON dbo.Games AFTER UPDATE AS
                THROW 51000, 'Simulated recovery failure.', 1;
                """);
        }

        (
            Process server,
            Uri address,
            List<string> startupLogs) = await StartDatabaseServerAsync(connection);
        using (server)
        using (GrpcChannel channel = GrpcChannel.ForAddress(address))
        {
            try
            {
                var request = new RegisterAccountRequest
                {
                    UserName = "FirstPlayer",
                    Email = "first@example.test",
                    Password = "ValidPassword9",
                    PasswordConfirmation = "ValidPassword9"
                };
                if (scenario == "healthy")
                {
                    {
                        var emptyDatabaseUsableRegistration = new Registration.RegistrationClient(
                            channel);
                        DateTime emptyDatabaseUsableDeadline = DateTime.UtcNow.AddSeconds(15);
                        var emptyDatabaseUsableLeaderboard = new Leaderboard.LeaderboardClient(
                            channel);
                        GetTopPlayersResponse emptyDatabaseUsableEmpty = await emptyDatabaseUsableLeaderboard.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: emptyDatabaseUsableDeadline);
                        var emptyDatabaseUsableAuthentication = new AtariGo.Contracts.Authentication.AuthenticationClient(
                            channel);
                        LoginResponse emptyDatabaseUsableUnknown = await emptyDatabaseUsableAuthentication.LoginAsync(
                            new LoginRequest {
                                Identifier = "Missing",
                                Password = "ValidPassword9" },
                            deadline: emptyDatabaseUsableDeadline);
                        RegisterAccountResponse emptyDatabaseUsableCreated = await emptyDatabaseUsableRegistration.RegisterAccountAsync(
                            request,
                            deadline: emptyDatabaseUsableDeadline);
                        await using AtariGoDbContext emptyDatabaseUsableContext = database.CreateContext(
                            );
                        _ = await emptyDatabaseUsableContext.Users.CountAsync();
                        _ = await emptyDatabaseUsableContext.Credentials.CountAsync();
                        _ = await emptyDatabaseUsableContext.Profiles.CountAsync();
                    }
                }
                else
                {
                    {
                        var databaseCallsRejectedRegistration = new Registration.RegistrationClient(
                            channel);
                        DateTime databaseCallsRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                        RpcException databaseCallsRejectedUnary = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedRegistration.RegisterAccountAsync(
                                request,
                                deadline: databaseCallsRejectedDeadline).ResponseAsync);
                        var databaseCallsRejectedMatchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
                            channel);
                        using AsyncServerStreamingCall<MatchmakingEvent> databaseCallsRejectedStream = databaseCallsRejectedMatchmaking.SearchPublicMatch(
                            new SearchPublicMatchRequest(),
                            deadline: databaseCallsRejectedDeadline);
                        RpcException databaseCallsRejectedStreaming = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedStream.ResponseStream.MoveNext(
                                CancellationToken.None));
                        var databaseCallsRejectedGames = new GameSession.GameSessionClient(channel);
                        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> databaseCallsRejectedDuplex = databaseCallsRejectedGames.Connect(
                            deadline: databaseCallsRejectedDeadline);
                        await databaseCallsRejectedDuplex.RequestStream.CompleteAsync();
                        RpcException databaseCallsRejectedBidirectional = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedDuplex.ResponseStream.MoveNext(
                                CancellationToken.None));
                        foreach (RpcException databaseCallsRejectedFailure in new[]
                        {
                            databaseCallsRejectedUnary,
                            databaseCallsRejectedStreaming,
                            databaseCallsRejectedBidirectional
                        }

                        )
                        {
                        }
                    }

                    await using AtariGoDbContext context = database.CreateContext();
                    if (scenario == "recovery")
                    {
                        observations["AcceptsRecoveringInterruptedGamesStringComparison"].Add(
                            startupLogs.Any(
                                line => line.Contains(
                                    "recovering interrupted games",
                                    StringComparison.Ordinal)));
                        observations["AcceptsContainsSQLErrorStringComparison"].Add(
                            startupLogs.Any(
                                line => line.Contains("SQL error: 334", StringComparison.Ordinal)));
                        observations["AcceptsContainsTriggersStringComparisonOrdinalIgnoreCase"].Add(
                            startupLogs.Any(
                                line => line.Contains(
                                    "triggers",
                                    StringComparison.OrdinalIgnoreCase)));
                        _ = await context.Games.Select(game => game.State).SingleAsync();
                    }
                    else
                    {
                        _ = await context.Database.SqlQueryRaw<int>(
                            "SELECT COUNT(*) AS [Value] FROM sys.tables").SingleAsync();
                    }
                }
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }
        }

        List<bool?> actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation.All(value => value == true));
    }


    [TestMethod]
    [DataRow("healthy")]
    [DataRow("blank")]
    [DataRow("missing")]
    [DataRow("recovery")]
    public async Task ServerStartup_EmptyDatabase_RejectsServerHasExitedAsync(string scenario)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync(
            scenario is "healthy" or "recovery");
        string connection = scenario == "missing" ? new SqlConnectionStringBuilder(
            database.ConnectionString)
        {
            InitialCatalog = "AtariGoMissing_" + Guid.NewGuid().ToString("N")
        }.ConnectionString : database.ConnectionString;
        if (scenario == "recovery")
        {
            await using AtariGoDbContext seed = database.CreateContext();
            await seed.Database.ExecuteSqlRawAsync("""
                INSERT INTO dbo.GameConfigurations (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
                VALUES (1, 0, 30);
                INSERT INTO dbo.Games (GameConfigurationId, GameType, State)
                VALUES (SCOPE_IDENTITY(), 'Public', 'Waiting');
                """);
            await seed.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER dbo.FailRecovery ON dbo.Games AFTER UPDATE AS
                THROW 51000, 'Simulated recovery failure.', 1;
                """);
        }

        (
            Process server,
            Uri address,
            List<string> startupLogs) = await StartDatabaseServerAsync(connection);
        using (server)
        using (GrpcChannel channel = GrpcChannel.ForAddress(address))
        {
            try
            {
                var request = new RegisterAccountRequest
                {
                    UserName = "FirstPlayer",
                    Email = "first@example.test",
                    Password = "ValidPassword9",
                    PasswordConfirmation = "ValidPassword9"
                };
                if (scenario == "healthy")
                {
                    {
                        var emptyDatabaseUsableRegistration = new Registration.RegistrationClient(
                            channel);
                        DateTime emptyDatabaseUsableDeadline = DateTime.UtcNow.AddSeconds(15);
                        var emptyDatabaseUsableLeaderboard = new Leaderboard.LeaderboardClient(
                            channel);
                        GetTopPlayersResponse emptyDatabaseUsableEmpty = await emptyDatabaseUsableLeaderboard.GetTopPlayersAsync(
                            new GetTopPlayersRequest(),
                            deadline: emptyDatabaseUsableDeadline);
                        var emptyDatabaseUsableAuthentication = new AtariGo.Contracts.Authentication.AuthenticationClient(
                            channel);
                        LoginResponse emptyDatabaseUsableUnknown = await emptyDatabaseUsableAuthentication.LoginAsync(
                            new LoginRequest {
                                Identifier = "Missing",
                                Password = "ValidPassword9" },
                            deadline: emptyDatabaseUsableDeadline);
                        RegisterAccountResponse emptyDatabaseUsableCreated = await emptyDatabaseUsableRegistration.RegisterAccountAsync(
                            request,
                            deadline: emptyDatabaseUsableDeadline);
                        await using AtariGoDbContext emptyDatabaseUsableContext = database.CreateContext(
                            );
                        _ = await emptyDatabaseUsableContext.Users.CountAsync();
                        _ = await emptyDatabaseUsableContext.Credentials.CountAsync();
                        _ = await emptyDatabaseUsableContext.Profiles.CountAsync();
                    }
                }
                else
                {
                    {
                        var databaseCallsRejectedRegistration = new Registration.RegistrationClient(
                            channel);
                        DateTime databaseCallsRejectedDeadline = DateTime.UtcNow.AddSeconds(15);
                        RpcException databaseCallsRejectedUnary = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedRegistration.RegisterAccountAsync(
                                request,
                                deadline: databaseCallsRejectedDeadline).ResponseAsync);
                        var databaseCallsRejectedMatchmaking = new AtariGo.Contracts.Matchmaking.MatchmakingClient(
                            channel);
                        using AsyncServerStreamingCall<MatchmakingEvent> databaseCallsRejectedStream = databaseCallsRejectedMatchmaking.SearchPublicMatch(
                            new SearchPublicMatchRequest(),
                            deadline: databaseCallsRejectedDeadline);
                        RpcException databaseCallsRejectedStreaming = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedStream.ResponseStream.MoveNext(
                                CancellationToken.None));
                        var databaseCallsRejectedGames = new GameSession.GameSessionClient(channel);
                        using AsyncDuplexStreamingCall<GameSessionClientEvent, GameSessionServerEvent> databaseCallsRejectedDuplex = databaseCallsRejectedGames.Connect(
                            deadline: databaseCallsRejectedDeadline);
                        await databaseCallsRejectedDuplex.RequestStream.CompleteAsync();
                        RpcException databaseCallsRejectedBidirectional = await ExceptionRecorder.RecordAsync<RpcException>(
                            () => databaseCallsRejectedDuplex.ResponseStream.MoveNext(
                                CancellationToken.None));
                        foreach (RpcException databaseCallsRejectedFailure in new[]
                        {
                            databaseCallsRejectedUnary,
                            databaseCallsRejectedStreaming,
                            databaseCallsRejectedBidirectional
                        }

                        )
                        {
                        }
                    }

                    await using AtariGoDbContext context = database.CreateContext();
                    if (scenario == "recovery")
                    {
                        _ = startupLogs.Any(
                            line => line.Contains(
                                "recovering interrupted games",
                                StringComparison.Ordinal));
                        _ = startupLogs.Any(
                            line => line.Contains("SQL error: 334", StringComparison.Ordinal));
                        _ = startupLogs.Any(
                            line => line.Contains("triggers", StringComparison.OrdinalIgnoreCase));
                        _ = await context.Games.Select(game => game.State).SingleAsync();
                    }
                    else
                    {
                        _ = await context.Database.SqlQueryRaw<int>(
                            "SELECT COUNT(*) AS [Value] FROM sys.tables").SingleAsync();
                    }
                }

                Assert.IsFalse(server.HasExited);
            }
            finally
            {
                if (!server.HasExited)
                {
                    server.Kill();
                }

                await server.WaitForExitAsync();
            }
        }
    }


    [TestMethod]
    [DataRow("DROP TABLE dbo.UserPreferences", "UserPreferences", 208)]
    [DataRow("ALTER TABLE dbo.Profiles DROP COLUMN Description", "Profiles", 207)]
    public async Task CheckDatabaseAsync_IncompleteStructure_MatchesCodeAsync(
        string sql,
        string table,
        int sqlError)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(sql);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        string? code = await DatabaseConnectionSettings.CheckDatabaseAsync(
            context,
            CancellationToken.None,
            factory.CreateLogger("Startup"));
        {
            expectedObservation = (object? )(GrpcFailureCodes.DatabaseSchemaMissing);
            actualObservation = (object? )(code);
        }

        string message = logs.Entries.Single().Message;
        {
            _ = await context.Users.CountAsync();
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("DROP TABLE dbo.UserPreferences", "UserPreferences", 208)]
    [DataRow("ALTER TABLE dbo.Profiles DROP COLUMN Description", "Profiles", 207)]
    public async Task CheckDatabaseAsync_IncompleteStructure_MatchesContextUsersCountAsyncAsync(
        string sql,
        string table,
        int sqlError)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(sql);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        string? code = await DatabaseConnectionSettings.CheckDatabaseAsync(
            context,
            CancellationToken.None,
            factory.CreateLogger("Startup"));
        string message = logs.Entries.Single().Message;
        {
            expectedObservation = (object? )(0);
            actualObservation = (object? )(await context.Users.CountAsync());
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("DROP TABLE dbo.UserPreferences", "UserPreferences", 208)]
    [DataRow("ALTER TABLE dbo.Profiles DROP COLUMN Description", "Profiles", 207)]
    public async Task
        CheckDatabaseAsync_IncompleteStructure_AcceptsColumnIsMissingStringComparisonAsync(
        string sql,
        string table,
        int sqlError)
    {
        bool? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(sql);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        string? code = await DatabaseConnectionSettings.CheckDatabaseAsync(
            context,
            CancellationToken.None,
            factory.CreateLogger("Startup"));
        string message = logs.Entries.Single().Message;
        {
            actualObservation = message.Contains(
                "A required table or column is missing",
                StringComparison.Ordinal);
        }

        {
        }

        {
        }

        {
        }

        _ = await context.Users.CountAsync();
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("DROP TABLE dbo.UserPreferences", "UserPreferences", 208)]
    [DataRow("ALTER TABLE dbo.Profiles DROP COLUMN Description", "Profiles", 207)]
    public async Task
        CheckDatabaseAsync_IncompleteStructure_AcceptsMessageContainsTableStringComparisonAsync(
        string sql,
        string table,
        int sqlError)
    {
        bool? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(sql);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        string? code = await DatabaseConnectionSettings.CheckDatabaseAsync(
            context,
            CancellationToken.None,
            factory.CreateLogger("Startup"));
        string message = logs.Entries.Single().Message;
        {
        }

        {
            actualObservation = message.Contains(table, StringComparison.Ordinal);
        }

        {
        }

        {
        }

        _ = await context.Users.CountAsync();
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("DROP TABLE dbo.UserPreferences", "UserPreferences", 208)]
    [DataRow("ALTER TABLE dbo.Profiles DROP COLUMN Description", "Profiles", 207)]
    public async Task
        CheckDatabaseAsync_IncompleteStructure_AcceptsSQLErrorSqlErrorStringComparisonAsync(
        string sql,
        string table,
        int sqlError)
    {
        bool? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(sql);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        string? code = await DatabaseConnectionSettings.CheckDatabaseAsync(
            context,
            CancellationToken.None,
            factory.CreateLogger("Startup"));
        string message = logs.Entries.Single().Message;
        {
        }

        {
        }

        {
            actualObservation = message.Contains(
                "SQL error: " + sqlError,
                StringComparison.Ordinal);
        }

        {
        }

        _ = await context.Users.CountAsync();
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("DROP TABLE dbo.UserPreferences", "UserPreferences", 208)]
    [DataRow("ALTER TABLE dbo.Profiles DROP COLUMN Description", "Profiles", 207)]
    public async Task
        CheckDatabaseAsync_IncompleteStructure_AcceptsRestartTheServerStringComparisonAsync(
        string sql,
        string table,
        int sqlError)
    {
        bool? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        await context.Database.ExecuteSqlRawAsync(sql);
        using var logs = new GameStreamLogProvider();
        using var factory = new LoggerFactory();
        factory.AddProvider(logs);
        string? code = await DatabaseConnectionSettings.CheckDatabaseAsync(
            context,
            CancellationToken.None,
            factory.CreateLogger("Startup"));
        string message = logs.Entries.Single().Message;
        {
        }

        {
        }

        {
        }

        {
            actualObservation = message.Contains("restart the server", StringComparison.Ordinal);
        }

        _ = await context.Users.CountAsync();
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesConfigurationConfigurationCaptureGoalGoal")]
    [DataRow("MatchesFailureNumber")]
    public async Task Insert_CaptureGoals_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, List<(object? Value0, object? Value1)>>
        {
            ["MatchesConfigurationConfigurationCaptureGoalGoal"] = new List<(object? Value0, object? Value1)>(
                ),
            ["MatchesFailureNumber"] = new List<(object? Value0, object? Value1)>()
        };
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        byte[] goals =
        {
            0,
            1,
            2,
            3,
            4,
            5,
            6,
            byte.MaxValue
        };
        foreach (byte goal in goals)
        {
            await using AtariGoDbContext context = database.CreateContext();
            FormattableString insert = $"""
                INSERT INTO dbo.GameConfigurations
                    (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
                VALUES ({goal}, 0, 30)
                """;
            if (PrivateRoomCaptureGoalRules.IsValid(goal))
            {
                await context.Database.ExecuteSqlInterpolatedAsync(insert);
                observations["MatchesConfigurationConfigurationCaptureGoalGoal"].Add(
                    (
                        (object? )(1),
                        (object? )(await context.GameConfigurations.AsNoTracking().CountAsync(
                            configuration => configuration.CaptureGoal == goal))));
            }
            else
            {
                SqlException failure = await ExceptionRecorder.RecordAsync<SqlException>(
                    () => context.Database.ExecuteSqlInterpolatedAsync(insert));
                observations["MatchesFailureNumber"].Add(
                    ((object? )(547), (object? )(failure.Number)));
            }
        }

        List<object?> expectedObservation = observations[observationName].Select(
            value => value.Value0).ToList();
        List<object?> actualObservation = observations[observationName].Select(
            value => value.Value1).ToList();
        CollectionAssert.AreEqual(expectedObservation.ToArray(), actualObservation.ToArray());
    }


    [TestMethod]
    public async Task
        Insert_CaptureGoals_ThrowsAsyncContextDatabaseExecuteSqlInterpolatedAsyncInsertAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        byte[] goals =
        {
            0,
            1,
            2,
            3,
            4,
            5,
            6,
            byte.MaxValue
        };
        foreach (byte goal in goals)
        {
            await using AtariGoDbContext context = database.CreateContext();
            FormattableString insert = $"""
                INSERT INTO dbo.GameConfigurations
                    (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
                VALUES ({goal}, 0, 30)
                """;
            if (PrivateRoomCaptureGoalRules.IsValid(goal))
            {
                await context.Database.ExecuteSqlInterpolatedAsync(insert);
                _ = await context.GameConfigurations.AsNoTracking().CountAsync(
                    configuration => configuration.CaptureGoal == goal);
            }
            else
            {
                SqlException failure = await Assert.ThrowsAsync<SqlException>(
                    () => context.Database.ExecuteSqlInterpolatedAsync(insert));
            }
        }
    }


    [TestMethod]
    public async Task Insert_CaptureGoals_ContainsFailureMessageAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        byte[] goals =
        {
            0,
            1,
            2,
            3,
            4,
            5,
            6,
            byte.MaxValue
        };
        foreach (byte goal in goals)
        {
            await using AtariGoDbContext context = database.CreateContext();
            FormattableString insert = $"""
                INSERT INTO dbo.GameConfigurations
                    (CaptureGoal, GameTimeSeconds, TurnTimeSeconds)
                VALUES ({goal}, 0, 30)
                """;
            if (PrivateRoomCaptureGoalRules.IsValid(goal))
            {
                await context.Database.ExecuteSqlInterpolatedAsync(insert);
                _ = await context.GameConfigurations.AsNoTracking().CountAsync(
                    configuration => configuration.CaptureGoal == goal);
            }
            else
            {
                SqlException failure = await ExceptionRecorder.RecordAsync<SqlException>(
                    () => context.Database.ExecuteSqlInterpolatedAsync(insert));
                StringAssert.Contains(failure.Message, "CK_GameConfigurations_CaptureGoal");
            }
        }
    }


    [TestMethod]
    public async Task Create_TextColumns_MatchAgreedStorageLimitsAsync()
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        (string Table, string Column, string Type, int Bytes)[] columns =
        {
            ("dbo.Profiles", "Description", "nvarchar", 400),
            ("dbo.Reports", "Description", "nvarchar", 400),
            ("dbo.GameEvents", "Description", "nvarchar", 400),
            ("dbo.GamePlayers", "GuestName", "nvarchar", 42),
            ("dbo.Rooms", "InvitationCode", "varchar", 10),
            ("dbo.Sessions", "SessionTokenHash", "char", 64),
            ("dbo.AuthenticationCodes", "CodeHash", "char", 64),
            ("dbo.Credentials", "PasswordHash", "varchar", 255),
            ("dbo.Users", "UserName", "nvarchar", 30),
            ("dbo.Users", "Email", "nvarchar", 508),
            ("dbo.Invitations", "RecipientEmail", "nvarchar", 508)
        };
        foreach ((string table, string column, string type, int bytes)in columns)
        {
            int matches = await context.Database.SqlQuery<int>($"""
                SELECT COUNT(*) AS Value FROM sys.columns
                WHERE object_id = OBJECT_ID({table}) AND name = {column}
                    AND max_length = {bytes} AND TYPE_NAME(user_type_id) = {type}
                """).SingleAsync();
            Assert.AreEqual(1, matches, table + "." + column);
        }
    }


    [TestMethod]
    [DataRow("MatchesObsolete")]
    [DataRow("MatchesContextGamesCountAsync")]
    [DataRow("MatchesContextMovesCountAsync")]
    [DataRow("MatchesContextGamePlayersCountAsync")]
    [DataRow("MatchesContextGameEventsCountAsync")]
    public async Task Create_CurrentSchema_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        await using AtariGoDbContext context = database.CreateContext();
        int obsolete = await context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sys.columns WHERE object_id IN " + "(OBJECT_ID('dbo.Games'), OBJECT_ID('dbo.GameEvents')) AND name IN " + "('BoardStateJson', 'ActionRequestJson', 'ActionResultJson', 'ActionId', " + "'CurrentTurnGamePlayerId', 'TurnDeadlineUtc')").SingleAsync(
                );
        observations["MatchesObsolete"] = ((object? )(0), (object? )(obsolete));
        observations["MatchesContextGamesCountAsync"] = (
            (object? )(0),
            (object? )(await context.Games.CountAsync()));
        observations["MatchesContextMovesCountAsync"] = (
            (object? )(0),
            (object? )(await context.Moves.CountAsync()));
        observations["MatchesContextGamePlayersCountAsync"] = (
            (object? )(0),
            (object? )(await context.GamePlayers.CountAsync()));
        observations["MatchesContextGameEventsCountAsync"] = (
            (object? )(0),
            (object? )(await context.GameEvents.CountAsync()));
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    private static Task<string> ReadDatabaseScriptAsync(string name)
    {
        return File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "DatabaseScripts", name));
    }


    private static Task<int> ExecuteLoginSqlAsync(
        AtariGoDbContext context,
        string sql,
        string login)
    {
        using var identifiers = new SqlCommandBuilder();
        return context.Database.ExecuteSqlRawAsync(
            sql.Replace("{login}", identifiers.QuoteIdentifier(login)));
    }


    private static Task<int> CountLegacyColumnsAsync(AtariGoDbContext context)
    {
        return context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM sys.columns WHERE object_id IN " + "(OBJECT_ID('dbo.Games'), OBJECT_ID('dbo.GameEvents')) AND name IN " + "('BoardStateJson', 'ActionRequestJson', 'ActionResultJson', 'ActionId', " + "'CurrentTurnGamePlayerId', 'TurnDeadlineUtc')").SingleAsync(
                );
    }


    private static async Task<(Process Server, Uri Address, List<string> Logs)>
        StartDatabaseServerAsync(
        string connectionString)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = AppContext.BaseDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true
        };
        start.ArgumentList.Add(typeof(AtariGoDbContext).Assembly.Location);
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        start.Environment["ConnectionStrings__AtariGoConnection"] = connectionString;
        start.Environment["AtariGo__Lan__Enabled"] = "false";
        start.Environment["Kestrel__Endpoints__Grpc__Url"] = "http://127.0.0.1:0";
        start.Environment["Kestrel__Endpoints__Grpc__Protocols"] = "Http2";
        start.Environment["PasswordRecovery__HmacKey"] = new string ('K', 64);
        start.Environment["Logging__LogLevel__Default"] = "Warning";
        start.Environment["Logging__LogLevel__Microsoft.Hosting.Lifetime"] = "Information";
        var process = new Process
        {
            StartInfo = start
        };
        try
        {
            process.Start();
            var logs = new List<string>();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
            while (await process.StandardOutput.ReadLineAsync(timeout.Token)is string line)
            {
                logs.Add(line);
                const string marker = "Now listening on: ";
                int position = line.IndexOf(marker, StringComparison.Ordinal);
                if (position >= 0)
                {
                    return (process, new Uri(line[(position + marker.Length)..].Trim()), logs);
                }
            }

            throw new AssertFailedException("The server exited before it could accept requests.");
        }
        catch
        {
            if (!process.HasExited)
            {
                process.Kill();
            }

            process.Dispose();
            throw;
        }
    }
}