using AtariGo.Server.Features.Moderation.Application.Sanctions;

namespace AtariGo.Server.Tests.Features.Moderation.Support;

internal sealed class AllowAllAccountSanctionService : IAccountSanctionService
{
    public bool IsSuspended { get; set; }

    public AccountSuspension Suspension { get; set; } = new AccountSuspension(
        "Inactivity", new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    public Task<bool> HasActiveSuspensionAsync(int userId, CancellationToken cancellationToken)
    {
        return Task.FromResult(IsSuspended);
    }

    public Task<AccountSuspension?> FindActiveSuspensionAsync(int userId,
        CancellationToken cancellationToken)
    {
        if (IsSuspended)
        {
            return Task.FromResult<AccountSuspension?>(Suspension);
        }
        return Task.FromResult<AccountSuspension?>(null);
    }
}
