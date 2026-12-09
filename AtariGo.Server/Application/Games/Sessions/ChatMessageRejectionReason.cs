namespace AtariGo.Server.Application.Games.Sessions;

public enum ChatMessageRejectionReason
{
    Empty,
    TooLong,
    Muted,
    GuestNotAllowed
}
