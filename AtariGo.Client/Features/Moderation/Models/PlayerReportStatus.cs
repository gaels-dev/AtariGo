namespace AtariGo.Client.Features.Moderation.Models;

public enum PlayerReportStatus
{
    Accepted,
    AlreadyReported,
    NotParticipant,
    OpponentIsGuest,
    ChatMuted,
    InvalidRequest,
    DescriptionTooLong
}
