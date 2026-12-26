using AtariGo.Server.Features.Moderation.Application.Sanctions;

namespace AtariGo.Server.Tests.Features.Moderation.Support;

internal sealed class AllowAllAccountSanctionService : IAccountSanctionService
{
    public bool IsSuspended { get; set; }

    public Task<bool> HasActiveSuspensionAsync(int userId, CancellationToken cancellationToken)
    {
        return Task.FromResult(IsSuspended);
    }
}
