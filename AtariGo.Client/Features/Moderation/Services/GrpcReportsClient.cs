using System.Diagnostics;

using Grpc.Core;

using AtariGo.Client.Shared.Services;
using AtariGo.Client.Features.Moderation.Models;
using AtariGo.Client.Shared.Models;
using AtariGo.Client.Shared.Services.Diagnostics;
using AtariGo.Client.Shared.Services.Transport;
using AtariGo.Contracts;

namespace AtariGo.Client.Features.Moderation.Services;

public sealed class GrpcReportsClient : IReportClient
{
    private readonly string _sessionToken;
    private readonly AtariGo.Contracts.Reports.ReportsClient _client;

    public GrpcReportsClient(string sessionToken)
        : this(sessionToken, GrpcClientConnection.Shared.CallInvoker)
    {
    }

    public GrpcReportsClient(string sessionToken, CallInvoker callInvoker)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionToken);
        ArgumentNullException.ThrowIfNull(callInvoker);
        _sessionToken = sessionToken;
        _client = new AtariGo.Contracts.Reports.ReportsClient(callInvoker);
    }

    public async Task<PlayerReportResult> SubmitReportAsync(
        PlayerReportDraft draft, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(draft);
        PlayerReportResult result;
        try
        {
            Metadata headers = GrpcCallPolicy.CreateHeaders(_sessionToken);
            SubmitReportResponse response = await _client.SubmitReportAsync(
                new SubmitReportRequest
                {
                    GameId = draft.GameId,
                    Category = MapCategory(draft.Category),
                    Description = draft.Description ?? string.Empty
                }, GrpcCallPolicy.CreateOptions(cancellationToken, headers)).ResponseAsync;
            cancellationToken.ThrowIfCancellationRequested();
            result = MapResponse(response);
        }
        catch (RpcException exception)
        {
            ClientFailureReason reason = cancellationToken.IsCancellationRequested
                ? ClientFailureReason.Cancelled : GrpcClientFailures.GetReason(exception);
            result = CreateFailure(reason);
        }
        catch (OperationCanceledException)
        {
            result = CreateFailure(cancellationToken.IsCancellationRequested
                ? ClientFailureReason.Cancelled : ClientFailureReason.Timeout);
        }
        return result;
    }

    private static ReportCategory MapCategory(PlayerReportCategory category)
    {
        return category switch
        {
            PlayerReportCategory.Chat => ReportCategory.Chat,
            PlayerReportCategory.Inactivity => ReportCategory.Inactivity,
            PlayerReportCategory.Manipulation => ReportCategory.Manipulation,
            _ => ReportCategory.Unspecified
        };
    }

    private static PlayerReportResult MapResponse(SubmitReportResponse response)
    {
        PlayerReportStatus? status = response.Result switch
        {
            ReportResult.Accepted => PlayerReportStatus.Accepted,
            ReportResult.AlreadyReported => PlayerReportStatus.AlreadyReported,
            ReportResult.NotParticipant => PlayerReportStatus.NotParticipant,
            ReportResult.OpponentIsGuest => PlayerReportStatus.OpponentIsGuest,
            ReportResult.ChatMuted => PlayerReportStatus.ChatMuted,
            ReportResult.InvalidRequest => PlayerReportStatus.InvalidRequest,
            ReportResult.DescriptionTooLong => PlayerReportStatus.DescriptionTooLong,
            _ => null
        };
        return status.HasValue
            ? new PlayerReportResult { Status = status.Value }
            : CreateFailure(ClientFailureReason.RequestFailed);
    }

    private static PlayerReportResult CreateFailure(ClientFailureReason failure)
    {
        if (failure != ClientFailureReason.Cancelled)
        {
            Trace.TraceWarning("Report submission failed: {0}.",
                ClientDiagnostics.GetPublicResult(failure));
        }
        return new PlayerReportResult { Failure = failure };
    }
}
