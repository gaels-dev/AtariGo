using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Moderation.Application.Sanctions;
using AtariGo.Server.Data;
using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Features.Matchmaking.Application;

public sealed class InMemoryPublicMatchmakingQueue
{
    private static readonly TimeSpan countdownDuration =
        TimeSpan.FromSeconds(PublicGameRules.CountdownSeconds);

    private readonly object _sync = new object();
    private readonly LinkedList<MatchmakingTicket> _waiting = new LinkedList<MatchmakingTicket>();
    private readonly Dictionary<string, MatchmakingTicket> _activeTickets =
        new Dictionary<string, MatchmakingTicket>(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;

    public InMemoryPublicMatchmakingQueue(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _timeProvider = timeProvider;
    }

    public MatchmakingTicket? Join(MatchmakingPlayer player)
    {
        ArgumentNullException.ThrowIfNull(player);
        lock (_sync)
        {
            if (_activeTickets.ContainsKey(player.PlayerKey))
            {
                return null;
            }

            MatchmakingTicket ticket = new MatchmakingTicket(player);
            ticket.QueueNode = _waiting.AddLast(ticket);
            _activeTickets.Add(player.PlayerKey, ticket);
            ticket.Notifications.Writer.TryWrite(new SearchQueuedNotification());
            PairWaitingPlayers();
            return ticket;
        }
    }

    public void Disconnect(MatchmakingTicket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        lock (_sync)
        {
            ticket.IsDisconnected = true;
            if (ticket.QueueNode is not null)
            {
                _waiting.Remove(ticket.QueueNode);
                ticket.QueueNode = null;
                _activeTickets.Remove(ticket.Player.PlayerKey);
                ticket.Notifications.Writer.TryComplete();
                return;
            }

            if (ticket.Match is { IsCompleted: false } match)
            {
                if (!match.IsPreparing)
                {
                    CancelCountdown(match, ticket);
                    return;
                }
                match.Entry.Cancel();
            }

            ticket.Notifications.Writer.TryComplete();
        }
    }

    public bool TryClaimPreparation(PublicMatchState match)
    {
        ArgumentNullException.ThrowIfNull(match);
        lock (_sync)
        {
            if (match.IsPreparing || match.IsCompleted
                || _timeProvider.GetUtcNow() < match.CountdownEndsAt.AddSeconds(
                    -PublicGameRules.PreparationLeadSeconds))
            {
                return false;
            }

            match.IsPreparing = true;
            return true;
        }
    }

    public void PrepareGame(PublicMatchState match, long gameId)
    {
        ArgumentNullException.ThrowIfNull(match);
        lock (_sync)
        {
            var prepared = new PublicGamePreparedNotification(gameId, match);
            match.BlackTicket.Notifications.Writer.TryWrite(prepared);
            match.WhiteTicket.Notifications.Writer.TryWrite(prepared);
            match.PreparationFinished.TrySetResult();
        }
    }

    public void CompleteEntry(PublicGamePreparedNotification preparation,
        PublicGameEntryResult result)
    {
        ArgumentNullException.ThrowIfNull(preparation);
        lock (_sync)
        {
            PublicMatchState match = preparation.Match;
            if (match.IsCompleted)
            {
                return;
            }
            if (result.Started)
            {
                PublishGameStarted(match, preparation.GameId);
                FinishMatch(match);
                return;
            }
            MatchmakingTicket? remaining = FindRemainingPlayer(match, result.Presence);
            if (remaining is null)
            {
                FinishMatch(match);
                return;
            }
            CancelCountdown(match, GetOtherTicket(match, remaining));
        }
    }

    public void FailPreparation(PublicMatchState match, Exception failure)
    {
        ArgumentNullException.ThrowIfNull(match);
        lock (_sync)
        {
            if (match.IsCompleted || TryRequeueAfterSuspension(match, failure))
            {
                return;
            }
            FinishMatch(match, failure);
        }
    }

    private bool TryRequeueAfterSuspension(PublicMatchState match, Exception failure)
    {
        if (failure is not AccountSuspendedException suspension)
        {
            return false;
        }
        MatchmakingTicket? suspended = FindSuspendedTicket(match, suspension.SuspendedUserIds);
        if (suspended is null || GetOtherTicket(match, suspended).IsDisconnected)
        {
            return false;
        }
        CancelCountdown(match, suspended, failure);
        return true;
    }

    private static MatchmakingTicket? FindSuspendedTicket(PublicMatchState match,
        IReadOnlyList<int> suspendedUserIds)
    {
        bool blackSuspended = match.BlackTicket.Player.UserId is int black
            && suspendedUserIds.Contains(black);
        bool whiteSuspended = match.WhiteTicket.Player.UserId is int white
            && suspendedUserIds.Contains(white);
        if (blackSuspended == whiteSuspended)
        {
            return null;
        }
        if (blackSuspended)
        {
            return match.BlackTicket;
        }
        return match.WhiteTicket;
    }

    private void PairWaitingPlayers()
    {
        if (_waiting.Count < GameSessionRules.PlayerCount)
        {
            return;
        }

        MatchmakingTicket blackTicket = _waiting.First!.Value;
        MatchmakingTicket whiteTicket = _waiting.First.Next!.Value;
        _waiting.RemoveFirst();
        _waiting.RemoveFirst();
        blackTicket.QueueNode = null;
        whiteTicket.QueueNode = null;

        DateTimeOffset countdownEndsAt = _timeProvider.GetUtcNow()
            .Add(countdownDuration);
        var match = new PublicMatchState(
            blackTicket, whiteTicket, countdownEndsAt);
        blackTicket.Match = match;
        whiteTicket.Match = match;
        PublishCountdown(match);
    }

    private static void PublishCountdown(PublicMatchState match)
    {
        MatchCountdownStartedNotification blackEvent = new MatchCountdownStartedNotification(
            match.WhiteTicket.Player.DisplayName, match.CountdownEndsAt)
        {
            Match = match,
            OpponentAvatarId = match.WhiteTicket.Player.AvatarId
        };
        MatchCountdownStartedNotification whiteEvent = new MatchCountdownStartedNotification(
            match.BlackTicket.Player.DisplayName, match.CountdownEndsAt)
        {
            Match = match,
            OpponentAvatarId = match.BlackTicket.Player.AvatarId
        };
        match.BlackTicket.Notifications.Writer.TryWrite(blackEvent);
        match.WhiteTicket.Notifications.Writer.TryWrite(whiteEvent);
    }

    private void CancelCountdown(
        PublicMatchState match,
        MatchmakingTicket cancellingTicket,
        Exception? failure = null)
    {
        match.IsCompleted = true;
        match.CompleteCountdown();
        MatchmakingTicket remainingTicket = GetOtherTicket(match, cancellingTicket);
        cancellingTicket.Match = null;
        _activeTickets.Remove(cancellingTicket.Player.PlayerKey);
        cancellingTicket.Notifications.Writer.TryComplete(failure);
        remainingTicket.Match = null;
        match.PreparationFinished.TrySetResult();
        remainingTicket.Notifications.Writer.TryWrite(
            new MatchCountdownCancelledNotification
            {
                ParticipantSuspended = failure is AccountSuspendedException
            });
        remainingTicket.Notifications.Writer.TryWrite(
            new SearchQueuedNotification());
        remainingTicket.QueueNode = _waiting.AddFirst(remainingTicket);
        PairWaitingPlayers();
    }

    private static MatchmakingTicket GetOtherTicket(
        PublicMatchState match,
        MatchmakingTicket ticket)
    {
        if (match.BlackTicket == ticket)
        {
            return match.WhiteTicket;
        }

        return match.BlackTicket;
    }

    private static MatchmakingTicket? FindRemainingPlayer(PublicMatchState match,
        GameConnectionPresence presence)
    {
        bool blackConfirmed = !match.BlackTicket.IsDisconnected
            && (presence.BlackConnected || match.WhiteTicket.IsDisconnected);
        bool whiteConfirmed = !match.WhiteTicket.IsDisconnected
            && (presence.WhiteConnected || match.BlackTicket.IsDisconnected);
        if (blackConfirmed == whiteConfirmed)
        {
            return null;
        }
        return blackConfirmed ? match.BlackTicket : match.WhiteTicket;
    }

    private void FinishMatch(PublicMatchState match, Exception? failure = null)
    {
        match.IsCompleted = true;
        match.CompleteCountdown();
        match.PreparationFinished.TrySetResult();
        RemovePlayer(match.BlackTicket);
        RemovePlayer(match.WhiteTicket);
        match.BlackTicket.Notifications.Writer.TryComplete(failure);
        match.WhiteTicket.Notifications.Writer.TryComplete(failure);
    }

    private static void PublishGameStarted(PublicMatchState match, long gameId)
    {
        PublicGameStartedNotification blackEvent = CreateGameStartedEvent(
            gameId,
            match.WhiteTicket.Player.DisplayName,
            DatabaseValues.StoneColors.Black);
        PublicGameStartedNotification whiteEvent = CreateGameStartedEvent(
            gameId,
            match.BlackTicket.Player.DisplayName,
            DatabaseValues.StoneColors.White);
        match.BlackTicket.Notifications.Writer.TryWrite(blackEvent);
        match.WhiteTicket.Notifications.Writer.TryWrite(whiteEvent);
    }

    private static PublicGameStartedNotification CreateGameStartedEvent(
        long gameId,
        string opponentName,
        string stoneColor)
    {
        return new PublicGameStartedNotification(gameId, opponentName, stoneColor)
        {
            Configuration = new LobbyConfiguration(PublicGameRules.CaptureGoal,
                PublicGameRules.GameTimeSeconds, PublicGameRules.TurnTimeSeconds)
        };
    }

    private void RemovePlayer(MatchmakingTicket ticket)
    {
        _activeTickets.Remove(ticket.Player.PlayerKey);
        ticket.Match = null;
    }
}
