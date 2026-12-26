using Microsoft.EntityFrameworkCore;

using Grpc.Core;

using AtariGo.Server.Infrastructure.Grpc;
using AtariGo.Contracts;
using AtariGo.Contracts.Validation;
using AtariGo.Server.Features.Moderation.Application.Reports;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Infrastructure.Diagnostics;

namespace AtariGo.Server.Features.Moderation.Transport;

public sealed class ReportsGrpcService : Reports.ReportsBase
{
    private readonly IReportService _reports;
    private readonly ISessionService _sessions;
    private readonly ILogger<ReportsGrpcService> _logger;

    public ReportsGrpcService(IReportService reports, ISessionService sessions,
        ILogger<ReportsGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(reports);
        ArgumentNullException.ThrowIfNull(sessions);
        ArgumentNullException.ThrowIfNull(logger);
        _reports = reports;
        _sessions = sessions;
        _logger = logger;
    }

    private async Task<SubmitReportResponse> SubmitAuthorizedReportAsync(
        SubmitReportRequest request, ServerCallContext context)
    {
        string token = SessionRequestAuthentication.GetSessionToken(context, _logger);
        SessionIdentity? identity = await _sessions.ValidateSessionAsync(
            token, context.CancellationToken);
        if (identity is null)
        {
            throw SessionRequestAuthentication.CreateUnauthenticatedException();
        }
        SubmitReportCommand command = new SubmitReportCommand(
            request.GameId, MapCategory(request.Category), request.Description);
        ReportSubmissionResult result = await _reports.SubmitReportAsync(
            identity, command, context.CancellationToken);
        LogSubmissionResult(request, result);
        return new SubmitReportResponse
        {
            Result = MapResult(result.Status),
            ReportId = result.ReportId
        };
    }

    private void LogSubmissionResult(SubmitReportRequest request, ReportSubmissionResult result)
    {
        _logger.LogInformation("Report submission processed. GameId: {GameId}. "
            + "Result: {Result}. DescriptionLength: {DescriptionLength}. "
            + "MaximumDescriptionLength: {MaximumDescriptionLength}.",
            request.GameId, result.Status, request.Description.Length,
            DescriptionRules.MaximumLength);
    }

    private static ReportSubmissionCategory MapCategory(ReportCategory category)
    {
        return category switch
        {
            ReportCategory.Chat => ReportSubmissionCategory.Chat,
            ReportCategory.Inactivity => ReportSubmissionCategory.Inactivity,
            ReportCategory.Manipulation => ReportSubmissionCategory.Manipulation,
            _ => ReportSubmissionCategory.Unspecified
        };
    }

    private static ReportResult MapResult(ReportSubmissionStatus status)
    {
        return status switch
        {
            ReportSubmissionStatus.Accepted => ReportResult.Accepted,
            ReportSubmissionStatus.AlreadyReported => ReportResult.AlreadyReported,
            ReportSubmissionStatus.NotParticipant => ReportResult.NotParticipant,
            ReportSubmissionStatus.OpponentIsGuest => ReportResult.OpponentIsGuest,
            ReportSubmissionStatus.ChatMuted => ReportResult.ChatMuted,
            ReportSubmissionStatus.DescriptionTooLong => ReportResult.DescriptionTooLong,
            _ => ReportResult.InvalidRequest
        };
    }

    private RpcException CreateFailure(Exception exception, StatusCode status)
    {
        ServerFailureDiagnostics.Report(_logger, exception, "Submit report");
        return new RpcException(new Status(status, "The report could not be submitted."));
    }


    public override async Task<SubmitReportResponse> SubmitReport(
        SubmitReportRequest request, ServerCallContext context)
    {
        try
        {
            return await SubmitAuthorizedReportAsync(request, context);
        }
        catch (OperationCanceledException)
            when (context.CancellationToken.IsCancellationRequested)
        {
            throw new RpcException(new Status(StatusCode.Cancelled,
                "The report request was cancelled."));
        }
        catch (DbUpdateConcurrencyException)
        {
            _logger.LogWarning("Report submission had a concurrency conflict.");
            throw new RpcException(new Status(StatusCode.Aborted,
                "The report data changed during the operation."));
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
