using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

using AtariGo.Contracts.Validation;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;

namespace AtariGo.Server.Features.Authentication.Application;

public sealed class RegistrationService : IRegistrationService
{
    private const int CheckConstraintError = 547;
    private const int DuplicateKeyError = 2601;
    private const int UniqueConstraintError = 2627;

    private readonly AtariGoDbContext _dbContext;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly RegistrationValidator _registrationValidator;
    private readonly ILogger<RegistrationService> _logger;
    private readonly TimeProvider _timeProvider;

    public RegistrationService(
        AtariGoDbContext dbContext,
        IPasswordHasher<User> passwordHasher,
        RegistrationValidator registrationValidator,
        ILogger<RegistrationService> logger,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ArgumentNullException.ThrowIfNull(registrationValidator);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _registrationValidator = registrationValidator;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public async Task<RegistrationPreparation> PrepareAsync(
        RegisterAccountCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        string userName = command.UserName?.Trim() ?? string.Empty;
        if (UserNameRules.IsReserved(userName))
        {
            return new RegistrationPreparation { Status = RegistrationStatus.ReservedUserName };
        }
        if (!_registrationValidator.IsValid(command))
        {
            return new RegistrationPreparation { Status = RegistrationStatus.Error };
        }

        string email = command.Email.Trim();
        RegistrationStatus? existingAccountStatus = await FindExistingAccountStatusAsync(
            userName,
            email,
            cancellationToken);

        if (existingAccountStatus.HasValue)
        {
            return new RegistrationPreparation { Status = existingAccountStatus.Value };
        }

        var identity = new User { UserName = userName, Email = email };
        return new RegistrationPreparation
        {
            Status = RegistrationStatus.Prepared,
            UserName = userName,
            Email = email,
            PasswordHash = _passwordHasher.HashPassword(identity, command.Password)
        };
    }

    public async Task<RegistrationStatus> RegisterAccountAsync(
        RegistrationPreparation preparedRegistration, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(preparedRegistration);
        if (preparedRegistration.Status != RegistrationStatus.Prepared
            || string.IsNullOrEmpty(preparedRegistration.PasswordHash))
        {
            return RegistrationStatus.Error;
        }
        RegistrationStatus? conflict = await FindExistingAccountStatusAsync(
            preparedRegistration.UserName, preparedRegistration.Email, cancellationToken);
        if (conflict.HasValue)
        {
            return conflict.Value;
        }
        User user = CreateUser(preparedRegistration);
        return await SaveNewUserAsync(user, cancellationToken);
    }

    private async Task<RegistrationStatus?> FindExistingAccountStatusAsync(
        string userName,
        string email,
        CancellationToken cancellationToken)
    {
        bool userNameExists = await _dbContext.Users.AnyAsync(
            user => user.UserName == userName,
            cancellationToken);
        if (userNameExists)
        {
            return RegistrationStatus.UsernameTaken;
        }

        bool emailExists = await _dbContext.Users.AnyAsync(
            user => user.Email == email,
            cancellationToken);
        return emailExists ? RegistrationStatus.EmailTaken : null;
    }

    private User CreateUser(RegistrationPreparation preparedRegistration)
    {
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        var user = new User
        {
            UserName = preparedRegistration.UserName,
            Email = preparedRegistration.Email,
            State = DatabaseValues.AccountStates.Active,
            RegistrationDate = now,
            Credential = new Credential { FailedAttempts = 0 },
            Profile = new AtariGo.Server.Data.Entities.Profile
            {
                AvatarId = DatabaseValues.AvatarIds.Default
            }
        };
        user.Credential!.PasswordHash = preparedRegistration.PasswordHash;
        return user;
    }

    private async Task<RegistrationStatus> SaveNewUserAsync(
        User user,
        CancellationToken cancellationToken)
    {
        try
        {
            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return RegistrationStatus.Success;
        }
        catch (DbUpdateException exception)
        {
            _dbContext.ChangeTracker.Clear();
            if (exception.InnerException is SqlException
                { Number: DuplicateKeyError or UniqueConstraintError })
            {
                _logger.LogInformation("Account registration found a concurrent duplicate.");
                return await FindExistingAccountStatusAsync(
                    user.UserName, user.Email, cancellationToken) ?? RegistrationStatus.Error;
            }
            if (exception.InnerException is SqlException { Number: CheckConstraintError } sql
                && sql.Message.Contains("CK_Users_UserName_NotGuest", StringComparison.Ordinal))
            {
                return RegistrationStatus.ReservedUserName;
            }
            throw;
        }
    }
}
