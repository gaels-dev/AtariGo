namespace AtariGo.Server.Features.Sessions.Application;

public sealed record FriendPresenceEntry(
    int UserId,
    string UserName,
    bool IsOnline);
