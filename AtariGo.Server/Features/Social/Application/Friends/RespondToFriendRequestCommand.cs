namespace AtariGo.Server.Features.Social.Application.Friends;

public sealed record RespondToFriendRequestCommand(
    string SessionToken,
    long RequestId,
    bool Accept);
