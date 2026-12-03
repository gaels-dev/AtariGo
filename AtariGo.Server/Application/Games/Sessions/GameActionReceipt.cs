namespace AtariGo.Server.Application.Games.Sessions;

internal sealed record GameActionReceipt(GameActionCommand Command, GameActionResult Result);
