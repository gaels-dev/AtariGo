namespace AtariGo.Server.Features.Games.Application.Sessions;

public enum ChatMessageSubmissionResult
{
    Accepted,
    Empty,
    TooLong,
    Rejected,
    NotConnected
}
