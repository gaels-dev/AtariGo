using AtariGo.Client.Shared.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Rooms.Services;

public interface IRoomInvitationsClient
{
    Task<SendRoomInvitationResponse> SendAsync(
        SendRoomInvitationRequest request, CancellationToken cancellationToken);

    Task<ListRoomInvitationsResponse> ListAsync(int roomId, CancellationToken cancellationToken);

    Task<RespondRoomInvitationResponse> RespondAsync(
        RespondRoomInvitationRequest request, CancellationToken cancellationToken);

    Task<CancelRoomInvitationResponse> CancelAsync(long invitationId, CancellationToken token);
}
