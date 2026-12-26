namespace AtariGo.Server.Features.Social.Application.Friends;

public enum SendFriendRequestResult
{
    Sent,
    AlreadyFriends,
    AlreadyPending,
    UserNotFound,
    CannotRequestSelf
}
