namespace AtariGo.Server.Features.Social.Application.Friends;

public sealed record OutgoingFriendRequestEntry(
    long RequestId,
    int RecipientUserId,
    string RecipientUserName);
