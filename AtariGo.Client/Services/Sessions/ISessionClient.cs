

namespace AtariGo.Client.Services.Sessions;

public interface ISessionClient
{
    Task RunRealtimeAsync(
        SessionRealtimeCallbacks callbacks,
        CancellationToken cancellationToken);

    Task LogoutAsync(
        CancellationToken cancellationToken = default);
}
