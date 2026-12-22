using Grpc.Core;

using AtariGo.Contracts;
using AtariGo.Server.Infrastructure.Configuration;
using AtariGo.Server.Features.Authentication.Application;

namespace AtariGo.Server.Features.Authentication.Transport;

public sealed class RegistrationGrpcService : Registration.RegistrationBase
{
    private readonly IRegistrationService _registrationService;

    private readonly ILogger<RegistrationGrpcService> _logger;

    public RegistrationGrpcService(IRegistrationService registrationService,
        ILogger<RegistrationGrpcService> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
        ArgumentNullException.ThrowIfNull(registrationService);
        _registrationService = registrationService;
    }

    private static AtariGo.Contracts.RegistrationResult MapRegistrationStatus(
        RegistrationStatus status)
    {
        return status switch
        {
            RegistrationStatus.Success => AtariGo.Contracts.RegistrationResult.Success,
            RegistrationStatus.UsernameTaken => AtariGo.Contracts.RegistrationResult.UsernameTaken,
            RegistrationStatus.EmailTaken => AtariGo.Contracts.RegistrationResult.EmailTaken,
            RegistrationStatus.ReservedUserName =>
                AtariGo.Contracts.RegistrationResult.ReservedUserName,
            _ => AtariGo.Contracts.RegistrationResult.Error
        };
    }

    public override async Task<RegisterAccountResponse> RegisterAccount(
        RegisterAccountRequest request,
        ServerCallContext context)
    {
        var command = new RegisterAccountCommand
        {
            UserName = request.UserName,
            Email = request.Email,
            Password = request.Password,
            PasswordConfirmation = request.PasswordConfirmation
        };

        try
        {
            RegistrationStatus status = await _registrationService.RegisterAccountAsync(
                command, context.CancellationToken);
            return new RegisterAccountResponse { Result = MapRegistrationStatus(status) };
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
        finally
        {
            request.Password = string.Empty;
            request.PasswordConfirmation = string.Empty;
            command.Password = string.Empty;
            command.PasswordConfirmation = string.Empty;
        }
    }
}
