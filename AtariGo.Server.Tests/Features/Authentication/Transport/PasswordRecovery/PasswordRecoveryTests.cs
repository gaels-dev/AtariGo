using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Features.Games.Application.Sessions;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;

using AtariGo.Server.Tests.Support;

namespace AtariGo.Server.Tests.Features.Authentication.Transport.PasswordRecovery;

[TestClass]
[TestCategory("Integration")]
public sealed class PasswordRecoveryTests
{

    [TestMethod]
    public async Task ResetPassword_ValidCode_ConfirmsStreamResponseStreamMoveNextAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });

        Assert.IsTrue(await stream.ResponseStream.MoveNext(CancellationToken.None));
    }

    [TestMethod]
    public async Task ResetPassword_ValidCode_ThrowsRpcExceptionAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());

        await Assert.ThrowsAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));
    }

    [TestMethod]
    public async Task ResetPassword_ValidCode_ReturnsResetResultStatusAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));

        Assert.AreEqual(RecoveryStatus.Reset, result.Status);
    }

    [TestMethod]
    public async Task ResetPassword_ValidCode_ReturnsInvalidCodeReusedStatusAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));

        Assert.AreEqual(RecoveryStatus.InvalidCode, reused.Status);
    }

    [TestMethod]
    public async Task ResetPassword_ValidCode_ReturnsUnauthenticatedEndedStatusCodeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));

        Assert.AreEqual(StatusCode.Unauthenticated, ended?.StatusCode);
    }

    [TestMethod]
    public async Task
    ResetPassword_ValidCode_ReturnsCredentialRevokedTrailerAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));

        Assert.AreEqual(
            GrpcFailureCodes.CredentialRevoked,
            ended?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
    }

    [TestMethod]
    public async Task
    ResetPassword_ValidCode_ConfirmsGameRevocationTokenIsCancellationRequestedAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));

        Assert.IsTrue(game.RevocationToken.IsCancellationRequested);
    }

    [TestMethod]
    public async Task ResetPassword_ValidCode_RejectsGamesIsCurrentGameAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));

        Assert.IsFalse(games.IsCurrent(game));
    }

    [TestMethod]
    public async Task ResetPassword_ValidCode_ProvidesHostEmailLastMessageAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));

        Assert.IsNotNull(host.Email.LastMessage);
    }

    [TestMethod]
    public async Task ResetPassword_ValidCode_LeavesHostEmailLastMessageBodyEmptyAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));

        Assert.AreEqual(string.Empty, host.Email.LastMessage?.Body);
    }

    [TestMethod]
    public async Task ResetPassword_ValidCode_ProvidesSavedUserCredentialPasswordChangedAtAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);

        Assert.IsNotNull(savedUser.Credential!.PasswordChangedAt);
    }

    [TestMethod]
    public async Task
    ResetPassword_ValidCode_ReturnsSuccessSavedHasherVerifyHashedPasswordSavedUserSaAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();

        Assert.AreEqual(
            PasswordVerificationResult.Success,
            savedHasher.VerifyHashedPassword(
                savedUser,
                savedUser.Credential?.PasswordHash ?? string.Empty,
                RecoveryTestHost.NewPassword));
    }

    [TestMethod]
    public async Task ResetPassword_ValidCode_ReturnsRevokedSavedContextSessionsAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();

        Assert.AreEqual(
            "Revoked",
            await savedContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync());
    }

    [TestMethod]
    public async Task ResetPassword_ValidCode_ReturnsActiveSavedContextSessionsAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();
        await savedContext.Sessions.Where(
            row => row.UserId == 1).Select(row => row.State).SingleAsync();

        Assert.AreEqual(
            "Active",
            await savedContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync());
    }

    [TestMethod]
    public async Task
    ResetPassword_ValidCode_LeavesSavedScopeServiceProviderGetRequiredServicUnsetAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();
        await savedContext.Sessions.Where(
            row => row.UserId == 1).Select(row => row.State).SingleAsync();
        await savedContext.Sessions.Where(
            row => row.UserId == 2).Select(row => row.State).SingleAsync();
        using IServiceScope savedScope = host.Services.CreateScope();

        Assert.IsNull(
            await savedScope.ServiceProvider.GetRequiredService<ISessionService>()
                .ValidateSessionAsync(
                "Owner",
                CancellationToken.None));
    }

    [TestMethod]
    public async Task
    ResetPassword_ValidCode_RejectsPreviousPasswordAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();
        await savedContext.Sessions.Where(
            row => row.UserId == 1).Select(row => row.State).SingleAsync();
        await savedContext.Sessions.Where(
            row => row.UserId == 2).Select(row => row.State).SingleAsync();
        using IServiceScope savedScope = host.Services.CreateScope();
        await savedScope.ServiceProvider.GetRequiredService<ISessionService>().ValidateSessionAsync(
            "Owner",
            CancellationToken.None);
        IAuthenticationService savedLogin =
            savedScope.ServiceProvider.GetRequiredService<IAuthenticationService>();

        Assert.AreEqual(
            LoginStatus.InvalidCredentials,
            (await savedLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status);
    }

    [TestMethod]
    public async Task
    ResetPassword_ValidCode_AcceptsNewPasswordAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync("Owner@example.test");
        var sessions = new Contracts.Session.SessionClient(host.Channel);
        using AsyncDuplexStreamingCall<SessionClientEvent, SessionServerEvent> stream =
            sessions.Connect(
            new Metadata { { "authorization", "Bearer Owner" } },
            deadline: DateTime.UtcNow.AddSeconds(60));
        await stream.RequestStream.WriteAsync(
            new SessionClientEvent { ClientConnected = new ClientConnected() });
        await stream.ResponseStream.MoveNext(CancellationToken.None);
        IGameSessionRegistry games = host.Services.GetRequiredService<IGameSessionRegistry>();
        using GameSessionConnection game = games.Connect(CreateGame());
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset());
        PasswordRecoveryResponse reused = await host.ResetAsync(host.CreateReset());
        RpcException? ended = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => stream.ResponseStream.MoveNext(CancellationToken.None));
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();
        await savedContext.Sessions.Where(
            row => row.UserId == 1).Select(row => row.State).SingleAsync();
        await savedContext.Sessions.Where(
            row => row.UserId == 2).Select(row => row.State).SingleAsync();
        using IServiceScope savedScope = host.Services.CreateScope();
        await savedScope.ServiceProvider.GetRequiredService<ISessionService>().ValidateSessionAsync(
            "Owner",
            CancellationToken.None);
        IAuthenticationService savedLogin =
            savedScope.ServiceProvider.GetRequiredService<IAuthenticationService>();
        await AttemptPreviousPasswordAsync(savedLogin);

        Assert.AreEqual(
            LoginStatus.ChallengeRequired,
            (await savedLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status);
    }

    [TestMethod]
    public async Task ResetPassword_PreviouslyIssuedCode_ReturnsResetResultStatusAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        context.AuthenticationCodes.Add(
            new AuthenticationCode {
                UserId = 1,
                CodeType = "PasswordReset",
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(
                10),
                CodeHash = "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782" });
        await context.SaveChangesAsync();
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset("012345"));

        Assert.AreEqual(RecoveryStatus.Reset, result.Status);
    }

    [TestMethod]
    public async Task ResetPassword_PreviouslyIssuedCode_LeavesHostEmailCodesEmptyAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        context.AuthenticationCodes.Add(
            new AuthenticationCode {
                UserId = 1,
                CodeType = "PasswordReset",
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(
                10),
                CodeHash = "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782" });
        await context.SaveChangesAsync();
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset("012345"));

        Assert.IsEmpty(host.Email.Codes);
    }

    [TestMethod]
    public async Task ResetPassword_PreviouslyIssuedCode_ProvidesContextAuthenticationCodesAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        context.AuthenticationCodes.Add(
            new AuthenticationCode {
                UserId = 1,
                CodeType = "PasswordReset",
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(
                10),
                CodeHash = "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782" });
        await context.SaveChangesAsync();
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset("012345"));

        Assert.IsNotNull(
            await context.AuthenticationCodes.AsNoTracking().Select(
                code => code.UsedAt).SingleAsync());
    }

    [TestMethod]
    public async Task
    ResetPassword_PreviouslyIssuedCode_ProvidesSavedUserCredentialPasswordChangedAtAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        context.AuthenticationCodes.Add(
            new AuthenticationCode {
                UserId = 1,
                CodeType = "PasswordReset",
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(
                10),
                CodeHash = "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782" });
        await context.SaveChangesAsync();
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset("012345"));
        await context.AuthenticationCodes.AsNoTracking().Select(code => code.UsedAt).SingleAsync();
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);

        Assert.IsNotNull(savedUser.Credential!.PasswordChangedAt);
    }

    [TestMethod]
    public async Task
    ResetPassword_PreviouslyIssuedCode_StoresNewPasswordHashAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        context.AuthenticationCodes.Add(
            new AuthenticationCode {
                UserId = 1,
                CodeType = "PasswordReset",
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(
                10),
                CodeHash = "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782" });
        await context.SaveChangesAsync();
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset("012345"));
        await context.AuthenticationCodes.AsNoTracking().Select(code => code.UsedAt).SingleAsync();
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();

        Assert.AreEqual(
            PasswordVerificationResult.Success,
            savedHasher.VerifyHashedPassword(
                savedUser,
                savedUser.Credential?.PasswordHash ?? string.Empty,
                RecoveryTestHost.NewPassword));
    }

    [TestMethod]
    public async Task ResetPassword_PreviouslyIssuedCode_ReturnsRevokedSavedContextSessionsAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        context.AuthenticationCodes.Add(
            new AuthenticationCode {
                UserId = 1,
                CodeType = "PasswordReset",
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(
                10),
                CodeHash = "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782" });
        await context.SaveChangesAsync();
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset("012345"));
        await context.AuthenticationCodes.AsNoTracking().Select(code => code.UsedAt).SingleAsync();
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();

        Assert.AreEqual(
            "Revoked",
            await savedContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync());
    }

    [TestMethod]
    public async Task ResetPassword_PreviouslyIssuedCode_ReturnsActiveSavedContextSessionsAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        context.AuthenticationCodes.Add(
            new AuthenticationCode {
                UserId = 1,
                CodeType = "PasswordReset",
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(
                10),
                CodeHash = "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782" });
        await context.SaveChangesAsync();
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset("012345"));
        await context.AuthenticationCodes.AsNoTracking().Select(code => code.UsedAt).SingleAsync();
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();
        await savedContext.Sessions.Where(
            row => row.UserId == 1).Select(row => row.State).SingleAsync();

        Assert.AreEqual(
            "Active",
            await savedContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync());
    }

    [TestMethod]
    public async Task
    ResetPassword_PreviouslyIssuedCode_RevokesPreviousSessionAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        context.AuthenticationCodes.Add(
            new AuthenticationCode {
                UserId = 1,
                CodeType = "PasswordReset",
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(
                10),
                CodeHash = "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782" });
        await context.SaveChangesAsync();
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset("012345"));
        await context.AuthenticationCodes.AsNoTracking().Select(code => code.UsedAt).SingleAsync();
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();
        await savedContext.Sessions.Where(
            row => row.UserId == 1).Select(row => row.State).SingleAsync();
        await savedContext.Sessions.Where(
            row => row.UserId == 2).Select(row => row.State).SingleAsync();
        using IServiceScope savedScope = host.Services.CreateScope();

        Assert.IsNull(
            await savedScope.ServiceProvider.GetRequiredService<ISessionService>()
                .ValidateSessionAsync(
                "Owner",
                CancellationToken.None));
    }

    [TestMethod]
    public async Task
    ResetPassword_PreviouslyIssuedCode_RejectsPreviousPasswordAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        context.AuthenticationCodes.Add(
            new AuthenticationCode {
                UserId = 1,
                CodeType = "PasswordReset",
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(
                10),
                CodeHash = "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782" });
        await context.SaveChangesAsync();
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset("012345"));
        await context.AuthenticationCodes.AsNoTracking().Select(code => code.UsedAt).SingleAsync();
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();
        await savedContext.Sessions.Where(
            row => row.UserId == 1).Select(row => row.State).SingleAsync();
        await savedContext.Sessions.Where(
            row => row.UserId == 2).Select(row => row.State).SingleAsync();
        using IServiceScope savedScope = host.Services.CreateScope();
        await savedScope.ServiceProvider.GetRequiredService<ISessionService>().ValidateSessionAsync(
            "Owner",
            CancellationToken.None);
        IAuthenticationService savedLogin =
            savedScope.ServiceProvider.GetRequiredService<IAuthenticationService>();

        Assert.AreEqual(
            LoginStatus.InvalidCredentials,
            (await savedLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status);
    }

    [TestMethod]
    public async Task
    ResetPassword_PreviouslyIssuedCode_AcceptsNewPasswordAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        DateTime now = host.Clock.GetUtcNow().UtcDateTime;
        context.AuthenticationCodes.Add(
            new AuthenticationCode {
                UserId = 1,
                CodeType = "PasswordReset",
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(
                10),
                CodeHash = "9C21EEE35502E4CBF0C2DFBA1870C282A043C1B23AE366B2A129D415E59C1782" });
        await context.SaveChangesAsync();
        PasswordRecoveryResponse result = await host.ResetAsync(host.CreateReset("012345"));
        await context.AuthenticationCodes.AsNoTracking().Select(code => code.UsedAt).SingleAsync();
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();
        await savedContext.Sessions.Where(
            row => row.UserId == 1).Select(row => row.State).SingleAsync();
        await savedContext.Sessions.Where(
            row => row.UserId == 2).Select(row => row.State).SingleAsync();
        using IServiceScope savedScope = host.Services.CreateScope();
        await savedScope.ServiceProvider.GetRequiredService<ISessionService>().ValidateSessionAsync(
            "Owner",
            CancellationToken.None);
        IAuthenticationService savedLogin =
            savedScope.ServiceProvider.GetRequiredService<IAuthenticationService>();
        await AttemptPreviousPasswordAsync(savedLogin);

        Assert.AreEqual(
            LoginStatus.ChallengeRequired,
            (await savedLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status);
    }

    [TestMethod]
    public async Task ResetPassword_InvalidCodesAndPasswords_PreservesCredentialAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        await host.RequestAsync();
        ResetPasswordRequest request = host.CreateReset();
        await using AtariGoDbContext context = host.Database.CreateContext();
        string original = await context.Credentials.Where(row => row.UserId == 1)
            .Select(row => row.PasswordHash).SingleAsync();
        request.NewPassword = "lowercase";
        Assert.AreEqual(RecoveryStatus.InvalidPassword, (await host.ResetAsync(request)).Status);
        request.NewPassword = RecoveryTestHost.NewPassword;
        request.Confirmation = "Different9";
        Assert.AreEqual(RecoveryStatus.ConfirmationMismatch,
            (await host.ResetAsync(request)).Status);
        request.Confirmation = request.NewPassword;
        request.Identifier = "Other";
        Assert.AreEqual(RecoveryStatus.InvalidCode, (await host.ResetAsync(request)).Status);
        request.Identifier = "Owner";
        await context.AuthenticationCodes.ExecuteUpdateAsync(setters => setters
            .SetProperty(row => row.CodeType, "TwoFactor"));
        Assert.AreEqual(RecoveryStatus.InvalidCode, (await host.ResetAsync(request)).Status);
        await context.AuthenticationCodes.ExecuteUpdateAsync(setters => setters
            .SetProperty(row => row.CodeType, RecoveryCodeProtector.Purpose));
        request.Code = "incorrect";
        for (int attempt = 0; attempt < RecoveryCodeProtector.MaximumAttempts; attempt++)
        {
            Assert.AreEqual(RecoveryStatus.InvalidCode, (await host.ResetAsync(request)).Status);
        }
        Assert.AreEqual(RecoveryStatus.InvalidCode,
            (await host.ResetAsync(host.CreateReset())).Status);
        Assert.AreEqual(original, await context.Credentials.Where(row => row.UserId == 1)
            .Select(row => row.PasswordHash).SingleAsync());
        AuthenticationCode saved = await context.AuthenticationCodes.SingleAsync();
        Assert.AreEqual(5, saved.AttemptCount);
        Assert.IsNotNull(saved.UsedAt);
        Assert.IsTrue(await context.Sessions.AllAsync(row => row.State == "Active"));
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_LeavesHostEmailCodesEmptyAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");

        Assert.IsEmpty(host.Email.Codes);
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_ReturnsResendDelayAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();

        Assert.AreEqual(30, known.ResendAfterSeconds);
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_PreservesExpectedUnknownAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();

        Assert.AreEqual(known, unknown);
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_SendsOnlyInitialCodeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();

        Assert.HasCount(1, host.Email.Codes);
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_RejectsReplacedCodeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.RequestAsync();

        Assert.AreEqual(
            RecoveryStatus.InvalidCode,
            (await host.ResetAsync(host.CreateReset(first))).Status);
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_RejectsExpiredCodeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.RequestAsync();
        await host.ResetAsync(host.CreateReset(first));
        host.Clock.Advance(TimeSpan.FromMinutes(10));

        Assert.AreEqual(
            RecoveryStatus.InvalidCode,
            (await host.ResetAsync(host.CreateReset())).Status);
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_ReportsFailedDeliveryAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.RequestAsync();
        await host.ResetAsync(host.CreateReset(first));
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        await host.ResetAsync(host.CreateReset());
        host.Email.FailDelivery = true;

        Assert.AreEqual(RecoveryStatus.DeliveryFailed, (await host.RequestAsync()).Status);
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_ProvidesHostEmailLastMessageAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.RequestAsync();
        await host.ResetAsync(host.CreateReset(first));
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        await host.ResetAsync(host.CreateReset());
        host.Email.FailDelivery = true;
        await host.RequestAsync();

        Assert.IsNotNull(host.Email.LastMessage);
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_ClearsEmailBodyAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.RequestAsync();
        await host.ResetAsync(host.CreateReset(first));
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        await host.ResetAsync(host.CreateReset());
        host.Email.FailDelivery = true;
        await host.RequestAsync();

        Assert.AreEqual(string.Empty, host.Email.LastMessage?.Body);
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_KeepsExpectedCodesCountAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.RequestAsync();
        await host.ResetAsync(host.CreateReset(first));
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        await host.ResetAsync(host.CreateReset());
        host.Email.FailDelivery = true;
        await host.RequestAsync();
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>()
            .Value.AccountRequestsPerHour = 3;
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        host.Email.FailDelivery = false;
        await host.RequestAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        List<AuthenticationCode> codes = await context.AuthenticationCodes.ToListAsync();

        Assert.HasCount(3, codes);
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_DeliversReplacementCodeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.RequestAsync();
        await host.ResetAsync(host.CreateReset(first));
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        await host.ResetAsync(host.CreateReset());
        host.Email.FailDelivery = true;
        await host.RequestAsync();
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>()
            .Value.AccountRequestsPerHour = 3;
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        host.Email.FailDelivery = false;
        await host.RequestAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        List<AuthenticationCode> codes = await context.AuthenticationCodes.ToListAsync();

        Assert.HasCount(2, host.Email.Codes);
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_BindsCodeToOwnerAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.RequestAsync();
        await host.ResetAsync(host.CreateReset(first));
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        await host.ResetAsync(host.CreateReset());
        host.Email.FailDelivery = true;
        await host.RequestAsync();
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>()
            .Value.AccountRequestsPerHour = 3;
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
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_PreservesCodeLifetimeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.RequestAsync();
        await host.ResetAsync(host.CreateReset(first));
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        await host.ResetAsync(host.CreateReset());
        host.Email.FailDelivery = true;
        await host.RequestAsync();
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>()
            .Value.AccountRequestsPerHour = 3;
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        host.Email.FailDelivery = false;
        await host.RequestAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        List<AuthenticationCode> codes = await context.AuthenticationCodes.ToListAsync();
        host.Services.GetRequiredService<RecoveryCodeProtector>().Matches(
            2,
            first,
            codes[0].CodeHash);

        Assert.IsTrue(codes.All(row => row.ExpiresAt - row.CreatedAt == TimeSpan.FromMinutes(10)));
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_ProvidesCodesLastUsedAtAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.RequestAsync();
        await host.ResetAsync(host.CreateReset(first));
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        await host.ResetAsync(host.CreateReset());
        host.Email.FailDelivery = true;
        await host.RequestAsync();
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>()
            .Value.AccountRequestsPerHour = 3;
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        host.Email.FailDelivery = false;
        await host.RequestAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        List<AuthenticationCode> codes = await context.AuthenticationCodes.ToListAsync();
        host.Services.GetRequiredService<RecoveryCodeProtector>().Matches(
            2,
            first,
            codes[0].CodeHash);

        Assert.IsNotNull(codes.Last().UsedAt);
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_StoresExpectedHashLengthAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.RequestAsync();
        await host.ResetAsync(host.CreateReset(first));
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        await host.ResetAsync(host.CreateReset());
        host.Email.FailDelivery = true;
        await host.RequestAsync();
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>()
            .Value.AccountRequestsPerHour = 3;
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        host.Email.FailDelivery = false;
        await host.RequestAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        List<AuthenticationCode> codes = await context.AuthenticationCodes.ToListAsync();
        host.Services.GetRequiredService<RecoveryCodeProtector>().Matches(
            2,
            first,
            codes[0].CodeHash);

        Assert.IsTrue(codes.All(row => row.CodeHash.Length == 64));
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_DoesNotStorePlaintextCodeAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.RequestAsync();
        await host.ResetAsync(host.CreateReset(first));
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        await host.ResetAsync(host.CreateReset());
        host.Email.FailDelivery = true;
        await host.RequestAsync();
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>()
            .Value.AccountRequestsPerHour = 3;
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        host.Email.FailDelivery = false;
        await host.RequestAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        List<AuthenticationCode> codes = await context.AuthenticationCodes.ToListAsync();
        host.Services.GetRequiredService<RecoveryCodeProtector>().Matches(
            2,
            first,
            codes[0].CodeHash);

        Assert.IsTrue(codes.All(row => row.CodeHash != first));
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_PreservesExpectedFirstLengthAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.RequestAsync();
        await host.ResetAsync(host.CreateReset(first));
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        await host.ResetAsync(host.CreateReset());
        host.Email.FailDelivery = true;
        await host.RequestAsync();
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>()
            .Value.AccountRequestsPerHour = 3;
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        host.Email.FailDelivery = false;
        await host.RequestAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        List<AuthenticationCode> codes = await context.AuthenticationCodes.ToListAsync();
        host.Services.GetRequiredService<RecoveryCodeProtector>().Matches(
            2,
            first,
            codes[0].CodeHash);

        Assert.AreEqual(6, first.Length);
    }

    [TestMethod]
    public async Task
    RequestPasswordRecovery_ResendExpiryAndDeliveryFailure_IssuesOnlyAsciiDigitsAsync()
    {
        await using RecoveryTestHost host = await RecoveryTestHost.CreateAsync();
        PasswordRecoveryResponse unknown = await host.RequestAsync("Unknown");
        PasswordRecoveryResponse known = await host.RequestAsync();
        string first = host.Email.Codes.Single();
        host.Clock.Advance(TimeSpan.FromSeconds(29));
        await host.RequestAsync();
        host.Clock.Advance(TimeSpan.FromSeconds(1));
        await host.RequestAsync();
        await host.ResetAsync(host.CreateReset(first));
        host.Clock.Advance(TimeSpan.FromMinutes(10));
        await host.ResetAsync(host.CreateReset());
        host.Email.FailDelivery = true;
        await host.RequestAsync();
        host.Services.GetRequiredService<IOptions<PasswordRecoveryOptions>>()
            .Value.AccountRequestsPerHour = 3;
        host.Clock.Advance(TimeSpan.FromSeconds(60));
        host.Email.FailDelivery = false;
        await host.RequestAsync();
        await using AtariGoDbContext context = host.Database.CreateContext();
        List<AuthenticationCode> codes = await context.AuthenticationCodes.ToListAsync();
        host.Services.GetRequiredService<RecoveryCodeProtector>().Matches(
            2,
            first,
            codes[0].CodeHash);

        Assert.IsTrue(first.All(char.IsAsciiDigit));
    }

    [TestMethod]
    public async Task ResetPassword_FailedWriteAndConcurrentRequests_ThrowsRpcExceptionAsync()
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

        await Assert.ThrowsAsync<RpcException>(() => host.ResetAsync(host.CreateReset()));
    }

    [TestMethod]
    public async Task
    ResetPassword_FailedWriteAndConcurrentRequests_ReturnsUnavailableFailureStatusCodeAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));

        Assert.AreEqual(StatusCode.Unavailable, failure?.StatusCode);
    }

    [TestMethod]
    public async Task
    ResetPassword_FailedWriteAndConcurrentRequests_ReturnsUnavailableTrailerAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));

        Assert.AreEqual(
            GrpcFailureCodes.ServerUnavailable,
            failure?.Trailers.GetValue(GrpcFailureCodes.TrailerKey));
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));

        Assert.IsFalse(game.IsRevoked);
    }

    [TestMethod]
    public async Task
    ResetPassword_FailedWriteAndConcurrentRequests_ConfirmsGamesIsCurrentGameAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));

        Assert.IsTrue(games.IsCurrent(game));
    }

    [TestMethod]
    public async Task
    ResetPassword_FailedWriteAndConcurrentRequests_DoesNotConsumeCodeAfterFailureAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));

        Assert.IsNull((await context.AuthenticationCodes.AsNoTracking().SingleAsync()).UsedAt);
    }

    [TestMethod]
    public async Task
    ResetPassword_FailedWriteAndConcurrentRequests_DoesNotChangePasswordAfterFailureAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));

        Assert.IsNull((await context.Credentials.AsNoTracking().FirstAsync()).PasswordChangedAt);
    }

    [TestMethod]
    public async Task
    ResetPassword_FailedWriteAndConcurrentRequests_KeepsSessionsActiveAfterFailureAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));

        Assert.IsTrue(await context.Sessions.AllAsync(row => row.State == "Active"));
    }

    [TestMethod]
    public async Task ResetPassword_FailedWriteAndConcurrentRequests_IncludesSingleResultsAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));

        Assert.ContainsSingle(result => result.Status == RecoveryStatus.Reset, results);
    }

    [TestMethod]
    public async Task
    ResetPassword_FailedWriteAndConcurrentRequests_IncludesSingleResultsAfterRetryAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));

        Assert.ContainsSingle(result => result.Status == RecoveryStatus.InvalidCode, results);
    }

    [TestMethod]
    public async Task
    ResetPassword_FailedWriteAndConcurrentRequests_RecordsPasswordChangeAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);

        Assert.IsNotNull(savedUser.Credential!.PasswordChangedAt);
    }

    [TestMethod]
    public async Task
    ResetPassword_FailedWriteAndConcurrentRequests_StoresNewPasswordHashAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();

        Assert.AreEqual(
            PasswordVerificationResult.Success,
            savedHasher.VerifyHashedPassword(
                savedUser,
                savedUser.Credential?.PasswordHash ?? string.Empty,
                RecoveryTestHost.NewPassword));
    }

    [TestMethod]
    public async Task
    ResetPassword_FailedWriteAndConcurrentRequests_ReturnsRevokedSavedContextSessionsAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();

        Assert.AreEqual(
            "Revoked",
            await savedContext.Sessions.Where(
                row => row.UserId == 1).Select(row => row.State).SingleAsync());
    }

    [TestMethod]
    public async Task
    ResetPassword_FailedWriteAndConcurrentRequests_ReturnsActiveSavedContextSessionsAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();
        await savedContext.Sessions.Where(
            row => row.UserId == 1).Select(row => row.State).SingleAsync();

        Assert.AreEqual(
            "Active",
            await savedContext.Sessions.Where(
                row => row.UserId == 2).Select(row => row.State).SingleAsync());
    }

    [TestMethod]
    public async Task
    ResetPassword_FailedWriteAndConcurrentRequests_RevokesPreviousSessionAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();
        await savedContext.Sessions.Where(
            row => row.UserId == 1).Select(row => row.State).SingleAsync();
        await savedContext.Sessions.Where(
            row => row.UserId == 2).Select(row => row.State).SingleAsync();
        using IServiceScope savedScope = host.Services.CreateScope();

        Assert.IsNull(
            await savedScope.ServiceProvider.GetRequiredService<ISessionService>()
                .ValidateSessionAsync(
                "Owner",
                CancellationToken.None));
    }

    [TestMethod]
    public async Task
    ResetPassword_FailedWriteAndConcurrentRequests_RejectsPreviousPasswordAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();
        await savedContext.Sessions.Where(
            row => row.UserId == 1).Select(row => row.State).SingleAsync();
        await savedContext.Sessions.Where(
            row => row.UserId == 2).Select(row => row.State).SingleAsync();
        using IServiceScope savedScope = host.Services.CreateScope();
        await savedScope.ServiceProvider.GetRequiredService<ISessionService>().ValidateSessionAsync(
            "Owner",
            CancellationToken.None);
        IAuthenticationService savedLogin =
            savedScope.ServiceProvider.GetRequiredService<IAuthenticationService>();

        Assert.AreEqual(
            LoginStatus.InvalidCredentials,
            (await savedLogin.LoginAsync(
                new LoginCommand {
                    Identifier = "Owner",
                    Password = RecoveryTestHost.OriginalPassword },
                CancellationToken.None)).Status);
    }

    [TestMethod]
    public async Task
    ResetPassword_FailedWriteAndConcurrentRequests_AcceptsNewPasswordAsync()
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
        RpcException? failure = await TestExceptionCapture.CaptureAsync<RpcException>(
            () => host.ResetAsync(host.CreateReset()));
        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.FailPasswordReset;");
        PasswordRecoveryResponse[] results = await Task.WhenAll(
            host.ResetAsync(host.CreateReset()),
            host.ResetAsync(host.CreateReset()));
        await using AtariGoDbContext savedContext = host.Database.CreateContext();
        User savedUser = await savedContext.Users.Include(row => row.Credential).SingleAsync(
            row => row.UserId == 1);
        var savedHasher = new PasswordHasher<User>();
        await savedContext.Sessions.Where(
            row => row.UserId == 1).Select(row => row.State).SingleAsync();
        await savedContext.Sessions.Where(
            row => row.UserId == 2).Select(row => row.State).SingleAsync();
        using IServiceScope savedScope = host.Services.CreateScope();
        await savedScope.ServiceProvider.GetRequiredService<ISessionService>().ValidateSessionAsync(
            "Owner",
            CancellationToken.None);
        IAuthenticationService savedLogin =
            savedScope.ServiceProvider.GetRequiredService<IAuthenticationService>();
        await AttemptPreviousPasswordAsync(savedLogin);

        Assert.AreEqual(
            LoginStatus.ChallengeRequired,
            (await savedLogin.LoginAsync(
                new LoginCommand { Identifier = "Owner", Password = RecoveryTestHost.NewPassword },
                CancellationToken.None)).Status);
    }

    private static async Task AttemptPreviousPasswordAsync(IAuthenticationService login)
    {
        await login.LoginAsync(new LoginCommand
        {
            Identifier = "Owner",
            Password = RecoveryTestHost.OriginalPassword
        }, CancellationToken.None);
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
