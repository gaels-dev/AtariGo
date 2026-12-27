namespace AtariGo.Client.Shared.Models;

public enum ClientFailureReason
{
    None,
    Cancelled,
    Timeout,
    Unavailable,
    SessionExpired,
    PermissionDenied,
    NotFound,
    VersionConflict,
    RequestFailed,
    InvalidRequest,
    ConnectionReplaced,
    CapacityExceeded,
    ReconnectionExpired,
    DatabaseUnavailable,
    DatabaseSchemaMissing,
    ServerUnavailable,
    CredentialRevoked,
    ConnectionRecoveryTimeout,
    GuestIdentityInvalid
}
