using Grpc.Core;

using AtariGo.Server.Infrastructure.Grpc;
using AtariGo.Contracts;
using AtariGo.Server.Features.Games.Application.History;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Infrastructure.Diagnostics;

namespace AtariGo.Server.Features.Games.Transport;

public sealed class GameHistoryGrpcService : GameHistory.GameHistoryBase
{
    private readonly IGameHistoryService _history;
    private readonly ISessionService _sessions;
    private readonly ILogger<GameHistoryGrpcService> _logger;

    public GameHistoryGrpcService(IGameHistoryService history, ISessionService sessions,
        ILogger<GameHistoryGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(sessions);
        ArgumentNullException.ThrowIfNull(logger);
        _history = history;
        _sessions = sessions;
        _logger = logger;
    }

    private async Task<ListGamesByPlayerResponse> ReadHistoryAsync(ServerCallContext context)
    {
        string token = SessionRequestAuthentication.GetSessionToken(context, _logger);
        SessionIdentity? identity = await _sessions.ValidateSessionAsync(
            token, context.CancellationToken);
        if (identity is null)
        {
            throw SessionRequestAuthentication.CreateUnauthenticatedException();
        }
        IReadOnlyList<GameHistoryEntry> entries = await _history.ListGamesByPlayerAsync(
            identity, context.CancellationToken);
        var response = new ListGamesByPlayerResponse();
        foreach (GameHistoryEntry entry in entries)
        {
            response.Entries.Add(MapEntry(entry));
        }
        return response;
    }

    private static GameHistorySummary MapEntry(GameHistoryEntry entry)
    {
        DateTime utc = DateTime.SpecifyKind(entry.PlayedAtUtc, DateTimeKind.Utc);
        return new GameHistorySummary
        {
            GameId = entry.GameId,
            PlayedAtUnixMilliseconds = new DateTimeOffset(utc).ToUnixTimeMilliseconds(),
            OpponentName = entry.OpponentName,
            Result = entry.Result,
            StoneColor = entry.StoneColor,
            OpponentStoneColor = entry.OpponentStoneColor,
            State = entry.State
        };
    }

    private RpcException CreateFailure(Exception exception, StatusCode status)
    {
        ServerFailureDiagnostics.Report(_logger, exception, "Read game history");
        return new RpcException(new Status(status, "The game history is unavailable."));
    }

    public override async Task<ListGamesByPlayerResponse> ListGamesByPlayer(
        ListGamesByPlayerRequest request, ServerCallContext context)
    {
        try
        {
            return await ReadHistoryAsync(context);
        }
        catch (OperationCanceledException)
            when (context.CancellationToken.IsCancellationRequested)
        {
            throw new RpcException(new Status(StatusCode.Cancelled,
                    "The query was cancelled."));
        }
        catch (InvalidOperationException exception)
            when (!DatabaseConnectionSettings.IsOperationFailure(exception))
        {
            throw CreateFailure(exception, StatusCode.Internal);
        }
        catch (Exception exception)
            when (DatabaseConnectionSettings.IsOperationFailure(exception))
        {
            DatabaseConnectionSettings.ReportOperationFailure(exception, _logger, context.Method);
            throw new RpcException(new Status(StatusCode.Unavailable,
                DatabaseConnectionSettings.OperationFailureMessage), new Metadata
                {
                    { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable }
                });
        }
    }
}
