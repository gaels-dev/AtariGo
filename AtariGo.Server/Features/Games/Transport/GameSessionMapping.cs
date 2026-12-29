using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.GameLogic.Models;
using AtariGo.Server.Features.Games.Application;
using AtariGo.Server.Features.Games.Application.Sessions;
using DomainChatRejectionReason =
    AtariGo.Server.Features.Games.Application.Sessions.ChatMessageRejectionReason;
using DomainSnapshot = AtariGo.Server.Features.Games.Application.Sessions.GameSessionSnapshot;
using ProtoChatRejectionReason = AtariGo.Contracts.ChatMessageRejectionReason;
using ProtoSnapshot = AtariGo.Contracts.GameSessionSnapshot;

namespace AtariGo.Server.Features.Games.Transport;

internal static class GameSessionMapping
{
    public static GameActionCommand MapAction(GameSessionClientEvent clientEvent)
    {
        ArgumentNullException.ThrowIfNull(clientEvent);
        if (clientEvent.EventCase == GameSessionClientEvent.EventOneofCase.SubmitMove)
        {
            SubmitGameMove move = clientEvent.SubmitMove;
            return new GameActionCommand
            {
                ActionId = move.ActionId,
                ExpectedVersion = move.ExpectedVersion,
                Row = move.Row,
                Column = move.Column
            };
        }
        if (clientEvent.EventCase == GameSessionClientEvent.EventOneofCase.Surrender)
        {
            return new GameActionCommand
            {
                ActionId = clientEvent.Surrender.ActionId,
                IsSurrender = true
            };
        }
        throw new RpcException(new Status(StatusCode.InvalidArgument,
            "The game action is unsupported."));
    }

    public static GameSessionServerEvent MapDelivery(GameSessionDelivery delivery)
    {
        ArgumentNullException.ThrowIfNull(delivery);
        if (delivery.ActionResult is GameActionResult action)
        {
            return new GameSessionServerEvent
            {
                ActionResult = new GameActionResponse
                {
                    ActionId = action.ActionId,
                    IsAccepted = action.IsAccepted,
                    Rejection = action.Rejection,
                    Version = action.Version
                }
            };
        }

        if (delivery.Snapshot is not null)
        {
            return new GameSessionServerEvent
            {
                Snapshot = MapSnapshot(delivery.Snapshot)
            };
        }

        if (delivery.ChatMessage is not null)
        {
            return new GameSessionServerEvent
            {
                ChatMessage = MapChatMessage(
                    delivery.ChatMessage,
                    delivery.RecipientPlayerKey)
            };
        }

        if (delivery.RejectionReason is DomainChatRejectionReason rejectionReason)
        {
            return new GameSessionServerEvent
            {
                ChatMessageRejected = new ChatMessageRejected
                {
                    Reason = MapRejectionReason(rejectionReason)
                }
            };
        }

        throw new InvalidOperationException(
            "The game session delivery does not contain an event.");
    }

    private static ProtoSnapshot MapSnapshot(
        DomainSnapshot snapshot)
    {
        ProtoSnapshot responseSnapshot = new ProtoSnapshot
        {
            GameId = snapshot.GameId,
            BoardSize = snapshot.BoardSize,
            CaptureGoal = snapshot.CaptureGoal,
            TurnTimeSeconds = snapshot.TurnTimeSeconds,
            PlayerName = snapshot.Player.DisplayName,
            PlayerStoneColor = snapshot.Player.StoneColor,
            OpponentName = snapshot.Opponent.DisplayName,
            OpponentStoneColor = snapshot.Opponent.StoneColor,
            OpponentConnected = snapshot.OpponentConnected,
            OpponentDisconnected = snapshot.OpponentDisconnected,
            MaximumChatMessageLength = snapshot.MaximumChatMessageLength,
            EntryConfirmationRequired = snapshot.RequiresEntryConfirmation
        };
        foreach (GameSessionBoardCell cell in snapshot.Cells)
        {
            responseSnapshot.Cells.Add(MapCell(cell));
        }

        foreach (GameSessionChatMessage chatMessage in snapshot.ChatHistory)
        {
            responseSnapshot.ChatHistory.Add(MapChatMessage(
                chatMessage,
                snapshot.Player.PlayerKey));
        }

        ApplyProgress(responseSnapshot, snapshot);
        return responseSnapshot;
    }

