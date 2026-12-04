using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using AtariGo.Server.Application.Authentication;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Tests.Games;

namespace AtariGo.Server.Tests.Authentication;
[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed class RegistrationConcurrencyTests
{
    [TestMethod]
    [DataRow("Muñoz", "Muñoz", RegistrationStatus.UsernameTaken)]
    [DataRow("Muñoz", "MUNOZ", RegistrationStatus.UsernameTaken)]
    [DataRow("first@example.test", "first@example.test", RegistrationStatus.EmailTaken)]
    [DataRow("first@example.test", "FIRST@example.test", RegistrationStatus.EmailTaken)]
    [DataRow(
        "UQ_Users_UserName@example.test",
        "UQ_Users_UserName@example.test",
        RegistrationStatus.EmailTaken)]
    public async Task RegisterAccountAsync_ConcurrentDuplicate_MatchesCompetingAsync(
        string requestedValue,
        string competingValue,
        RegistrationStatus expected)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        var interceptor = new CoordinatedSaveInterceptor();
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlServer(
            database.ConnectionString).AddInterceptors(interceptor).Options;
        await using var delayedContext = new AtariGoDbContext(options);
        await using AtariGoDbContext competingContext = database.CreateContext();
        RegistrationService delayedService = CreateService(delayedContext);
        RegistrationService competingService = CreateService(competingContext);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        bool duplicateName = expected == RegistrationStatus.UsernameTaken;
        RegisterAccountCommand requested = CreateCommand(
            duplicateName ? requestedValue : "First",
            duplicateName ? "first@example.test" : requestedValue);
        RegisterAccountCommand competitor = CreateCommand(
            duplicateName ? competingValue : "Other",
            duplicateName ? "other@example.test" : competingValue);
        Task<RegistrationStatus> delayed = delayedService.RegisterAccountAsync(
            requested,
            timeout.Token);
        RegistrationStatus competing;
        try
        {
            await interceptor.Ready.WaitAsync(timeout.Token);
            competing = await competingService.RegisterAccountAsync(competitor, timeout.Token);
        }
        finally
        {
            interceptor.Release();
        }

        RegistrationStatus rejected = await delayed;
        {
            expectedObservation = (object? )(RegistrationStatus.Success);
            actualObservation = (object? )(competing);
        }

        _ = delayedContext.ChangeTracker.HasChanges();
        await using AtariGoDbContext verifyContext = database.CreateContext();
        User saved = await verifyContext.Users.SingleAsync();
        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        RegistrationStatus retry = await delayedService.RegisterAccountAsync(
            CreateCommand("Corrected", "corrected@example.test"),
            timeout.Token);
        {
            _ = await verifyContext.Users.CountAsync();
        }

        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("Muñoz", "Muñoz", RegistrationStatus.UsernameTaken)]
    [DataRow("Muñoz", "MUNOZ", RegistrationStatus.UsernameTaken)]
    [DataRow("first@example.test", "first@example.test", RegistrationStatus.EmailTaken)]
    [DataRow("first@example.test", "FIRST@example.test", RegistrationStatus.EmailTaken)]
    [DataRow(
        "UQ_Users_UserName@example.test",
        "UQ_Users_UserName@example.test",
        RegistrationStatus.EmailTaken)]
    public async Task RegisterAccountAsync_ConcurrentDuplicate_MatchesRejectedAsync(
        string requestedValue,
        string competingValue,
        RegistrationStatus expected)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        var interceptor = new CoordinatedSaveInterceptor();
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlServer(
            database.ConnectionString).AddInterceptors(interceptor).Options;
        await using var delayedContext = new AtariGoDbContext(options);
        await using AtariGoDbContext competingContext = database.CreateContext();
        RegistrationService delayedService = CreateService(delayedContext);
        RegistrationService competingService = CreateService(competingContext);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        bool duplicateName = expected == RegistrationStatus.UsernameTaken;
        RegisterAccountCommand requested = CreateCommand(
            duplicateName ? requestedValue : "First",
            duplicateName ? "first@example.test" : requestedValue);
        RegisterAccountCommand competitor = CreateCommand(
            duplicateName ? competingValue : "Other",
            duplicateName ? "other@example.test" : competingValue);
        Task<RegistrationStatus> delayed = delayedService.RegisterAccountAsync(
            requested,
            timeout.Token);
        RegistrationStatus competing;
        try
        {
            await interceptor.Ready.WaitAsync(timeout.Token);
            competing = await competingService.RegisterAccountAsync(competitor, timeout.Token);
        }
        finally
        {
            interceptor.Release();
        }

        RegistrationStatus rejected = await delayed;
        {
            expectedObservation = (object? )(expected);
            actualObservation = (object? )(rejected);
        }

        _ = delayedContext.ChangeTracker.HasChanges();
        await using AtariGoDbContext verifyContext = database.CreateContext();
        User saved = await verifyContext.Users.SingleAsync();
        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        RegistrationStatus retry = await delayedService.RegisterAccountAsync(
            CreateCommand("Corrected", "corrected@example.test"),
            timeout.Token);
        {
            _ = await verifyContext.Users.CountAsync();
        }

        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("Muñoz", "Muñoz", RegistrationStatus.UsernameTaken)]
    [DataRow("Muñoz", "MUNOZ", RegistrationStatus.UsernameTaken)]
    [DataRow("first@example.test", "first@example.test", RegistrationStatus.EmailTaken)]
    [DataRow("first@example.test", "FIRST@example.test", RegistrationStatus.EmailTaken)]
    [DataRow(
        "UQ_Users_UserName@example.test",
        "UQ_Users_UserName@example.test",
        RegistrationStatus.EmailTaken)]
    public async Task RegisterAccountAsync_ConcurrentDuplicate_MatchesSavedUserNameAsync(
        string requestedValue,
        string competingValue,
        RegistrationStatus expected)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        var interceptor = new CoordinatedSaveInterceptor();
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlServer(
            database.ConnectionString).AddInterceptors(interceptor).Options;
        await using var delayedContext = new AtariGoDbContext(options);
        await using AtariGoDbContext competingContext = database.CreateContext();
        RegistrationService delayedService = CreateService(delayedContext);
        RegistrationService competingService = CreateService(competingContext);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        bool duplicateName = expected == RegistrationStatus.UsernameTaken;
        RegisterAccountCommand requested = CreateCommand(
            duplicateName ? requestedValue : "First",
            duplicateName ? "first@example.test" : requestedValue);
        RegisterAccountCommand competitor = CreateCommand(
            duplicateName ? competingValue : "Other",
            duplicateName ? "other@example.test" : competingValue);
        Task<RegistrationStatus> delayed = delayedService.RegisterAccountAsync(
            requested,
            timeout.Token);
        RegistrationStatus competing;
        try
        {
            await interceptor.Ready.WaitAsync(timeout.Token);
            competing = await competingService.RegisterAccountAsync(competitor, timeout.Token);
        }
        finally
        {
            interceptor.Release();
        }

        RegistrationStatus rejected = await delayed;
        _ = delayedContext.ChangeTracker.HasChanges();
        await using AtariGoDbContext verifyContext = database.CreateContext();
        User saved = await verifyContext.Users.SingleAsync();
        {
            expectedObservation = (object? )(competitor.UserName);
            actualObservation = (object? )(saved.UserName);
        }

        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        RegistrationStatus retry = await delayedService.RegisterAccountAsync(
            CreateCommand("Corrected", "corrected@example.test"),
            timeout.Token);
        {
            _ = await verifyContext.Users.CountAsync();
        }

        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("Muñoz", "Muñoz", RegistrationStatus.UsernameTaken)]
    [DataRow("Muñoz", "MUNOZ", RegistrationStatus.UsernameTaken)]
    [DataRow("first@example.test", "first@example.test", RegistrationStatus.EmailTaken)]
    [DataRow("first@example.test", "FIRST@example.test", RegistrationStatus.EmailTaken)]
    [DataRow(
        "UQ_Users_UserName@example.test",
        "UQ_Users_UserName@example.test",
        RegistrationStatus.EmailTaken)]
    public async Task RegisterAccountAsync_ConcurrentDuplicate_MatchesSavedEmailAsync(
        string requestedValue,
        string competingValue,
        RegistrationStatus expected)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        var interceptor = new CoordinatedSaveInterceptor();
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlServer(
            database.ConnectionString).AddInterceptors(interceptor).Options;
        await using var delayedContext = new AtariGoDbContext(options);
        await using AtariGoDbContext competingContext = database.CreateContext();
        RegistrationService delayedService = CreateService(delayedContext);
        RegistrationService competingService = CreateService(competingContext);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        bool duplicateName = expected == RegistrationStatus.UsernameTaken;
        RegisterAccountCommand requested = CreateCommand(
            duplicateName ? requestedValue : "First",
            duplicateName ? "first@example.test" : requestedValue);
        RegisterAccountCommand competitor = CreateCommand(
            duplicateName ? competingValue : "Other",
            duplicateName ? "other@example.test" : competingValue);
        Task<RegistrationStatus> delayed = delayedService.RegisterAccountAsync(
            requested,
            timeout.Token);
        RegistrationStatus competing;
        try
        {
            await interceptor.Ready.WaitAsync(timeout.Token);
            competing = await competingService.RegisterAccountAsync(competitor, timeout.Token);
        }
        finally
        {
            interceptor.Release();
        }

        RegistrationStatus rejected = await delayed;
        _ = delayedContext.ChangeTracker.HasChanges();
        await using AtariGoDbContext verifyContext = database.CreateContext();
        User saved = await verifyContext.Users.SingleAsync();
        {
            expectedObservation = (object? )(competitor.Email);
            actualObservation = (object? )(saved.Email);
        }

        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        RegistrationStatus retry = await delayedService.RegisterAccountAsync(
            CreateCommand("Corrected", "corrected@example.test"),
            timeout.Token);
        {
            _ = await verifyContext.Users.CountAsync();
        }

        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("Muñoz", "Muñoz", RegistrationStatus.UsernameTaken)]
    [DataRow("Muñoz", "MUNOZ", RegistrationStatus.UsernameTaken)]
    [DataRow("first@example.test", "first@example.test", RegistrationStatus.EmailTaken)]
    [DataRow("first@example.test", "FIRST@example.test", RegistrationStatus.EmailTaken)]
    [DataRow(
        "UQ_Users_UserName@example.test",
        "UQ_Users_UserName@example.test",
        RegistrationStatus.EmailTaken)]
    public async Task
        RegisterAccountAsync_ConcurrentDuplicate_MatchesVerifyContextCredentialsCountAsyncAsync(
        string requestedValue,
        string competingValue,
        RegistrationStatus expected)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        var interceptor = new CoordinatedSaveInterceptor();
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlServer(
            database.ConnectionString).AddInterceptors(interceptor).Options;
        await using var delayedContext = new AtariGoDbContext(options);
        await using AtariGoDbContext competingContext = database.CreateContext();
        RegistrationService delayedService = CreateService(delayedContext);
        RegistrationService competingService = CreateService(competingContext);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        bool duplicateName = expected == RegistrationStatus.UsernameTaken;
        RegisterAccountCommand requested = CreateCommand(
            duplicateName ? requestedValue : "First",
            duplicateName ? "first@example.test" : requestedValue);
        RegisterAccountCommand competitor = CreateCommand(
            duplicateName ? competingValue : "Other",
            duplicateName ? "other@example.test" : competingValue);
        Task<RegistrationStatus> delayed = delayedService.RegisterAccountAsync(
            requested,
            timeout.Token);
        RegistrationStatus competing;
        try
        {
            await interceptor.Ready.WaitAsync(timeout.Token);
            competing = await competingService.RegisterAccountAsync(competitor, timeout.Token);
        }
        finally
        {
            interceptor.Release();
        }

        RegistrationStatus rejected = await delayed;
        _ = delayedContext.ChangeTracker.HasChanges();
        await using AtariGoDbContext verifyContext = database.CreateContext();
        User saved = await verifyContext.Users.SingleAsync();
        {
            expectedObservation = (object? )(1);
            actualObservation = (object? )(await verifyContext.Credentials.CountAsync());
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        RegistrationStatus retry = await delayedService.RegisterAccountAsync(
            CreateCommand("Corrected", "corrected@example.test"),
            timeout.Token);
        {
            _ = await verifyContext.Users.CountAsync();
        }

        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("Muñoz", "Muñoz", RegistrationStatus.UsernameTaken)]
    [DataRow("Muñoz", "MUNOZ", RegistrationStatus.UsernameTaken)]
    [DataRow("first@example.test", "first@example.test", RegistrationStatus.EmailTaken)]
    [DataRow("first@example.test", "FIRST@example.test", RegistrationStatus.EmailTaken)]
    [DataRow(
        "UQ_Users_UserName@example.test",
        "UQ_Users_UserName@example.test",
        RegistrationStatus.EmailTaken)]
    public async Task
        RegisterAccountAsync_ConcurrentDuplicate_MatchesVerifyContextProfilesCountAsyncAsync(
        string requestedValue,
        string competingValue,
        RegistrationStatus expected)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        var interceptor = new CoordinatedSaveInterceptor();
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlServer(
            database.ConnectionString).AddInterceptors(interceptor).Options;
        await using var delayedContext = new AtariGoDbContext(options);
        await using AtariGoDbContext competingContext = database.CreateContext();
        RegistrationService delayedService = CreateService(delayedContext);
        RegistrationService competingService = CreateService(competingContext);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        bool duplicateName = expected == RegistrationStatus.UsernameTaken;
        RegisterAccountCommand requested = CreateCommand(
            duplicateName ? requestedValue : "First",
            duplicateName ? "first@example.test" : requestedValue);
        RegisterAccountCommand competitor = CreateCommand(
            duplicateName ? competingValue : "Other",
            duplicateName ? "other@example.test" : competingValue);
        Task<RegistrationStatus> delayed = delayedService.RegisterAccountAsync(
            requested,
            timeout.Token);
        RegistrationStatus competing;
        try
        {
            await interceptor.Ready.WaitAsync(timeout.Token);
            competing = await competingService.RegisterAccountAsync(competitor, timeout.Token);
        }
        finally
        {
            interceptor.Release();
        }

        RegistrationStatus rejected = await delayed;
        _ = delayedContext.ChangeTracker.HasChanges();
        await using AtariGoDbContext verifyContext = database.CreateContext();
        User saved = await verifyContext.Users.SingleAsync();
        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            expectedObservation = (object? )(1);
            actualObservation = (object? )(await verifyContext.Profiles.CountAsync());
        }

        RegistrationStatus retry = await delayedService.RegisterAccountAsync(
            CreateCommand("Corrected", "corrected@example.test"),
            timeout.Token);
        {
            _ = await verifyContext.Users.CountAsync();
        }

        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("Muñoz", "Muñoz", RegistrationStatus.UsernameTaken)]
    [DataRow("Muñoz", "MUNOZ", RegistrationStatus.UsernameTaken)]
    [DataRow("first@example.test", "first@example.test", RegistrationStatus.EmailTaken)]
    [DataRow("first@example.test", "FIRST@example.test", RegistrationStatus.EmailTaken)]
    [DataRow(
        "UQ_Users_UserName@example.test",
        "UQ_Users_UserName@example.test",
        RegistrationStatus.EmailTaken)]
    public async Task RegisterAccountAsync_ConcurrentDuplicate_MatchesRetryAsync(
        string requestedValue,
        string competingValue,
        RegistrationStatus expected)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        var interceptor = new CoordinatedSaveInterceptor();
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlServer(
            database.ConnectionString).AddInterceptors(interceptor).Options;
        await using var delayedContext = new AtariGoDbContext(options);
        await using AtariGoDbContext competingContext = database.CreateContext();
        RegistrationService delayedService = CreateService(delayedContext);
        RegistrationService competingService = CreateService(competingContext);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        bool duplicateName = expected == RegistrationStatus.UsernameTaken;
        RegisterAccountCommand requested = CreateCommand(
            duplicateName ? requestedValue : "First",
            duplicateName ? "first@example.test" : requestedValue);
        RegisterAccountCommand competitor = CreateCommand(
            duplicateName ? competingValue : "Other",
            duplicateName ? "other@example.test" : competingValue);
        Task<RegistrationStatus> delayed = delayedService.RegisterAccountAsync(
            requested,
            timeout.Token);
        RegistrationStatus competing;
        try
        {
            await interceptor.Ready.WaitAsync(timeout.Token);
            competing = await competingService.RegisterAccountAsync(competitor, timeout.Token);
        }
        finally
        {
            interceptor.Release();
        }

        RegistrationStatus rejected = await delayed;
        _ = delayedContext.ChangeTracker.HasChanges();
        await using AtariGoDbContext verifyContext = database.CreateContext();
        User saved = await verifyContext.Users.SingleAsync();
        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        RegistrationStatus retry = await delayedService.RegisterAccountAsync(
            CreateCommand("Corrected", "corrected@example.test"),
            timeout.Token);
        {
            expectedObservation = (object? )(RegistrationStatus.Success);
            actualObservation = (object? )(retry);
        }

        {
            _ = await verifyContext.Users.CountAsync();
        }

        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("Muñoz", "Muñoz", RegistrationStatus.UsernameTaken)]
    [DataRow("Muñoz", "MUNOZ", RegistrationStatus.UsernameTaken)]
    [DataRow("first@example.test", "first@example.test", RegistrationStatus.EmailTaken)]
    [DataRow("first@example.test", "FIRST@example.test", RegistrationStatus.EmailTaken)]
    [DataRow(
        "UQ_Users_UserName@example.test",
        "UQ_Users_UserName@example.test",
        RegistrationStatus.EmailTaken)]
    public async Task
        RegisterAccountAsync_ConcurrentDuplicate_MatchesVerifyContextUsersCountAsyncAsync(
        string requestedValue,
        string competingValue,
        RegistrationStatus expected)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        var interceptor = new CoordinatedSaveInterceptor();
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlServer(
            database.ConnectionString).AddInterceptors(interceptor).Options;
        await using var delayedContext = new AtariGoDbContext(options);
        await using AtariGoDbContext competingContext = database.CreateContext();
        RegistrationService delayedService = CreateService(delayedContext);
        RegistrationService competingService = CreateService(competingContext);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        bool duplicateName = expected == RegistrationStatus.UsernameTaken;
        RegisterAccountCommand requested = CreateCommand(
            duplicateName ? requestedValue : "First",
            duplicateName ? "first@example.test" : requestedValue);
        RegisterAccountCommand competitor = CreateCommand(
            duplicateName ? competingValue : "Other",
            duplicateName ? "other@example.test" : competingValue);
        Task<RegistrationStatus> delayed = delayedService.RegisterAccountAsync(
            requested,
            timeout.Token);
        RegistrationStatus competing;
        try
        {
            await interceptor.Ready.WaitAsync(timeout.Token);
            competing = await competingService.RegisterAccountAsync(competitor, timeout.Token);
        }
        finally
        {
            interceptor.Release();
        }

        RegistrationStatus rejected = await delayed;
        _ = delayedContext.ChangeTracker.HasChanges();
        await using AtariGoDbContext verifyContext = database.CreateContext();
        User saved = await verifyContext.Users.SingleAsync();
        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        RegistrationStatus retry = await delayedService.RegisterAccountAsync(
            CreateCommand("Corrected", "corrected@example.test"),
            timeout.Token);
        {
            expectedObservation = (object? )(2);
            actualObservation = (object? )(await verifyContext.Users.CountAsync());
        }

        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("Muñoz", "Muñoz", RegistrationStatus.UsernameTaken)]
    [DataRow("Muñoz", "MUNOZ", RegistrationStatus.UsernameTaken)]
    [DataRow("first@example.test", "first@example.test", RegistrationStatus.EmailTaken)]
    [DataRow("first@example.test", "FIRST@example.test", RegistrationStatus.EmailTaken)]
    [DataRow(
        "UQ_Users_UserName@example.test",
        "UQ_Users_UserName@example.test",
        RegistrationStatus.EmailTaken)]
    public async Task
        RegisterAccountAsync_ConcurrentDuplicate_MatchesVerifyContextCredentialsCountAsync2Async(
        string requestedValue,
        string competingValue,
        RegistrationStatus expected)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        var interceptor = new CoordinatedSaveInterceptor();
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlServer(
            database.ConnectionString).AddInterceptors(interceptor).Options;
        await using var delayedContext = new AtariGoDbContext(options);
        await using AtariGoDbContext competingContext = database.CreateContext();
        RegistrationService delayedService = CreateService(delayedContext);
        RegistrationService competingService = CreateService(competingContext);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        bool duplicateName = expected == RegistrationStatus.UsernameTaken;
        RegisterAccountCommand requested = CreateCommand(
            duplicateName ? requestedValue : "First",
            duplicateName ? "first@example.test" : requestedValue);
        RegisterAccountCommand competitor = CreateCommand(
            duplicateName ? competingValue : "Other",
            duplicateName ? "other@example.test" : competingValue);
        Task<RegistrationStatus> delayed = delayedService.RegisterAccountAsync(
            requested,
            timeout.Token);
        RegistrationStatus competing;
        try
        {
            await interceptor.Ready.WaitAsync(timeout.Token);
            competing = await competingService.RegisterAccountAsync(competitor, timeout.Token);
        }
        finally
        {
            interceptor.Release();
        }

        RegistrationStatus rejected = await delayed;
        _ = delayedContext.ChangeTracker.HasChanges();
        await using AtariGoDbContext verifyContext = database.CreateContext();
        User saved = await verifyContext.Users.SingleAsync();
        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        RegistrationStatus retry = await delayedService.RegisterAccountAsync(
            CreateCommand("Corrected", "corrected@example.test"),
            timeout.Token);
        {
            _ = await verifyContext.Users.CountAsync();
        }

        {
            expectedObservation = (object? )(2);
            actualObservation = (object? )(await verifyContext.Credentials.CountAsync());
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("Muñoz", "Muñoz", RegistrationStatus.UsernameTaken)]
    [DataRow("Muñoz", "MUNOZ", RegistrationStatus.UsernameTaken)]
    [DataRow("first@example.test", "first@example.test", RegistrationStatus.EmailTaken)]
    [DataRow("first@example.test", "FIRST@example.test", RegistrationStatus.EmailTaken)]
    [DataRow(
        "UQ_Users_UserName@example.test",
        "UQ_Users_UserName@example.test",
        RegistrationStatus.EmailTaken)]
    public async Task
        RegisterAccountAsync_ConcurrentDuplicate_MatchesVerifyContextProfilesCountAsync2Async(
        string requestedValue,
        string competingValue,
        RegistrationStatus expected)
    {
        object? expectedObservation = default !;
        object? actualObservation = default !;
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        var interceptor = new CoordinatedSaveInterceptor();
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlServer(
            database.ConnectionString).AddInterceptors(interceptor).Options;
        await using var delayedContext = new AtariGoDbContext(options);
        await using AtariGoDbContext competingContext = database.CreateContext();
        RegistrationService delayedService = CreateService(delayedContext);
        RegistrationService competingService = CreateService(competingContext);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        bool duplicateName = expected == RegistrationStatus.UsernameTaken;
        RegisterAccountCommand requested = CreateCommand(
            duplicateName ? requestedValue : "First",
            duplicateName ? "first@example.test" : requestedValue);
        RegisterAccountCommand competitor = CreateCommand(
            duplicateName ? competingValue : "Other",
            duplicateName ? "other@example.test" : competingValue);
        Task<RegistrationStatus> delayed = delayedService.RegisterAccountAsync(
            requested,
            timeout.Token);
        RegistrationStatus competing;
        try
        {
            await interceptor.Ready.WaitAsync(timeout.Token);
            competing = await competingService.RegisterAccountAsync(competitor, timeout.Token);
        }
        finally
        {
            interceptor.Release();
        }

        RegistrationStatus rejected = await delayed;
        _ = delayedContext.ChangeTracker.HasChanges();
        await using AtariGoDbContext verifyContext = database.CreateContext();
        User saved = await verifyContext.Users.SingleAsync();
        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            _ = await verifyContext.Profiles.CountAsync();
        }

        RegistrationStatus retry = await delayedService.RegisterAccountAsync(
            CreateCommand("Corrected", "corrected@example.test"),
            timeout.Token);
        {
            _ = await verifyContext.Users.CountAsync();
        }

        {
            _ = await verifyContext.Credentials.CountAsync();
        }

        {
            expectedObservation = (object? )(2);
            actualObservation = (object? )(await verifyContext.Profiles.CountAsync());
        }

        Assert.AreEqual(expectedObservation, actualObservation);
    }


    [TestMethod]
    [DataRow("Muñoz", "Muñoz", RegistrationStatus.UsernameTaken)]
    [DataRow("Muñoz", "MUNOZ", RegistrationStatus.UsernameTaken)]
    [DataRow("first@example.test", "first@example.test", RegistrationStatus.EmailTaken)]
    [DataRow("first@example.test", "FIRST@example.test", RegistrationStatus.EmailTaken)]
    [DataRow(
        "UQ_Users_UserName@example.test",
        "UQ_Users_UserName@example.test",
        RegistrationStatus.EmailTaken)]
    public async Task
        RegisterAccountAsync_ConcurrentDuplicate_RejectsDelayedContextChangeTrackerHasChangesAsync(
        string requestedValue,
        string competingValue,
        RegistrationStatus expected)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        var interceptor = new CoordinatedSaveInterceptor();
        DbContextOptions<AtariGoDbContext> options = new DbContextOptionsBuilder<AtariGoDbContext>(
            ).UseSqlServer(
            database.ConnectionString).AddInterceptors(interceptor).Options;
        await using var delayedContext = new AtariGoDbContext(options);
        await using AtariGoDbContext competingContext = database.CreateContext();
        RegistrationService delayedService = CreateService(delayedContext);
        RegistrationService competingService = CreateService(competingContext);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        bool duplicateName = expected == RegistrationStatus.UsernameTaken;
        RegisterAccountCommand requested = CreateCommand(
            duplicateName ? requestedValue : "First",
            duplicateName ? "first@example.test" : requestedValue);
        RegisterAccountCommand competitor = CreateCommand(
            duplicateName ? competingValue : "Other",
            duplicateName ? "other@example.test" : competingValue);
        Task<RegistrationStatus> delayed = delayedService.RegisterAccountAsync(
            requested,
            timeout.Token);
        RegistrationStatus competing;
        try
        {
            await interceptor.Ready.WaitAsync(timeout.Token);
            competing = await competingService.RegisterAccountAsync(competitor, timeout.Token);
        }
        finally
        {
            interceptor.Release();
        }

        RegistrationStatus rejected = await delayed;
        Assert.IsFalse(delayedContext.ChangeTracker.HasChanges());
        await using AtariGoDbContext verifyContext = database.CreateContext();
        User saved = await verifyContext.Users.SingleAsync();
        _ = await verifyContext.Credentials.CountAsync();
        _ = await verifyContext.Profiles.CountAsync();
        RegistrationStatus retry = await delayedService.RegisterAccountAsync(
            CreateCommand("Corrected", "corrected@example.test"),
            timeout.Token);
        _ = await verifyContext.Users.CountAsync();
        _ = await verifyContext.Credentials.CountAsync();
        _ = await verifyContext.Profiles.CountAsync();
    }


    private static RegistrationService CreateService(AtariGoDbContext context)
    {
        return new RegistrationService(
            context,
            new PasswordHasher<User>(),
            new RegistrationValidator(),
            NullLogger<RegistrationService>.Instance,
            TimeProvider.System);
    }


    private static RegisterAccountCommand CreateCommand(string name, string email)
    {
        return new RegisterAccountCommand
        {
            UserName = name,
            Email = email,
            Password = "ValidPassword9",
            PasswordConfirmation = "ValidPassword9"
        };
    }


    private sealed class CoordinatedSaveInterceptor : SaveChangesInterceptor
    {
        private readonly TaskCompletionSource _ready = new(
            TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly TaskCompletionSource _release = new(
            TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Ready => _ready.Task;


        public void Release()
        {
            _release.TrySetResult();
        }


        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            _ready.TrySetResult();
            await _release.Task.WaitAsync(cancellationToken);
            return result;
        }
    }
}