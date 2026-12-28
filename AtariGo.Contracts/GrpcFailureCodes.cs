namespace AtariGo.Contracts;

public static class GrpcFailureCodes
{
    public const string TrailerKey = "atari-error-code";
    public const string AccountSuspended = "account-suspended";
    public const string ParticipantSuspended = "participant-suspended";
    public const string SuspensionCategoryTrailerKey = "atari-suspension-category";
    public const string SuspensionEndsAtTrailerKey = "atari-suspension-ends-at";
    public const string CredentialRevoked = "credential-revoked";
    public const string DatabaseUnavailable = "database-unavailable";
    public const string DatabaseSchemaMissing = "database-schema-missing";
    public const string ServerUnavailable = "server-unavailable";
}
