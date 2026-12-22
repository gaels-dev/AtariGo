using AtariGo.Client.Features.Social.Services;
using AtariGo.Contracts;

namespace AtariGo.Client.Tests.Features.Social.Services;

public sealed class StubFriendClient : IFriendClient
{
    public Task<SearchUsersResponse> SearchResponse
    {
        get; set;
    } =
        Task.FromResult(new SearchUsersResponse());

    public Task<SendFriendRequestResponse> SendResponse
    {
        get; set;
    } =
        Task.FromResult(new SendFriendRequestResponse());

    public string? LastSearchQuery { get; private set; }

    public List<string> SearchQueries { get; } = new List<string>();

    public int? LastRecipientUserId { get; private set; }

    public Task<GetIncomingFriendRequestsResponse> IncomingResponse
    {
        get; set;
    } =
        Task.FromResult(new GetIncomingFriendRequestsResponse());

    public Task<ListFriendRequestsBySenderResponse> SentResponse
    {
        get; set;
    } =
        Task.FromResult(new ListFriendRequestsBySenderResponse());

    public Queue<ListFriendRequestsBySenderResponse> SentPages { get; } = new();

    public List<string> PageTokens { get; } = new();

    public Task<CancelFriendRequestResponse>? CancelResponse
    {
        get; set;
    }

    public FriendRequestResponseStatus ResponseStatus
    {
        get; set;
    }

    public Task<RespondToFriendRequestResponse>? Response
    {
        get; set;
    }

    public long? LastRespondedRequestId { get; private set; }

    public bool? LastAcceptDecision { get; private set; }

    public CancelFriendRequestStatus CancelStatus
    {
        get; set;
    } =
        CancelFriendRequestStatus.Cancelled;

    public CancellationToken RequestToken
    {
        get; private set;
    }

    public Task<ListFriendRequestsBySenderResponse> ListFriendRequestsBySenderAsync(
        string pageToken,
        CancellationToken cancellationToken = default)
    {
        RequestToken = cancellationToken;
        PageTokens.Add(pageToken);
        return SentPages.Count > 0 ? Task.FromResult(SentPages.Dequeue()) : SentResponse;
    }

    public Task<CancelFriendRequestResponse> CancelFriendRequestAsync(
        long requestId,
        CancellationToken cancellationToken = default)
    {
        RequestToken = cancellationToken;
        return CancelResponse
            ?? Task.FromResult(new CancelFriendRequestResponse { Status = CancelStatus });
    }


    public Task<SearchUsersResponse> SearchUsersAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        RequestToken = cancellationToken;
        LastSearchQuery = query;
        SearchQueries.Add(query);
        return SearchResponse;
    }

    public Task<SendFriendRequestResponse> SendFriendRequestAsync(
        int recipientUserId,
        CancellationToken cancellationToken = default)
    {
        RequestToken = cancellationToken;
        LastRecipientUserId = recipientUserId;
        return SendResponse;
    }

    public Task<GetIncomingFriendRequestsResponse> GetIncomingFriendRequestsAsync(
        CancellationToken cancellationToken = default)
    {
        RequestToken = cancellationToken;
        return IncomingResponse;
    }

    public Task<RespondToFriendRequestResponse> RespondToFriendRequestAsync(
        long requestId,
        bool accept,
        CancellationToken cancellationToken = default)
    {
        RequestToken = cancellationToken;
        LastRespondedRequestId = requestId;
        LastAcceptDecision = accept;
        return Response
            ?? Task.FromResult(new RespondToFriendRequestResponse { Status = ResponseStatus });
    }
}
