namespace AtariGo.Server.Features.Games.Application;

public readonly record struct PublicGameEntryResult(bool Started, GameConnectionPresence Presence);
