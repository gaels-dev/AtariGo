namespace AtariGo.Server.Application.Games.Sessions;

public sealed record GameSessionParticipant(
    string PlayerKey,
    string DisplayName,
    string StoneColor);
