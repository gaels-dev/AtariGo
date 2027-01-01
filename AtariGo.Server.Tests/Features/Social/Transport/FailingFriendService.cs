using AtariGo.Server.Features.Social.Application.Friends;

namespace AtariGo.Server.Tests.Features.Social.Transport;

internal sealed class FailingFriendService : IFriendService
{
    private readonly Func<Task> _failOperation;

    public FailingFriendService(Func<Task> failOperation)
    {
        _failOperation = failOperation;
    }

    public int InvocationCount
    {
        get; private set;
    }

    public CancelFriendRequestResult? CancellationResult { get; init; }

    public async Task<IReadOnlyList<FriendCandidateEntry>?> SearchUsersAsync(
        string sessionToken, string query, CancellationToken cancellationToken)
    {
        await FailAsync();
        return null;
    }

    public async Task<SendFriendRequestResult?> SendFriendRequestAsync(
        string sessionToken, int recipientUserId, CancellationToken cancellationToken)
    {
        await FailAsync();
        return null;
    }

    public async Task<IReadOnlyList<IncomingFriendRequestEntry>?> GetIncomingFriendRequestsAsync(
        string sessionToken, CancellationToken cancellationToken)
    {
        await FailAsync();
        return null;
    }

    public async Task<FriendRequestResponseResult?> RespondToFriendRequestAsync(
        RespondToFriendRequestCommand command, CancellationToken cancellationToken)
    {
        await FailAsync();
        return null;
    }

    public async Task<IReadOnlyList<OutgoingFriendRequestEntry>?> ListFriendRequestsBySenderAsync(
        string sessionToken, CancellationToken cancellationToken)
    {
        await FailAsync();
        return null;
    }

    public async Task<CancelFriendRequestResult?> CancelFriendRequestAsync(
        string sessionToken, long requestId, CancellationToken cancellationToken)
    {
        await FailAsync();
        return CancellationResult;
    }

    private async Task FailAsync()
    {
        InvocationCount++;
        await _failOperation();
    }
}
