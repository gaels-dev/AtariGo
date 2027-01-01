using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Server.Tests.Support;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Authentication.Application;

namespace AtariGo.Server.Tests.Features.Authentication.Application;

[TestClass]
[TestCategory("Integration")]
[TestCategory("SqlServer")]
public sealed class RegistrationConcurrencyTests
{
    private const int OperationTimeoutSeconds = 30;

    [TestMethod]
    [DataRow("Muñoz", "MUNOZ", RegistrationStatus.UsernameTaken)]
    [DataRow("first@example.test", "FIRST@example.test", RegistrationStatus.EmailTaken)]
    public async Task
    RegisterAccountAsync_ConcurrentDuplicate_ReturnsConflictAsync(
        string requestedValue, string competingValue, RegistrationStatus expected)
    {
        await using SqlServerTestDatabase database = await SqlServerTestDatabase.CreateAsync();
        var interceptor = new CoordinatedSaveInterceptor();
        DbContextOptions<AtariGoDbContext> options =
            new DbContextOptionsBuilder<AtariGoDbContext>().UseSqlServer(
                database.ConnectionString).AddInterceptors(interceptor).Options;
        await using var delayedContext = new AtariGoDbContext(options);
        await using AtariGoDbContext competingContext = database.CreateContext();
        RegistrationService delayedService = CreateService(delayedContext);
        RegistrationService competingService = CreateService(competingContext);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(
            OperationTimeoutSeconds));
        bool duplicateName = expected == RegistrationStatus.UsernameTaken;
        RegisterAccountCommand requested = CreateCommand(
            duplicateName ? requestedValue : "First",
                duplicateName ? "first@example.test" : requestedValue);
        RegisterAccountCommand competitor = CreateCommand(
            duplicateName ? competingValue : "Other",
                duplicateName ? "other@example.test" : competingValue);
        Task<RegistrationStatus> delayed = SaveAccountAsync(delayedService, requested,
            timeout.Token);
        try
        {
            await interceptor.Ready.WaitAsync(timeout.Token);
            await SaveAccountAsync(competingService, competitor, timeout.Token);
        }
        finally
        {
            interceptor.Release();
        }

        RegistrationStatus rejected = await delayed;

        Assert.AreEqual(expected, rejected);
    }

    private static RegistrationService CreateService(AtariGoDbContext context)
    {
        return new RegistrationService(context, new PasswordHasher<User>(),
            new RegistrationValidator(), NullLogger<RegistrationService>.Instance,
            TimeProvider.System);
    }

    private static async Task<RegistrationStatus> SaveAccountAsync(RegistrationService service,
        RegisterAccountCommand command, CancellationToken cancellationToken)
    {
        RegistrationPreparation preparation = await service.PrepareAsync(command,
            cancellationToken);
        return await service.RegisterAccountAsync(preparation, cancellationToken);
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
