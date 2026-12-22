namespace AtariGo.Server.Features.Social.Application.Friends;

public sealed record SentFriendRequestsQuery(
    int PageSize,
    long AfterRequestId);