    private static GameChatMessage MapChatMessage(
        GameSessionChatMessage chatMessage,
        string recipientPlayerKey)
    {
        return new GameChatMessage
        {
            SenderName = chatMessage.SenderName,
            Text = chatMessage.Text,
            SentAtUnixMilliseconds = chatMessage.SentAtUnixMilliseconds,
            IsSender = chatMessage.SenderPlayerKey == recipientPlayerKey
        };
    }

    private static ProtoChatRejectionReason MapRejectionReason(
        DomainChatRejectionReason reason)
    {
        return reason switch
        {
            DomainChatRejectionReason.Empty => ProtoChatRejectionReason.Empty,
            DomainChatRejectionReason.TooLong => ProtoChatRejectionReason.TooLong,
            DomainChatRejectionReason.Muted => ProtoChatRejectionReason.Muted,
            DomainChatRejectionReason.RateLimited => ProtoChatRejectionReason.RateLimited,
            DomainChatRejectionReason.GuestNotAllowed
                => ProtoChatRejectionReason.GuestNotAllowed,
            _ => ProtoChatRejectionReason.Unspecified
        };
    }

    private static GameBoardCell MapCell(GameSessionBoardCell cell)
    {
        return new GameBoardCell
        {
            Row = cell.Row,
            Column = cell.Column,
            Stone = MapStone(cell.Stone)
        };
    }

    private static GameStoneState MapStone(string stone)
    {
        if (stone == GameSessionRules.BlackStoneColor)
        {
            return GameStoneState.Black;
        }

        if (stone == GameSessionRules.WhiteStoneColor)
        {
            return GameStoneState.White;
        }

        return GameStoneState.Empty;
    }

    private static void ApplyProgress(ProtoSnapshot target, DomainSnapshot source)
    {
        GameRuntimeState? progress = source.Progress;
        if (progress is null)
        {
            return;
        }
        GameState board = progress.Board;
        target.Version = source.Version;
        target.Status = progress.Status;
        target.CurrentTurn = MapStone(board.CurrentTurn);
        target.BlackCaptures = board.BlackCaptures;
        target.WhiteCaptures = board.WhiteCaptures;
        target.Winner = MapStone(board.Winner);
        target.EndReason = progress.EndReason;
        target.TurnNumber = board.TurnNumber;
        target.TurnConfirmationPending = progress.PendingTurnVersion.HasValue;
        target.TurnConfirmationVersion = progress.PendingTurnVersion ?? 0;
        if (source.OpponentReconnectDeadlineUtc is DateTime reconnectDeadline)
        {
            target.OpponentReconnectDeadlineUnixMilliseconds = new DateTimeOffset(
                DateTime.SpecifyKind(reconnectDeadline, DateTimeKind.Utc))
                .ToUnixTimeMilliseconds();
        }
        target.HasLastMove = board.LastMove.HasValue;
        if (board.LastMove is BoardPosition position)
        {
            target.LastMoveRow = position.Row;
            target.LastMoveColumn = position.Column;
        }
        ApplyTurnClock(target, source, progress);
    }

    private static void ApplyTurnClock(ProtoSnapshot target, DomainSnapshot source,
        GameRuntimeState progress)
    {
        DateTime now = source.ServerTimeUtc;
        StoneColor currentTurn = progress.Board.CurrentTurn;
        target.TurnPaused = progress.PausedTurnRemainingMilliseconds.HasValue;
        long full = (long)TimeSpan.FromSeconds(source.TurnTimeSeconds).TotalMilliseconds;
        long remaining = progress.PausedTurnRemainingMilliseconds
            ?? Math.Clamp((long)(progress.DeadlineUtc - now).TotalMilliseconds, 0, full);
        bool playing = progress.Status == GameRuntimeState.Playing;
        target.BlackRemainingMilliseconds = playing && currentTurn == StoneColor.Black
            ? remaining : full;
        target.WhiteRemainingMilliseconds = playing && currentTurn == StoneColor.White
            ? remaining : full;
        if (!target.TurnPaused)
        {
            target.TurnEndsAtUnixMilliseconds = new DateTimeOffset(
                DateTime.SpecifyKind(progress.DeadlineUtc, DateTimeKind.Utc))
                .ToUnixTimeMilliseconds();
        }
        target.ServerTimeUnixMilliseconds = new DateTimeOffset(
            DateTime.SpecifyKind(now, DateTimeKind.Utc)).ToUnixTimeMilliseconds();
    }

    private static GameStoneState MapStone(StoneColor stone)
    {
        return stone switch
        {
            StoneColor.Black => GameStoneState.Black,
            StoneColor.White => GameStoneState.White,
            _ => GameStoneState.Empty
        };
    }
}
