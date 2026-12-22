using System.Threading.Channels;

namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed class MatchmakingTicket
{
    internal MatchmakingTicket(MatchmakingPlayer player)
    {
        Player = player;
        Notifications = Channel.CreateUnbounded<MatchmakingNotification>();
    }

    public MatchmakingPlayer Player
    {
        get;
    }

    public ChannelReader<MatchmakingNotification> Events => Notifications.Reader;

    internal Channel<MatchmakingNotification> Notifications
    {
        get;
    }

    internal LinkedListNode<MatchmakingTicket>? QueueNode
    {
        get; set;
    }

    internal PublicMatchState? Match
    {
        get; set;
    }

    internal bool IsDisconnected { get; set; }
}
