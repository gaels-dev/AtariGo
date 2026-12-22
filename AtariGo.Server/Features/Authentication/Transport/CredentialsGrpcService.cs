using Grpc.Core;

using AtariGo.Server.Infrastructure.Grpc;
using AtariGo.Contracts;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Features.Authentication.Application.Credentials;

namespace AtariGo.Server.Features.Authentication.Transport;

public sealed class CredentialsGrpcService : Credentials.CredentialsBase
{
    private readonly ICredentialsService _credentials;
    private readonly ISessionService _sessions;
    private readonly ILogger<CredentialsGrpcService> _logger;

    public CredentialsGrpcService(ICredentialsService credentials, ISessionService sessions,
        ILogger<CredentialsGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        ArgumentNullException.ThrowIfNull(sessions);
        ArgumentNullException.ThrowIfNull(logger);
        _credentials = credentials;
        _sessions = sessions;
        _logger = logger;
    }

    private async Task<ChangePasswordResponse> ChangeCredentialAsync(ChangePasswordRequest request,
        ServerCallContext context)
    {
        string token = SessionRequestAuthentication.GetSessionToken(context, _logger);
        SessionIdentity? identity = await _sessions.ValidateSessionAsync(token,
            context.CancellationToken);
        if (identity is null)
        {
            throw SessionRequestAuthentication.CreateUnauthenticatedException();
        }
        var command = new ChangePasswordCommand
        {
            CurrentPassword = request.CurrentPassword,
            NewPassword = request.NewPassword,
            Confirmation = request.Confirmation
        };
        ChangePasswordResult result = await _credentials.ChangePasswordAsync(identity, command,
            context.CancellationToken);
        return new ChangePasswordResponse { Status = MapResult(result) };
    }

    private static PasswordChangeStatus MapResult(ChangePasswordResult result)
    {
        return result switch
        {
            ChangePasswordResult.Changed => PasswordChangeStatus.Changed,
            ChangePasswordResult.IncorrectCurrentPassword =>
                PasswordChangeStatus.IncorrectCurrentPassword,
            ChangePasswordResult.InvalidNewPassword => PasswordChangeStatus.InvalidNewPassword,
            ChangePasswordResult.ConfirmationMismatch => PasswordChangeStatus.ConfirmationMismatch,
            ChangePasswordResult.CredentialChanged => PasswordChangeStatus.CredentialChanged,
            _ => PasswordChangeStatus.AccountUnavailable
        };
    }

    public override async Task<ChangePasswordResponse> ChangePassword(ChangePasswordRequest request,
        ServerCallContext context)
    {
        try
        {
            return await ChangeCredentialAsync(request, context);
        }
        catch (OperationCanceledException)
            when (context.CancellationToken.IsCancellationRequested)
        {
            throw new RpcException(new Status(StatusCode.Cancelled,
                "The password change was not confirmed."));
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
