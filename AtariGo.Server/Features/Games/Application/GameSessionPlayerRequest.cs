
namespace AtariGo.Server.Features.Games.Application;

public sealed record GameSessionPlayerRequest(
    long GameId,
    int? UserId,
    Guid? GuestIdentityId);
