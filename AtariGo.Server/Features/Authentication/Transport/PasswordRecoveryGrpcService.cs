using Grpc.Core;

using Microsoft.Extensions.Options;

using AtariGo.Contracts;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;

namespace AtariGo.Server.Features.Authentication.Transport;

public sealed class PasswordRecoveryGrpcService : PasswordRecovery.PasswordRecoveryBase
{
    private readonly IPasswordRecoveryService _recovery;
    private readonly AuthenticationRequestLimiter _limiter;
    private readonly PasswordRecoveryOptions _options;
    private readonly ILogger<PasswordRecoveryGrpcService> _logger;

    public PasswordRecoveryGrpcService(IPasswordRecoveryService recovery,
        AuthenticationRequestLimiter limiter, IOptions<PasswordRecoveryOptions> options,
        ILogger<PasswordRecoveryGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(recovery);
        ArgumentNullException.ThrowIfNull(limiter);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _recovery = recovery;
        _limiter = limiter;
        _options = options.Value;
        _logger = logger;
    }

    private bool CanRequest(ServerCallContext context)
    {
        string address = context.GetHttpContext().Connection.RemoteIpAddress?.ToString()
            ?? "unknown";
        return _limiter.TryAcquireRecovery(address);
    }

    private async Task<PasswordRecoveryResponse> ExecuteAsync(Func<Task<RecoveryResult>> operation,
        ServerCallContext context, int resendAfterSeconds = 0)
    {
        try
        {
            RecoveryResult result = await operation();
            if (result == RecoveryResult.NotSaved)
            {
                _logger.LogWarning("The password reset write was rolled back.");
            }
            return CreateResponse(result, resendAfterSeconds);
        }
        catch (OperationCanceledException)
        {
            throw new RpcException(new Status(StatusCode.Cancelled,
                "The password recovery operation was not confirmed."));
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

    private static PasswordRecoveryResponse CreateResponse(RecoveryResult result,
        int resendAfterSeconds = 0)
    {
        RecoveryStatus status = result switch
        {
            RecoveryResult.Accepted => RecoveryStatus.Accepted,
            RecoveryResult.Reset => RecoveryStatus.Reset,
            RecoveryResult.InvalidCode => RecoveryStatus.InvalidCode,
            RecoveryResult.InvalidPassword => RecoveryStatus.InvalidPassword,
            RecoveryResult.ConfirmationMismatch => RecoveryStatus.ConfirmationMismatch,
            RecoveryResult.RateLimited => RecoveryStatus.RateLimited,
            RecoveryResult.DeliveryFailed => RecoveryStatus.DeliveryFailed,
            RecoveryResult.NotSaved => RecoveryStatus.NotSaved,
            _ => RecoveryStatus.Unavailable
        };
        return new PasswordRecoveryResponse
        {
            Status = status,
            ResendAfterSeconds = result is RecoveryResult.Accepted or RecoveryResult.DeliveryFailed
                ? resendAfterSeconds : 0
        };
    }

    public override Task<PasswordRecoveryResponse> RequestPasswordRecovery(
        PasswordRecoveryRequest request, ServerCallContext context)
    {
        if (!CanRequest(context))
        {
            return Task.FromResult(CreateResponse(RecoveryResult.RateLimited));
        }
        var command = new RecoveryRequestCommand
        {
            Identifier = request.Identifier,
            CultureName = request.CultureName
        };
        return ExecuteAsync(() => _recovery.RequestAsync(command, context.CancellationToken),
            context, _options.ResendSeconds);
    }

    public override Task<PasswordRecoveryResponse> ResetPassword(ResetPasswordRequest request,
        ServerCallContext context)
    {
        if (!CanRequest(context))
        {
            return Task.FromResult(CreateResponse(RecoveryResult.RateLimited));
        }
        var command = new PasswordResetCommand
        {
            Identifier = request.Identifier,
            Code = request.Code,
            NewPassword = request.NewPassword,
            Confirmation = request.Confirmation
        };
        return ExecuteAsync(() => _recovery.ResetAsync(command, context.CancellationToken),
            context);
    }
}
