namespace AtariGo.Server.Features.Games.Application.Sessions;

public enum ChatMessageRejectionReason
{
    Empty,
    TooLong,
    Muted,
    GuestNotAllowed,
    RateLimited
}
