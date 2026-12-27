using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Infrastructure.Configuration;

namespace AtariGo.Server.Features.Authentication.Transport;

public sealed class RegistrationGrpcService : Registration.RegistrationBase
{
    private static readonly IReadOnlyDictionary<RegistrationStatus, RegistrationResult> results =
        new Dictionary<RegistrationStatus, RegistrationResult>
        {
            [RegistrationStatus.Success] = RegistrationResult.Success,
            [RegistrationStatus.UsernameTaken] = RegistrationResult.UsernameTaken,
            [RegistrationStatus.EmailTaken] = RegistrationResult.EmailTaken,
            [RegistrationStatus.ReservedUserName] = RegistrationResult.ReservedUserName,
            [RegistrationStatus.VerificationRequired] = RegistrationResult.VerificationRequired,
            [RegistrationStatus.InvalidCode] = RegistrationResult.InvalidCode,
            [RegistrationStatus.CodeExpired] = RegistrationResult.CodeExpired,
            [RegistrationStatus.InvalidChallenge] = RegistrationResult.InvalidChallenge,
            [RegistrationStatus.RateLimited] = RegistrationResult.RateLimited,
            [RegistrationStatus.DeliveryFailed] = RegistrationResult.DeliveryFailed,
            [RegistrationStatus.Unavailable] = RegistrationResult.Unavailable
        };
    private readonly RegistrationVerificationService _verification;
    private readonly AuthenticationRequestLimiter _limiter;
    private readonly ILogger<RegistrationGrpcService> _logger;

    public RegistrationGrpcService(RegistrationVerificationService verification,
        AuthenticationRequestLimiter limiter, ILogger<RegistrationGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(verification);
        ArgumentNullException.ThrowIfNull(limiter);
        ArgumentNullException.ThrowIfNull(logger);
        _verification = verification;
        _limiter = limiter;
        _logger = logger;
    }

    private async Task<RegisterAccountResponse> ExecuteAsync(
        Func<Task<RegistrationVerificationResult>> operation, ServerCallContext context,
        bool enforceRateLimit = true)
    {
        string address = context.GetHttpContext().Connection.RemoteIpAddress?.ToString()
            ?? "unknown";
        if (enforceRateLimit && !_limiter.TryAcquireRegistration(address))
        {
            return new RegisterAccountResponse { Result = RegistrationResult.RateLimited };
        }
        try
        {
            RegistrationVerificationResult outcome = await operation();
            return new RegisterAccountResponse
            {
                Result = MapStatus(outcome.Status),
                RegistrationToken = outcome.Token,
                CodeExpiresAtUnixSeconds = GetExpiry(outcome.ExpiresAt)
            };
        }
        catch (OperationCanceledException)
        {
            throw new RpcException(new Status(StatusCode.Cancelled,
                "The registration operation was not confirmed."));
        }
        catch (SqlException exception)
        {
            throw CreateDatabaseFailure(exception, context);
        }
        catch (DbUpdateException exception)
        {
            throw CreateDatabaseFailure(exception, context);
        }
        catch (InvalidOperationException exception)
            when (DatabaseConnectionSettings.IsOperationFailure(exception))
        {
            throw CreateDatabaseFailure(exception, context);
        }
    }

    private RpcException CreateDatabaseFailure(Exception exception, ServerCallContext context)
    {
        DatabaseConnectionSettings.ReportOperationFailure(exception, _logger, context.Method);
        return new RpcException(new Status(StatusCode.Unavailable,
            DatabaseConnectionSettings.OperationFailureMessage), new Metadata
            {
                { GrpcFailureCodes.TrailerKey, GrpcFailureCodes.ServerUnavailable }
            });
    }

    private static long GetExpiry(DateTime? expiresAt)
    {
        if (expiresAt is DateTime expiry)
        {
            return new DateTimeOffset(expiry, TimeSpan.Zero).ToUnixTimeSeconds();
        }
        return 0;
    }

    private static RegistrationResult MapStatus(RegistrationStatus status)
    {
        if (results.TryGetValue(status, out RegistrationResult result))
        {
            return result;
        }
        return RegistrationResult.Error;
    }

    private async Task<RegistrationVerificationResult> CancelAsync(string token,
        CancellationToken cancellationToken)
    {
        await _verification.CancelAsync(token, cancellationToken);
        return new RegistrationVerificationResult(RegistrationStatus.InvalidChallenge);
    }

    public override async Task<RegisterAccountResponse> RegisterAccount(
        RegisterAccountRequest registration, ServerCallContext context)
    {
        var command = new RegisterAccountCommand
        {
            UserName = registration.UserName,
            Email = registration.Email,
            Password = registration.Password,
            PasswordConfirmation = registration.PasswordConfirmation,
            CultureName = registration.CultureName
        };
        try
        {
            return await ExecuteAsync(() => _verification.BeginAsync(command,
                context.CancellationToken), context);
        }
        finally
        {
            registration.Password = string.Empty;
            registration.PasswordConfirmation = string.Empty;
            command.Password = string.Empty;
            command.PasswordConfirmation = string.Empty;
        }
    }

    public override async Task<RegisterAccountResponse> ConfirmRegistration(
        ConfirmRegistrationRequest confirmation, ServerCallContext context)
    {
        try
        {
            return await ExecuteAsync(() => _verification.ConfirmAsync(
                confirmation.RegistrationToken, confirmation.Code, context.CancellationToken),
                context);
        }
        finally
        {
            confirmation.Code = string.Empty;
            confirmation.RegistrationToken = string.Empty;
        }
    }

    public override Task<RegisterAccountResponse> ResendRegistrationCode(
        RegistrationChallengeRequest challenge, ServerCallContext context)
    {
        return ExecuteAsync(() => _verification.ResendAsync(challenge.RegistrationToken,
            challenge.CultureName, context.CancellationToken), context);
    }

    public override Task<RegisterAccountResponse> CancelRegistration(
        RegistrationChallengeRequest challenge, ServerCallContext context)
    {
        return ExecuteAsync(() => CancelAsync(challenge.RegistrationToken,
            context.CancellationToken), context, enforceRateLimit: false);
    }

}
