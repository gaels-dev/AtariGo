namespace AtariGo.Server.Features.Authentication.Application;

public sealed record LoginChallengeCommand(string ChallengeToken, string CultureName);
