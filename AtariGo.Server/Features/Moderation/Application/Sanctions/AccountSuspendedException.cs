namespace AtariGo.Server.Features.Moderation.Application.Sanctions;

public sealed class AccountSuspendedException : InvalidOperationException
{
    public AccountSuspendedException()
        : base("A player is temporarily suspended.")
    {
    }
}
