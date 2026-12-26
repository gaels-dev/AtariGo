namespace AtariGo.Server.Features.Moderation.Application.Reports;

public enum ReportSubmissionStatus
{
    Accepted,
    AlreadyReported,
    NotParticipant,
    OpponentIsGuest,
    ChatMuted,
    InvalidRequest,
    DescriptionTooLong
}
