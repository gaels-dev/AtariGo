namespace AtariGo.Server.Features.Games.Application.Sessions;

public sealed record GameSessionParticipant(
    string PlayerKey,
    string DisplayName,
    string StoneColor);
