namespace AtariGo.Server.Features.Moderation.Application.Sanctions;

public sealed class AccountSuspendedException : InvalidOperationException
{
    public AccountSuspendedException()
        : this(Array.Empty<int>())
    {
    }

    public AccountSuspendedException(IReadOnlyList<int> suspendedUserIds)
        : base("A player is temporarily suspended.")
    {
        ArgumentNullException.ThrowIfNull(suspendedUserIds);
        SuspendedUserIds = Array.AsReadOnly(suspendedUserIds.ToArray());
    }

    public IReadOnlyList<int> SuspendedUserIds { get; }
}
