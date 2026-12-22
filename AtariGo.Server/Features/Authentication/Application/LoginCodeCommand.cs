namespace AtariGo.Server.Features.Authentication.Application;

public sealed record LoginCodeCommand(string ChallengeToken, string Code);
