using Grpc.Core;

using AtariGo.Server.Features.Moderation.Transport;
using AtariGo.Contracts;
using AtariGo.Server.Features.Rooms.Application;

namespace AtariGo.Server.Features.Rooms.Transport;

internal static class RoomGrpcMapping
{
    public static RoomSnapshot MapRoom(RoomOperationResult result)
    {
        return MapRoom(RequireRoom(result));
    }

    public static RoomSnapshot MapRoom(PrivateRoom room)
    {
        ArgumentNullException.ThrowIfNull(room);
        var snapshot = new RoomSnapshot
        {
            RoomId = room.RoomId,
            InvitationCode = room.InvitationCode,
            Configuration = new RoomConfiguration
            {
                CaptureGoal = room.Configuration.CaptureGoal,
                GameTimeSeconds = room.Configuration.GameTimeSeconds,
                TurnTimeSeconds = room.Configuration.TurnTimeSeconds
            },
            Version = room.Version,
            State = RoomState.Waiting,
            StartAttemptId = room.StartAttemptId?.ToString("N") ?? string.Empty,
            Notice = MapNotice(room.Notice)
        };

        if (room.IsClosed)
        {
            snapshot.State = RoomState.Closed;
        }

        if (room.GameId is long gameId)
        {
            snapshot.GameId = gameId;
            snapshot.State = RoomState.Started;
        }

        snapshot.Participants.Add(MapParticipant(room.Host, isHost: true));
        if (room.Opponent is not null)
        {
            snapshot.Participants.Add(MapParticipant(room.Opponent, isHost: false));
        }

        return snapshot;
    }

    public static RoomParticipant MapParticipant(LobbyParticipant participant, bool isHost)
    {
        ArgumentNullException.ThrowIfNull(participant);
        return new RoomParticipant
        {
            UserId = participant.UserId,
            UserName = participant.UserName,
            IsHost = isHost
        };
    }

    public static PrivateRoom RequireRoom(RoomOperationResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.Status != RoomOperationStatus.Success)
        {
            throw CreateRoomFailure(result.Status);
        }

        return result.Room ?? throw new InvalidOperationException("Room result is missing.");
    }

    private static RoomNotice MapNotice(PrivateRoomNotice notice)
    {
        return notice switch
        {
            PrivateRoomNotice.HostDisconnected => RoomNotice.HostDisconnected,
            PrivateRoomNotice.OpponentDisconnected => RoomNotice.OpponentDisconnected,
            PrivateRoomNotice.StartRecovery => RoomNotice.StartRecovery,
            PrivateRoomNotice.StartExpired => RoomNotice.StartExpired,
            PrivateRoomNotice.SavedStartDisconnected => RoomNotice.SavedStartDisconnected,
            PrivateRoomNotice.ParticipantSuspended => RoomNotice.ParticipantSuspended,
            PrivateRoomNotice.HostClosedRoom => RoomNotice.HostClosedRoom,
            PrivateRoomNotice.RoomExpired => RoomNotice.RoomExpired,
            _ => RoomNotice.None
        };
    }

    internal static RpcException CreateRoomFailure(RoomOperationStatus status)
    {
        return status switch
        {
            RoomOperationStatus.InvalidConfiguration => new RpcException(new Status(
                StatusCode.InvalidArgument, "Invalid room configuration.")),
            RoomOperationStatus.AlreadyHosting => new RpcException(new Status(
                StatusCode.FailedPrecondition, "Close the existing room first.")),
            RoomOperationStatus.NotFound => new RpcException(new Status(
                StatusCode.NotFound, "Room not found.")),
            RoomOperationStatus.VersionMismatch => new RpcException(new Status(
                StatusCode.Aborted, "The room version has changed.")),
            RoomOperationStatus.Full => new RpcException(new Status(
                StatusCode.ResourceExhausted, "The room is full.")),
            _ => CreateRoomStateFailure(status)
        };
    }

    private static RpcException CreateRoomStateFailure(RoomOperationStatus status)
    {
        return status switch
        {
            RoomOperationStatus.HostRequired => new RpcException(new Status(
                StatusCode.PermissionDenied, "Only the host can update the configuration.")),
            RoomOperationStatus.NotMember => new RpcException(new Status(
                StatusCode.PermissionDenied, "Room membership is required.")),
            RoomOperationStatus.CannotStart => new RpcException(new Status(
                StatusCode.FailedPrecondition, "Two participants are required.")),
            RoomOperationStatus.AccountRestricted =>
                AccountSanctionGrpcErrors.CreateParticipantSuspended(),
            RoomOperationStatus.StartInProgress => new RpcException(new Status(
                StatusCode.FailedPrecondition, "The room is starting or has started.")),
            RoomOperationStatus.StartInterrupted => new RpcException(new Status(
                StatusCode.FailedPrecondition, "The room start was interrupted.")),
            _ => new RpcException(new Status(StatusCode.Internal, "Room operation failed."))
        };
    }
}
