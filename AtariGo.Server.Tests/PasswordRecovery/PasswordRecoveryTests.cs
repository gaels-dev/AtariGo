using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Grpc.Core;
using AtariGo.Contracts;
using AtariGo.Server.Application.Authentication;
using AtariGo.Server.Application.Games.Sessions;
using AtariGo.Server.Application.PasswordRecovery;
using AtariGo.Server.Application.Sessions;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Tests.PasswordRecovery;
[TestClass]
[TestCategory("Integration")]
public sealed class PasswordRecoveryTests
{
    [TestMethod]
    [DataRow("Owner", false)]
    [DataRow("Owner@example.test", false)]
    [DataRow("Owner", true)]
    [DataRow("Owner@example.test", true)]
    public async Task RequestPasswordRecovery_KnownAccount_UsesAccountRecipientAsync(
        string identifier,
        bool failDelivery)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.FailDelivery = failDelivery;
        await host.RequestAsync(identifier);
        Assert.AreEqual(host.Email.ExpectedRecipient, host.Email.LastMessage?.Recipient);
    }


    [TestMethod]
    [DataRow("Owner", false)]
    [DataRow("Owner@example.test", false)]
    [DataRow("Owner", true)]
    [DataRow("Owner@example.test", true)]
    public async Task RequestPasswordRecovery_KnownAccount_ProducesCompleteNumericCodeAsync(
        string identifier,
        bool failDelivery)
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        host.Email.FailDelivery = failDelivery;
        await host.RequestAsync(identifier);
        Assert.AreEqual(
            AtariGo.Contracts.Validation.VerificationCodeRules.Length,
            host.Email.LastAttemptedCode.Length);
    }


    [TestMethod]
    [DataRow("AcceptsResponseStreamMoveNextCancellationTokenNone")]
    [DataRow("AcceptsGameRevocationTokenIsCancellationRequested")]
    public async Task ResetPassword_ValidCode_AcceptsExpectedConditionsAsync(string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream = sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        observations["AcceptsResponseStreamMoveNextCancellationTokenNone"] = await stream.ResponseStream.MoveNext(
            CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException ended = await ExceptionRecorder.RecordAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));
        observations["AcceptsGameRevocationTokenIsCancellationRequested"] = game.RevocationToken.IsCancellationRequested;
        _ = games.IsCurrent(game);
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            var savedStateHasher = new PasswordHasher<User>();
            _ = savedStateHasher.VerifyHashedPassword(
                savedStateUser,
                savedStateUser.Credential!.PasswordHash,
                RecoveryTestHost.NewPassword);
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync();
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync();
            using IServiceScope savedStateScope = host.Services.CreateScope();
            _ = await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                ).ValidateSessionAsync(
                "Owner",
                CancellationToken.None);
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status;
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status;
        }

        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task
        ResetPassword_ValidCode_ThrowsAsyncResponseStreamMoveNextCancellationTokenNoneAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream = sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        _ = await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException ended = await Assert.ThrowsAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));
        _ = games.IsCurrent(game);
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            var savedStateHasher = new PasswordHasher<User>();
            _ = savedStateHasher.VerifyHashedPassword(
                savedStateUser,
                savedStateUser.Credential!.PasswordHash,
                RecoveryTestHost.NewPassword);
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync();
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync();
            using IServiceScope savedStateScope = host.Services.CreateScope();
            _ = await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                ).ValidateSessionAsync(
                "Owner",
                CancellationToken.None);
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status;
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status;
        }
    }


    [TestMethod]
    [DataRow("MatchesResultStatus")]
    [DataRow("MatchesReusedStatus")]
    [DataRow("MatchesEndedStatusCode")]
    [DataRow("MatchesHostEmailLastMessageBody")]
    [DataRow("MatchesCredentialPasswordHashRecoveryTestHostNewPassword")]
    [DataRow("MatchesRowRowStateSingleAsync")]
    [DataRow("MatchesRowRowStateSingleAsync2")]
    [DataRow("MatchesOriginalPasswordCancellationTokenNoneStatus")]
    [DataRow("MatchesNewPasswordCancellationTokenNoneStatus")]
    public async Task ResetPassword_ValidCode_MatchesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream = sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        _ = await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException ended = await ExceptionRecorder.RecordAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));
        observations["MatchesResultStatus"] = (
            (object? )(RecoveryStatus.Reset),
            (object? )(result.Status));
        observations["MatchesReusedStatus"] = (
            (object? )(RecoveryStatus.InvalidCode),
            (object? )(reused.Status));
        observations["MatchesEndedStatusCode"] = (
            (object? )(StatusCode.Unauthenticated),
            (object? )(ended.StatusCode));
        _ = games.IsCurrent(game);
        observations["MatchesHostEmailLastMessageBody"] = (
            (object? )(string.Empty),
            (object? )(host.Email.LastMessage!.Body));
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            var savedStateHasher = new PasswordHasher<User>();
            observations["MatchesCredentialPasswordHashRecoveryTestHostNewPassword"] = (
                (object? )(PasswordVerificationResult.Success),
                (object? )(savedStateHasher.VerifyHashedPassword(
                    savedStateUser,
                    savedStateUser.Credential!.PasswordHash,
                    RecoveryTestHost.NewPassword)));
            observations["MatchesRowRowStateSingleAsync"] = (
                (object? )("Revoked"),
                (object? )(await savedStateContext.Sessions.Where(
                    row => row.UserId == 1).Select(row => row.State).SingleAsync()));
            observations["MatchesRowRowStateSingleAsync2"] = (
                (object? )("Active"),
                (object? )(await savedStateContext.Sessions.Where(
                    row => row.UserId == 2).Select(row => row.State).SingleAsync()));
            using IServiceScope savedStateScope = host.Services.CreateScope();
            _ = await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                ).ValidateSessionAsync(
                "Owner",
                CancellationToken.None);
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            observations["MatchesOriginalPasswordCancellationTokenNoneStatus"] = (
                (object? )(LoginStatus.InvalidCredentials),
                (object? )((await savedStateLogin.LoginAsync(
                    new LoginCommand {
                        Identifier = "Owner",
                        Password = RecoveryTestHost.OriginalPassword },
                    CancellationToken.None)).Status));
            observations["MatchesNewPasswordCancellationTokenNoneStatus"] = (
                (object? )(LoginStatus.ChallengeRequired),
                (object? )((await savedStateLogin.LoginAsync(
                    new LoginCommand {
                        Identifier = "Owner",
                        Password = RecoveryTestHost.NewPassword },
                    CancellationToken.None)).Status));
        }

        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("OmitsTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow("OmitsValidateSessionAsyncOwnerCancellationTokenNone")]
    public async Task ResetPassword_ValidCode_OmitsExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, object?>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream = sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        _ = await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException ended = await ExceptionRecorder.RecordAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));
        observations["OmitsTrailersGetValueGrpcFailureCodesTrailerKey"] = ended.Trailers.GetValue(
            GrpcFailureCodes.TrailerKey);
        _ = games.IsCurrent(game);
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            var savedStateHasher = new PasswordHasher<User>();
            _ = savedStateHasher.VerifyHashedPassword(
                savedStateUser,
                savedStateUser.Credential!.PasswordHash,
                RecoveryTestHost.NewPassword);
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync();
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync();
            using IServiceScope savedStateScope = host.Services.CreateScope();
            observations["OmitsValidateSessionAsyncOwnerCancellationTokenNone"] = await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                ).ValidateSessionAsync(
                "Owner",
                CancellationToken.None);
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status;
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status;
        }

        object? actualObservation = observations[observationName];
        Assert.IsNull(actualObservation);
    }


    [TestMethod]
    public async Task ResetPassword_ValidCode_RejectsGamesIsCurrentGameAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream = sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        _ = await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException ended = await ExceptionRecorder.RecordAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));
        Assert.IsFalse(games.IsCurrent(game));
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            var savedStateHasher = new PasswordHasher<User>();
            _ = savedStateHasher.VerifyHashedPassword(
                savedStateUser,
                savedStateUser.Credential!.PasswordHash,
                RecoveryTestHost.NewPassword);
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync();
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync();
            using IServiceScope savedStateScope = host.Services.CreateScope();
            _ = await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                ).ValidateSessionAsync(
                "Owner",
                CancellationToken.None);
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status;
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status;
        }
    }


    [TestMethod]
    [DataRow("HasHostEmailLastMessage")]
    [DataRow("HasSavedStateUserCredentialPasswordChangedAt")]
    public async Task ResetPassword_ValidCode_ProvidesExpectedValuesAsync(string observationName)
    {
        var observations = new Dictionary<string, object?>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream = sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        _ = await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException ended = await ExceptionRecorder.RecordAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));
        _ = games.IsCurrent(game);
        observations["HasHostEmailLastMessage"] = host.Email.LastMessage;
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            observations["HasSavedStateUserCredentialPasswordChangedAt"] = savedStateUser.Credential!.PasswordChangedAt;
            var savedStateHasher = new PasswordHasher<User>();
            _ = savedStateHasher.VerifyHashedPassword(
                savedStateUser,
                savedStateUser.Credential!.PasswordHash,
                RecoveryTestHost.NewPassword);
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync();
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync();
            using IServiceScope savedStateScope = host.Services.CreateScope();
            _ = await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                ).ValidateSessionAsync(
                "Owner",
                CancellationToken.None);
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status;
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status;
        }

        object? actualObservation = observations[observationName];
        Assert.IsNotNull(actualObservation);
    }


    [TestMethod]
    [DataRow("MatchesResultStatus")]
    [DataRow("MatchesHostEmailCodesCount")]
    [DataRow("MatchesCredentialPasswordHashRecoveryTestHostNewPassword")]
    [DataRow("MatchesRowRowStateSingleAsync")]
    [DataRow("MatchesRowRowStateSingleAsync2")]
    [DataRow("MatchesOriginalPasswordCancellationTokenNoneStatus")]
    [DataRow("MatchesNewPasswordCancellationTokenNoneStatus")]
    public async Task ResetPassword_PreviouslyIssuedCode_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        context.AuthenticationCodes.Add(
            new AuthenticationCode {
                UserId = 1,
                CodeType = "PasswordReset",
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(10),
                CodeHash = "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782" });
        await context.SaveChangesAsync();
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset("012345"));
        observations["MatchesResultStatus"] = (
            (object? )(RecoveryStatus.Reset),
            (object? )(result.Status));
        observations["MatchesHostEmailCodesCount"] = (
            (object? )(0),
            (object? )(host.Email.Codes.Count));
        _ = await context.AuthenticationCodes.AsNoTracking().Select(
            code => code.UsedAt).SingleAsync();
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            var savedStateHasher = new PasswordHasher<User>();
            observations["MatchesCredentialPasswordHashRecoveryTestHostNewPassword"] = (
                (object? )(PasswordVerificationResult.Success),
                (object? )(savedStateHasher.VerifyHashedPassword(
                    savedStateUser,
                    savedStateUser.Credential!.PasswordHash,
                    RecoveryTestHost.NewPassword)));
            observations["MatchesRowRowStateSingleAsync"] = (
                (object? )("Revoked"),
                (object? )(await savedStateContext.Sessions.Where(
                    row => row.UserId == 1).Select(row => row.State).SingleAsync()));
            observations["MatchesRowRowStateSingleAsync2"] = (
                (object? )("Active"),
                (object? )(await savedStateContext.Sessions.Where(
                    row => row.UserId == 2).Select(row => row.State).SingleAsync()));
            using IServiceScope savedStateScope = host.Services.CreateScope();
            _ = await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                ).ValidateSessionAsync(
                "Owner",
                CancellationToken.None);
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            observations["MatchesOriginalPasswordCancellationTokenNoneStatus"] = (
                (object? )(LoginStatus.InvalidCredentials),
                (object? )((await savedStateLogin.LoginAsync(
                    new LoginCommand {
                        Identifier = "Owner",
                        Password = RecoveryTestHost.OriginalPassword },
                    CancellationToken.None)).Status));
            observations["MatchesNewPasswordCancellationTokenNoneStatus"] = (
                (object? )(LoginStatus.ChallengeRequired),
                (object? )((await savedStateLogin.LoginAsync(
                    new LoginCommand {
                        Identifier = "Owner",
                        Password = RecoveryTestHost.NewPassword },
                    CancellationToken.None)).Status));
        }

        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("HasCodeCodeUsedAtSingleAsync")]
    [DataRow("HasSavedStateUserCredentialPasswordChangedAt")]
    public async Task ResetPassword_PreviouslyIssuedCode_ProvidesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        context.AuthenticationCodes.Add(
            new AuthenticationCode {
                UserId = 1,
                CodeType = "PasswordReset",
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(10),
                CodeHash = "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782" });
        await context.SaveChangesAsync();
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset("012345"));
        observations["HasCodeCodeUsedAtSingleAsync"] = await context.AuthenticationCodes.AsNoTracking(
            ).Select(
            code => code.UsedAt).SingleAsync();
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            observations["HasSavedStateUserCredentialPasswordChangedAt"] = savedStateUser.Credential!.PasswordChangedAt;
            var savedStateHasher = new PasswordHasher<User>();
            _ = savedStateHasher.VerifyHashedPassword(
                savedStateUser,
                savedStateUser.Credential!.PasswordHash,
                RecoveryTestHost.NewPassword);
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync();
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync();
            using IServiceScope savedStateScope = host.Services.CreateScope();
            _ = await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                ).ValidateSessionAsync(
                "Owner",
                CancellationToken.None);
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status;
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status;
        }

        object? actualObservation = observations[observationName];
        Assert.IsNotNull(actualObservation);
    }


    [TestMethod]
    public async Task
        ResetPassword_PreviouslyIssuedCode_OmitsValidateSessionAsyncOwnerCancellationTokenNoneAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        context.AuthenticationCodes.Add(
            new AuthenticationCode {
                UserId = 1,
                CodeType = "PasswordReset",
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(10),
                CodeHash = "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782" });
        await context.SaveChangesAsync();
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset("012345"));
        _ = await context.AuthenticationCodes.AsNoTracking().Select(
            code => code.UsedAt).SingleAsync();
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            var savedStateHasher = new PasswordHasher<User>();
            _ = savedStateHasher.VerifyHashedPassword(
                savedStateUser,
                savedStateUser.Credential!.PasswordHash,
                RecoveryTestHost.NewPassword);
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync();
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync();
            using IServiceScope savedStateScope = host.Services.CreateScope();
            Assert.IsNull(
                await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                    ).ValidateSessionAsync(
                    "Owner",
                    CancellationToken.None));
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status;
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status;
        }
    }


    [TestMethod]
    [DataRow("MatchesHostResetAsyncRequestStatus")]
    [DataRow("MatchesHostResetAsyncRequestStatus2")]
    [DataRow("MatchesHostResetAsyncRequestStatus3")]
    [DataRow("MatchesHostResetAsyncRequestStatus4")]
    [DataRow("MatchesResetAsyncHostCreateResetStatus")]
    [DataRow("MatchesRowRowPasswordHashSingleAsync")]
    [DataRow("MatchesSavedAttemptCount")]
    public async Task ResetPassword_InvalidCodesAndPasswords_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync();
        ResetPasswordRequest request = host.CreateReset();
        await using AtariGoDbContext context = host.Database.CreateContext();
        string original = await context.Credentials.Where(row => row.UserId == 1).Select(
            row => row.PasswordHash).SingleAsync();
        request.NewPassword = "lowercase";
        observations["MatchesHostResetAsyncRequestStatus"] = (
            (object? )(RecoveryStatus.InvalidPassword),
            (object? )((await host.ResetAsync(request)).Status));
        request.NewPassword = RecoveryTestHost.NewPassword;
        request.Confirmation = "Different9";
        observations["MatchesHostResetAsyncRequestStatus2"] = (
            (object? )(RecoveryStatus.ConfirmationMismatch),
            (object? )((await host.ResetAsync(request)).Status));
        request.Confirmation = request.NewPassword;
        request.Identifier = "Other";
        observations["MatchesHostResetAsyncRequestStatus3"] = (
            (object? )(RecoveryStatus.InvalidCode),
            (object? )((await host.ResetAsync(request)).Status));
        request.Identifier = "Owner";
        await context.AuthenticationCodes.ExecuteUpdateAsync(
            setters => setters.SetProperty(row => row.CodeType, "TwoFactor"));
        observations["MatchesHostResetAsyncRequestStatus4"] = (
            (object? )(RecoveryStatus.InvalidCode),
            (object? )((await host.ResetAsync(request)).Status));
        await context.AuthenticationCodes.ExecuteUpdateAsync(
            setters => setters.SetProperty(row => row.CodeType, RecoveryCodeProtector.Purpose));
        request.Code = "incorrect";
        for (int attempt = 0; attempt < RecoveryCodeProtector.MaximumAttempts; attempt++)
        {
            _ = (await host.ResetAsync(request)).Status;
        }

        observations["MatchesResetAsyncHostCreateResetStatus"] = (
            (object? )(RecoveryStatus.InvalidCode),
            (object? )((await host.ResetAsync(host.CreateReset())).Status));
        observations["MatchesRowRowPasswordHashSingleAsync"] = (
            (object? )(original),
            (object? )(await context.Credentials.Where(row => row.UserId == 1).Select(
                row => row.PasswordHash).SingleAsync()));
        AuthenticationCode saved = await context.AuthenticationCodes.SingleAsync();
        observations["MatchesSavedAttemptCount"] = ((object? )(5), (object? )(saved.AttemptCount));
        _ = await context.Sessions.AllAsync(row => row.State == "Active");
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task
        ResetPassword_InvalidCodesAndPasswords_MatchesHostResetAsyncRequestStatus2Async()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync();
        ResetPasswordRequest request = host.CreateReset();
        await using AtariGoDbContext context = host.Database.CreateContext();
        string original = await context.Credentials.Where(row => row.UserId == 1).Select(
            row => row.PasswordHash).SingleAsync();
        request.NewPassword = "lowercase";
        _ = (await host.ResetAsync(request)).Status;
        request.NewPassword = RecoveryTestHost.NewPassword;
        request.Confirmation = "Different9";
        _ = (await host.ResetAsync(request)).Status;
        request.Confirmation = request.NewPassword;
        request.Identifier = "Other";
        _ = (await host.ResetAsync(request)).Status;
        request.Identifier = "Owner";
        await context.AuthenticationCodes.ExecuteUpdateAsync(
            setters => setters.SetProperty(row => row.CodeType, "TwoFactor"));
        _ = (await host.ResetAsync(request)).Status;
        await context.AuthenticationCodes.ExecuteUpdateAsync(
            setters => setters.SetProperty(row => row.CodeType, RecoveryCodeProtector.Purpose));
        request.Code = "incorrect";
        for (int attempt = 0; attempt < RecoveryCodeProtector.MaximumAttempts; attempt++)
        {
            Assert.AreEqual(RecoveryStatus.InvalidCode, (await host.ResetAsync(request)).Status);
        }

        _ = (await host.ResetAsync(host.CreateReset())).Status;
        _ = await context.Credentials.Where(row => row.UserId == 1).Select(
            row => row.PasswordHash).SingleAsync();
        AuthenticationCode saved = await context.AuthenticationCodes.SingleAsync();
        _ = await context.Sessions.AllAsync(row => row.State == "Active");
    }


    [TestMethod]
    public async Task ResetPassword_InvalidCodesAndPasswords_HasSavedUsedAtAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync();
        ResetPasswordRequest request = host.CreateReset();
        await using AtariGoDbContext context = host.Database.CreateContext();
        string original = await context.Credentials.Where(row => row.UserId == 1).Select(
            row => row.PasswordHash).SingleAsync();
        request.NewPassword = "lowercase";
        _ = (await host.ResetAsync(request)).Status;
        request.NewPassword = RecoveryTestHost.NewPassword;
        request.Confirmation = "Different9";
        _ = (await host.ResetAsync(request)).Status;
        request.Confirmation = request.NewPassword;
        request.Identifier = "Other";
        _ = (await host.ResetAsync(request)).Status;
        request.Identifier = "Owner";
        await context.AuthenticationCodes.ExecuteUpdateAsync(
            setters => setters.SetProperty(row => row.CodeType, "TwoFactor"));
        _ = (await host.ResetAsync(request)).Status;
        await context.AuthenticationCodes.ExecuteUpdateAsync(
            setters => setters.SetProperty(row => row.CodeType, RecoveryCodeProtector.Purpose));
        request.Code = "incorrect";
        for (int attempt = 0; attempt < RecoveryCodeProtector.MaximumAttempts; attempt++)
        {
            _ = (await host.ResetAsync(request)).Status;
        }

        _ = (await host.ResetAsync(host.CreateReset())).Status;
        _ = await context.Credentials.Where(row => row.UserId == 1).Select(
            row => row.PasswordHash).SingleAsync();
        AuthenticationCode saved = await context.AuthenticationCodes.SingleAsync();
        Assert.IsNotNull(saved.UsedAt);
        _ = await context.Sessions.AllAsync(row => row.State == "Active");
    }


    [TestMethod]
    public async Task ResetPassword_InvalidCodesAndPasswords_AcceptsRowRowStateActiveAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync();
        ResetPasswordRequest request = host.CreateReset();
        await using AtariGoDbContext context = host.Database.CreateContext();
        string original = await context.Credentials.Where(row => row.UserId == 1).Select(
            row => row.PasswordHash).SingleAsync();
        request.NewPassword = "lowercase";
        _ = (await host.ResetAsync(request)).Status;
        request.NewPassword = RecoveryTestHost.NewPassword;
        request.Confirmation = "Different9";
        _ = (await host.ResetAsync(request)).Status;
        request.Confirmation = request.NewPassword;
        request.Identifier = "Other";
        _ = (await host.ResetAsync(request)).Status;
        request.Identifier = "Owner";
        await context.AuthenticationCodes.ExecuteUpdateAsync(
            setters => setters.SetProperty(row => row.CodeType, "TwoFactor"));
        _ = (await host.ResetAsync(request)).Status;
        await context.AuthenticationCodes.ExecuteUpdateAsync(
            setters => setters.SetProperty(row => row.CodeType, RecoveryCodeProtector.Purpose));
        request.Code = "incorrect";
        for (int attempt = 0; attempt < RecoveryCodeProtector.MaximumAttempts; attempt++)
        {
            _ = (await host.ResetAsync(request)).Status;
        }

        _ = (await host.ResetAsync(host.CreateReset())).Status;
        _ = await context.Credentials.Where(row => row.UserId == 1).Select(
            row => row.PasswordHash).SingleAsync();
        AuthenticationCode saved = await context.AuthenticationCodes.SingleAsync();
        Assert.IsTrue(await context.Sessions.AllAsync(row => row.State == "Active"));
    }


    [TestMethod]
    [DataRow("MatchesHostEmailCodesCount")]
    [DataRow("MatchesHostEmailCodesCount2")]
    [DataRow("MatchesHostCreateResetFirstStatus")]
    [DataRow("MatchesResetAsyncHostCreateResetStatus")]
    [DataRow("MatchesHostRequestAsyncStatus")]
    [DataRow("MatchesHostEmailLastMessageBody")]
    [DataRow("MatchesCodesCount")]
    [DataRow("MatchesHostEmailCodesCount3")]
    [DataRow("MatchesFirstLength")]
    public async Task
        RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Unknown");
        observations["MatchesHostEmailCodesCount"] = (
            (object? )(0),
            (object? )(host.Email.Codes.Count));
        await host.RequestAsync();
        string first = host.Email.Codes.Single();
        await host.RequestAsync();
        observations["MatchesHostEmailCodesCount2"] = (
            (object? )(1),
            (object? )(host.Email.Codes.Count));
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        await host.RequestAsync();
        observations["MatchesHostCreateResetFirstStatus"] = (
            (object? )(RecoveryStatus.InvalidCode),
            (object? )((await host.ResetAsync(host.CreateReset(first))).Status));
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        observations["MatchesResetAsyncHostCreateResetStatus"] = (
            (object? )(RecoveryStatus.InvalidCode),
            (object? )((await host.ResetAsync(host.CreateReset())).Status));
        host.Email.FailDelivery = true;
        observations["MatchesHostRequestAsyncStatus"] = (
            (object? )(RecoveryStatus.DeliveryFailed),
            (object? )((await host.RequestAsync()).Status));
        observations["MatchesHostEmailLastMessageBody"] = (
            (object? )(string.Empty),
            (object? )(host.Email.LastMessage!.Body));
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>(
            ).Value.AccountRequestsPerHour = 3;
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        host.Email.FailDelivery = false;
        await host.RequestAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        List<AuthenticationCode> codes = await context.AuthenticationCodes.ToListAsync();
        observations["MatchesCodesCount"] = ((object? )(3), (object? )(codes.Count));
        observations["MatchesHostEmailCodesCount3"] = (
            (object? )(2),
            (object? )(host.Email.Codes.Count));
        _ = host.Services.GetRequiredService<RecoveryCodeProtector>().Matches(
            2,
            first,
            codes[0].CodeHash);
        _ = codes.All(row => row.ExpiresAt - row.CreatedAt == TimeSpan.FromMinutes(10));
        _ = codes.All(row => row.CodeHash.Length == 64 && row.CodeHash != first);
        observations["MatchesFirstLength"] = ((object? )(6), (object? )(first.Length));
        _ = first.All(char.IsAsciiDigit);
        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("HasHostEmailLastMessage")]
    [DataRow("HasCodesLastUsedAt")]
    public async Task
        RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_ProvidesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Unknown");
        await host.RequestAsync();
        string first = host.Email.Codes.Single();
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        await host.RequestAsync();
        _ = (await host.ResetAsync(host.CreateReset(first))).Status;
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        _ = (await host.ResetAsync(host.CreateReset())).Status;
        host.Email.FailDelivery = true;
        _ = (await host.RequestAsync()).Status;
        observations["HasHostEmailLastMessage"] = host.Email.LastMessage;
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>(
            ).Value.AccountRequestsPerHour = 3;
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        host.Email.FailDelivery = false;
        await host.RequestAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        List<AuthenticationCode> codes = await context.AuthenticationCodes.ToListAsync();
        _ = host.Services.GetRequiredService<RecoveryCodeProtector>().Matches(
            2,
            first,
            codes[0].CodeHash);
        _ = codes.All(row => row.ExpiresAt - row.CreatedAt == TimeSpan.FromMinutes(10));
        observations["HasCodesLastUsedAt"] = codes.Last().UsedAt;
        _ = codes.All(row => row.CodeHash.Length == 64 && row.CodeHash != first);
        _ = first.All(char.IsAsciiDigit);
        object? actualObservation = observations[observationName];
        Assert.IsNotNull(actualObservation);
    }


    [TestMethod]
    public async Task
        RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_RejectsMatchesFirstCodesCodeHashAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Unknown");
        await host.RequestAsync();
        string first = host.Email.Codes.Single();
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        await host.RequestAsync();
        _ = (await host.ResetAsync(host.CreateReset(first))).Status;
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        _ = (await host.ResetAsync(host.CreateReset())).Status;
        host.Email.FailDelivery = true;
        _ = (await host.RequestAsync()).Status;
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>(
            ).Value.AccountRequestsPerHour = 3;
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        host.Email.FailDelivery = false;
        await host.RequestAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        List<AuthenticationCode> codes = await context.AuthenticationCodes.ToListAsync();
        Assert.IsFalse(
            host.Services.GetRequiredService<RecoveryCodeProtector>().Matches(
                2,
                first,
                codes[0].CodeHash));
        _ = codes.All(row => row.ExpiresAt - row.CreatedAt == TimeSpan.FromMinutes(10));
        _ = codes.All(row => row.CodeHash.Length == 64 && row.CodeHash != first);
        _ = first.All(char.IsAsciiDigit);
    }


    [TestMethod]
    [DataRow("AcceptsRowCreatedAtTimeSpanFromMinutes")]
    [DataRow("AcceptsLengthRowCodeHashFirst")]
    [DataRow("AcceptsFirstAllCharIsAsciiDigit")]
    public async Task
        RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Unknown");
        await host.RequestAsync();
        string first = host.Email.Codes.Single();
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        await host.RequestAsync();
        _ = (await host.ResetAsync(host.CreateReset(first))).Status;
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        _ = (await host.ResetAsync(host.CreateReset())).Status;
        host.Email.FailDelivery = true;
        _ = (await host.RequestAsync()).Status;
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>(
            ).Value.AccountRequestsPerHour = 3;
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        host.Email.FailDelivery = false;
        await host.RequestAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        List<AuthenticationCode> codes = await context.AuthenticationCodes.ToListAsync();
        _ = host.Services.GetRequiredService<RecoveryCodeProtector>().Matches(
            2,
            first,
            codes[0].CodeHash);
        observations["AcceptsRowCreatedAtTimeSpanFromMinutes"] = codes.All(
            row => row.ExpiresAt - row.CreatedAt == TimeSpan.FromMinutes(10));
        observations["AcceptsLengthRowCodeHashFirst"] = codes.All(
            row => row.CodeHash.Length == 64 && row.CodeHash != first);
        observations["AcceptsFirstAllCharIsAsciiDigit"] = first.All(char.IsAsciiDigit);
        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    public async Task
        ResetPassword_FailedWriteAndConcurrentRequests_ThrowsAsyncHostResetAsyncHostCreateResetAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync();
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailPasswordReset ON dbo.Credentials AFTER UPDATE AS
            THROW 51000, 'Simulated credential write failure.', 1;
            """);
        RpcException failure = await Assert.ThrowsAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        _ = games.IsCurrent(game);
        _ = (await context.AuthenticationCodes.AsNoTracking().SingleAsync()).UsedAt;
        _ = (await context.Credentials.AsNoTracking().FirstAsync()).PasswordChangedAt;
        _ = await context.Sessions.AllAsync(row => row.State == "Active");
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            var savedStateHasher = new PasswordHasher<User>();
            _ = savedStateHasher.VerifyHashedPassword(
                savedStateUser,
                savedStateUser.Credential!.PasswordHash,
                RecoveryTestHost.NewPassword);
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync();
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync();
            using IServiceScope savedStateScope = host.Services.CreateScope();
            _ = await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                ).ValidateSessionAsync(
                "Owner",
                CancellationToken.None);
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status;
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status;
        }
    }


    [TestMethod]
    [DataRow("MatchesFailureStatusCode")]
    [DataRow("MatchesTrailersGetValueGrpcFailureCodesTrailerKey")]
    [DataRow("MatchesResultStatusRecoveryStatusReset")]
    [DataRow("MatchesResultStatusRecoveryStatusInvalidCode")]
    [DataRow("MatchesCredentialPasswordHashRecoveryTestHostNewPassword")]
    [DataRow("MatchesRowRowStateSingleAsync")]
    [DataRow("MatchesRowRowStateSingleAsync2")]
    [DataRow("MatchesOriginalPasswordCancellationTokenNoneStatus")]
    [DataRow("MatchesNewPasswordCancellationTokenNoneStatus")]
    public async Task ResetPassword_FailedWriteAndConcurrentRequests_MatchesExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, (object? Value0, object? Value1)>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync();
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailPasswordReset ON dbo.Credentials AFTER UPDATE AS
            THROW 51000, 'Simulated credential write failure.', 1;
            """);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        observations["MatchesFailureStatusCode"] = (
            (object? )(StatusCode.Unavailable),
            (object? )(failure.StatusCode));
        observations["MatchesTrailersGetValueGrpcFailureCodesTrailerKey"] = (
            (object? )(GrpcFailureCodes.ServerUnavailable),
            (object? )(failure.Trailers.GetValue(GrpcFailureCodes.TrailerKey)));
        _ = games.IsCurrent(game);
        _ = (await context.AuthenticationCodes.AsNoTracking().SingleAsync()).UsedAt;
        _ = (await context.Credentials.AsNoTracking().FirstAsync()).PasswordChangedAt;
        _ = await context.Sessions.AllAsync(row => row.State == "Active");
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));
        observations["MatchesResultStatusRecoveryStatusReset"] = (
            (object? )(1),
            (object? )(results.Count(result => result.Status == RecoveryStatus.Reset)));
        observations["MatchesResultStatusRecoveryStatusInvalidCode"] = (
            (object? )(1),
            (object? )(results.Count(result => result.Status == RecoveryStatus.InvalidCode)));
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            var savedStateHasher = new PasswordHasher<User>();
            observations["MatchesCredentialPasswordHashRecoveryTestHostNewPassword"] = (
                (object? )(PasswordVerificationResult.Success),
                (object? )(savedStateHasher.VerifyHashedPassword(
                    savedStateUser,
                    savedStateUser.Credential!.PasswordHash,
                    RecoveryTestHost.NewPassword)));
            observations["MatchesRowRowStateSingleAsync"] = (
                (object? )("Revoked"),
                (object? )(await savedStateContext.Sessions.Where(
                    row => row.UserId == 1).Select(row => row.State).SingleAsync()));
            observations["MatchesRowRowStateSingleAsync2"] = (
                (object? )("Active"),
                (object? )(await savedStateContext.Sessions.Where(
                    row => row.UserId == 2).Select(row => row.State).SingleAsync()));
            using IServiceScope savedStateScope = host.Services.CreateScope();
            _ = await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                ).ValidateSessionAsync(
                "Owner",
                CancellationToken.None);
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            observations["MatchesOriginalPasswordCancellationTokenNoneStatus"] = (
                (object? )(LoginStatus.InvalidCredentials),
                (object? )((await savedStateLogin.LoginAsync(
                    new LoginCommand {
                        Identifier = "Owner",
                        Password = RecoveryTestHost.OriginalPassword },
                    CancellationToken.None)).Status));
            observations["MatchesNewPasswordCancellationTokenNoneStatus"] = (
                (object? )(LoginStatus.ChallengeRequired),
                (object? )((await savedStateLogin.LoginAsync(
                    new LoginCommand {
                        Identifier = "Owner",
                        Password = RecoveryTestHost.NewPassword },
                    CancellationToken.None)).Status));
        }

        (object? expectedObservation, object? actualObservation) = observations[observationName];
        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    public async Task ResetPassword_FailedWriteAndConcurrentRequests_RejectsGameIsRevokedAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync();
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailPasswordReset ON dbo.Credentials AFTER UPDATE AS
            THROW 51000, 'Simulated credential write failure.', 1;
            """);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        Assert.IsFalse(game.IsRevoked);
        _ = games.IsCurrent(game);
        _ = (await context.AuthenticationCodes.AsNoTracking().SingleAsync()).UsedAt;
        _ = (await context.Credentials.AsNoTracking().FirstAsync()).PasswordChangedAt;
        _ = await context.Sessions.AllAsync(row => row.State == "Active");
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            var savedStateHasher = new PasswordHasher<User>();
            _ = savedStateHasher.VerifyHashedPassword(
                savedStateUser,
                savedStateUser.Credential!.PasswordHash,
                RecoveryTestHost.NewPassword);
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync();
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync();
            using IServiceScope savedStateScope = host.Services.CreateScope();
            _ = await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                ).ValidateSessionAsync(
                "Owner",
                CancellationToken.None);
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status;
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status;
        }
    }


    [TestMethod]
    [DataRow("AcceptsGamesIsCurrentGame")]
    [DataRow("AcceptsRowRowStateActive")]
    public async Task ResetPassword_FailedWriteAndConcurrentRequests_AcceptsExpectedConditionsAsync(
        string observationName)
    {
        var observations = new Dictionary<string, bool?>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync();
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailPasswordReset ON dbo.Credentials AFTER UPDATE AS
            THROW 51000, 'Simulated credential write failure.', 1;
            """);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        observations["AcceptsGamesIsCurrentGame"] = games.IsCurrent(game);
        _ = (await context.AuthenticationCodes.AsNoTracking().SingleAsync()).UsedAt;
        _ = (await context.Credentials.AsNoTracking().FirstAsync()).PasswordChangedAt;
        observations["AcceptsRowRowStateActive"] = await context.Sessions.AllAsync(
            row => row.State == "Active");
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            var savedStateHasher = new PasswordHasher<User>();
            _ = savedStateHasher.VerifyHashedPassword(
                savedStateUser,
                savedStateUser.Credential!.PasswordHash,
                RecoveryTestHost.NewPassword);
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync();
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync();
            using IServiceScope savedStateScope = host.Services.CreateScope();
            _ = await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                ).ValidateSessionAsync(
                "Owner",
                CancellationToken.None);
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status;
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status;
        }

        bool? actualObservation = observations[observationName];
        Assert.IsTrue(actualObservation);
    }


    [TestMethod]
    [DataRow("OmitsAuthenticationCodesAsNoTrackingSingleAsyncUsedAt")]
    [DataRow("OmitsCredentialsAsNoTrackingFirstAsyncPasswordChangedAt")]
    [DataRow("OmitsValidateSessionAsyncOwnerCancellationTokenNone")]
    public async Task ResetPassword_FailedWriteAndConcurrentRequests_OmitsExpectedValuesAsync(
        string observationName)
    {
        var observations = new Dictionary<string, object?>();
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync();
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailPasswordReset ON dbo.Credentials AFTER UPDATE AS
            THROW 51000, 'Simulated credential write failure.', 1;
            """);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        _ = games.IsCurrent(game);
        observations["OmitsAuthenticationCodesAsNoTrackingSingleAsyncUsedAt"] = (await context.AuthenticationCodes.AsNoTracking(
            ).SingleAsync()).UsedAt;
        observations["OmitsCredentialsAsNoTrackingFirstAsyncPasswordChangedAt"] = (await context.Credentials.AsNoTracking(
            ).FirstAsync()).PasswordChangedAt;
        _ = await context.Sessions.AllAsync(row => row.State == "Active");
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            var savedStateHasher = new PasswordHasher<User>();
            _ = savedStateHasher.VerifyHashedPassword(
                savedStateUser,
                savedStateUser.Credential!.PasswordHash,
                RecoveryTestHost.NewPassword);
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync();
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync();
            using IServiceScope savedStateScope = host.Services.CreateScope();
            observations["OmitsValidateSessionAsyncOwnerCancellationTokenNone"] = await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                ).ValidateSessionAsync(
                "Owner",
                CancellationToken.None);
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status;
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status;
        }

        object? actualObservation = observations[observationName];
        Assert.IsNull(actualObservation);
    }


    [TestMethod]
    public async Task
        ResetPassword_FailedWriteAndConcurrentRequests_HasSavedStateUserCredentialPasswordChangedAtAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync();
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        await using AtariGoDbContext context = host.Database.CreateContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.FailPasswordReset ON dbo.Credentials AFTER UPDATE AS
            THROW 51000, 'Simulated credential write failure.', 1;
            """);
        RpcException failure = await ExceptionRecorder.RecordAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        _ = games.IsCurrent(game);
        _ = (await context.AuthenticationCodes.AsNoTracking().SingleAsync()).UsedAt;
        _ = (await context.Credentials.AsNoTracking().FirstAsync()).PasswordChangedAt;
        _ = await context.Sessions.AllAsync(row => row.State == "Active");
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));
        {
            await using AtariGoDbContext savedStateContext = host.Database.CreateContext();
            User savedStateUser = await savedStateContext.Users.Include(
                row => row.Credential).SingleAsync(
                row => row.UserId == 1);
            Assert.IsNotNull(savedStateUser.Credential!.PasswordChangedAt);
            var savedStateHasher = new PasswordHasher<User>();
            _ = savedStateHasher.VerifyHashedPassword(
                savedStateUser,
                savedStateUser.Credential.PasswordHash,
                RecoveryTestHost.NewPassword);
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync();
            _ = await savedStateContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync();
            using IServiceScope savedStateScope = host.Services.CreateScope();
            _ = await savedStateScope.ServiceProvider.GetRequiredService<ISessionService>(
                ).ValidateSessionAsync(
                "Owner",
                CancellationToken.None);
            IAuthenticationService savedStateLogin = savedStateScope.ServiceProvider.GetRequiredService<IAuthenticationService>(
                );
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status;
            _ = (await savedStateLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status;
        }
    }


    private static GameSessionDefinition CreateGame()
    {
        return new GameSessionDefinition
        {
            GameId = 1,
            CaptureGoal = 1,
            GameTimeSeconds = 300,
            TurnTimeSeconds = 30,
            Player = new GameSessionParticipant("user:1", "Owner", "Black"),
            Opponent = new GameSessionParticipant("user:2", "Other", "White")
        };
    }
}