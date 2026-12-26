namespace AtariGo.Server.Features.Social.Application.Friends;

public sealed record IncomingFriendRequestEntry(
    long RequestId,
    int RequesterUserId,
    string RequesterUserName);
