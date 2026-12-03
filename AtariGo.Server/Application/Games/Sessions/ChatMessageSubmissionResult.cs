namespace AtariGo.Server.Application.Games.Sessions;

public enum ChatMessageSubmissionResult
{
    Accepted,
    Empty,
    TooLong,
    Rejected,
    NotConnected
}
