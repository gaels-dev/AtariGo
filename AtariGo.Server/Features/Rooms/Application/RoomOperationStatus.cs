namespace AtariGo.Server.Features.Rooms.Application;

public enum RoomOperationStatus
{
    Success,
    InvalidConfiguration,
    AlreadyHosting,
    NotFound,
    NotMember,
    Full,
    CannotStart,
    VersionMismatch,
    HostRequired,
    StartInProgress,
    AccountRestricted,
    StartInterrupted
}
