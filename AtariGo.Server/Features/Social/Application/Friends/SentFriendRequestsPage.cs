namespace AtariGo.Server.Features.Social.Application.Friends;

public sealed record SentFriendRequestsPage(
    IReadOnlyList<OutgoingFriendRequestEntry> Requests,
    long? NextRequestId);
