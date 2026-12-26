namespace AtariGo.Server.Features.Social.Application.Friends;

public interface IFriendService
{
    Task<IReadOnlyList<OutgoingFriendRequestEntry>?> ListFriendRequestsBySenderAsync(
        string sessionToken,
        CancellationToken cancellationToken);

    Task<CancelFriendRequestResult?> CancelFriendRequestAsync(
        string sessionToken,
        long requestId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<FriendCandidateEntry>?> SearchUsersAsync(
        string sessionToken,
        string query,
        CancellationToken cancellationToken);

    Task<SendFriendRequestResult?> SendFriendRequestAsync(
        string sessionToken,
        int recipientUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<IncomingFriendRequestEntry>?>
        GetIncomingFriendRequestsAsync(
            string sessionToken,
            CancellationToken cancellationToken);

    Task<FriendRequestResponseResult?> RespondToFriendRequestAsync(
        RespondToFriendRequestCommand command,
        CancellationToken cancellationToken);
}
