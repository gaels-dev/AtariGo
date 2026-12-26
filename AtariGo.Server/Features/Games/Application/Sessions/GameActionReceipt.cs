namespace AtariGo.Server.Features.Games.Application.Sessions;

internal sealed record GameActionReceipt(GameActionCommand Command, GameActionResult Result);
