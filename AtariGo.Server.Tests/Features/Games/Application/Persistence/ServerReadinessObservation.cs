using Grpc.Core;

using AtariGo.Contracts;

namespace AtariGo.Server.Tests.Features.Games.Application.Persistence;

internal sealed record ServerReadinessObservation
{
    public bool IsRunning { get; init; }

    public IReadOnlyList<string> Logs { get; init; } = Array.Empty<string>();

    public string? GameState { get; init; }

    public int TableCount { get; init; }

    public int LeaderboardCount { get; init; }

    public LoginResult LoginResult { get; init; }

    public RegistrationResult RegistrationResult { get; init; }

    public int UserCount { get; init; }

    public int CredentialCount { get; init; }

    public int ProfileCount { get; init; }

    public IReadOnlyDictionary<string, RpcException?> Failures { get; init; } =
        new Dictionary<string, RpcException?>();
}
