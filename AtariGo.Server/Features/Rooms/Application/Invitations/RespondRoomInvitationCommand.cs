namespace AtariGo.Server.Features.Rooms.Application.Invitations;

public sealed record RespondRoomInvitationCommand(long InvitationId, bool Accept);
