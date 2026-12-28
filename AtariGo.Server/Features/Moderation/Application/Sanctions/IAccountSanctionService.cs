namespace AtariGo.Server.Features.Moderation.Application.Sanctions;

public interface IAccountSanctionService
{
    Task<bool> HasActiveSuspensionAsync(int userId, CancellationToken cancellationToken);

    Task<AccountSuspension?> FindActiveSuspensionAsync(int userId,
        CancellationToken cancellationToken);
}
