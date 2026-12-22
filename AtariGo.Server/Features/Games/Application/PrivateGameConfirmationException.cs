namespace AtariGo.Server.Features.Games.Application;

public sealed class PrivateGameConfirmationException : InvalidOperationException
{
    public PrivateGameConfirmationException(long gameId, Exception innerException)
        : base("The saved private game could not be confirmed.", innerException)
    {
        GameId = gameId;
    }

    public long GameId { get; }
}
