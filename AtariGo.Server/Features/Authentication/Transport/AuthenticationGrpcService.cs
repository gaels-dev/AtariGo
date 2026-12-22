using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Infrastructure.Diagnostics;
using AtariGo.Server.Features.Authentication.Application;

namespace AtariGo.Server.Features.Authentication.Transport;

public sealed class AuthenticationGrpcService : AtariGo.Contracts.Authentication.AuthenticationBase
{
    private static readonly IReadOnlyDictionary<LoginStatus, LoginResult> loginResults =
        new Dictionary<LoginStatus, LoginResult>
        {
            [LoginStatus.Success] = LoginResult.Success,
            [LoginStatus.ChallengeRequired] = LoginResult.ChallengeRequired,
            [LoginStatus.AccountRestricted] = LoginResult.AccountRestricted,
            [LoginStatus.InvalidCode] = LoginResult.InvalidCode,
            [LoginStatus.CodeExpired] = LoginResult.CodeExpired,
            [LoginStatus.InvalidChallenge] = LoginResult.InvalidChallenge,
            [LoginStatus.TemporarilyLocked] = LoginResult.TemporarilyLocked,
            [LoginStatus.DeliveryFailed] = LoginResult.DeliveryFailed,
            [LoginStatus.RateLimited] = LoginResult.RateLimited,
            [LoginStatus.AlreadySignedIn] = LoginResult.AlreadySignedIn,
            [LoginStatus.Unavailable] = LoginResult.Unavailable
        };
    private readonly IAuthenticationService _authentication;
    private readonly AuthenticationRequestLimiter _limiter;
    private readonly ILogger<AuthenticationGrpcService> _logger;

    public AuthenticationGrpcService(IAuthenticationService authentication,
        AuthenticationRequestLimiter limiter, ILogger<AuthenticationGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(authentication);
        ArgumentNullException.ThrowIfNull(limiter);
        ArgumentNullException.ThrowIfNull(logger);
        _authentication = authentication;
        _limiter = limiter;
        _logger = logger;
    }

    private async Task<LoginResponse> ExecuteAsync(Func<Task<LoginOperationResult>> operation,
        ServerCallContext context)
    {
        try
        {
            string address = context.GetHttpContext().Connection.RemoteIpAddress?.ToString()
                ?? "unknown";
            if (!_limiter.TryAcquireLogin(address))
            {
                return new LoginResponse { Result = LoginResult.RateLimited };
            }
            try
            {
                LoginOperationResult result = await operation();
                _logger.LogInformation("Login operation {Operation} completed with {Status}.",
                    context.Method, result.Status);
                return CreateResponse(result);
            }
            catch (OperationCanceledException)
            {
                throw new RpcException(new Status(StatusCode.Cancelled,
                    "The login operation was not confirmed."));
            }
            catch (Exception exception) when (exception is InvalidOperationException
                && !DatabaseConnectionSettings.IsOperationFailure(exception))
            {
                ServerFailureDiagnostics.Report(_logger, exception, context.Method);
                throw new RpcException(new Status(StatusCode.Unavailable,
                    "The login operation was not confirmed."));
            }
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

    private static LoginResponse CreateResponse(LoginOperationResult result)
    {
        var response = new LoginResponse
        {
            Result = MapStatus(result.Status),
            ChallengeToken = result.ChallengeToken,
            MaskedEmail = result.MaskedEmail,
            RestrictionReason = result.RestrictionReason,
            CodeExpiresAtUnixSeconds = ToUnixSeconds(result.CodeExpiresAt),
            RetryAtUnixSeconds = ToUnixSeconds(result.RetryAt)
        };
        if (result.Status == LoginStatus.Success)
        {
            response.UserId = result.UserId;
            response.UserName = result.UserName;
            response.SessionToken = result.SessionToken;
        }
        return response;
    }

    private static long ToUnixSeconds(DateTime? value)
    {
        return value.HasValue
            ? new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc))
                .ToUnixTimeSeconds() : 0;
    }

    private static LoginResult MapStatus(LoginStatus status)
    {
        return loginResults.GetValueOrDefault(status, LoginResult.InvalidCredentials);
    }

    public override async Task<LoginResponse> Login(LoginRequest request, ServerCallContext context)
    {
        var command = new LoginCommand
        {
            Identifier = request.Identifier,
            Password = request.Password,
            CultureName = request.CultureName
        };
        try
        {
            return await ExecuteAsync(() => _authentication.LoginAsync(command,
                context.CancellationToken), context);
        }
        finally
        {
            request.Password = string.Empty;
            command.Password = string.Empty;
        }
    }

    public override async Task<LoginResponse> VerifyLoginCode(VerifyLoginCodeRequest request,
        ServerCallContext context)
    {
        try
        {
            return await ExecuteAsync(() => _authentication.VerifyAsync(
                new LoginCodeCommand(request.ChallengeToken, request.Code),
                context.CancellationToken), context);
        }
        finally
        {
            request.Code = string.Empty;
        }
    }

    public override Task<LoginResponse> ResendLoginCode(ResendLoginCodeRequest request,
        ServerCallContext context)
    {
        return ExecuteAsync(() => _authentication.ResendAsync(
            new LoginChallengeCommand(request.ChallengeToken, request.CultureName),
            context.CancellationToken), context);
    }

    public override async Task<CancelLoginResponse> CancelLogin(CancelLoginRequest request,
        ServerCallContext context)
    {
        await ExecuteAsync(async () =>
        {
            await _authentication.CancelAsync(request.ChallengeToken, context.CancellationToken);
            return new LoginOperationResult(LoginStatus.InvalidChallenge);
        }, context);
        return new CancelLoginResponse();
    }
}
