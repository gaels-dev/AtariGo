

namespace AtariGo.Client.Features.Sessions.Services;

public interface ISessionClient
{
    Task RunRealtimeAsync(
        SessionRealtimeCallbacks callbacks,
        CancellationToken cancellationToken);

    Task LogoutAsync(
        CancellationToken cancellationToken = default);
}
