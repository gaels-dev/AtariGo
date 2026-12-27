using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using AtariGo.Contracts.Validation;
using AtariGo.Server.Features.Sessions.Application;
using AtariGo.Server.Data;
using AtariGo.Server.Data.Entities;
using AtariGo.Server.Features.Authentication.Application;
using AtariGo.Server.Features.Authentication.Application.PasswordRecovery;

namespace AtariGo.Server.Features.Authentication.Application.Credentials;

public sealed class CredentialsService : ICredentialsService
{
    private const string HashComparisonCollation = "Latin1_General_100_BIN2";

    private readonly AtariGoDbContext _dbContext;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly TimeProvider _timeProvider;
    private readonly RecoverySessionRevoker _revoker;

    public CredentialsService(AtariGoDbContext dbContext, IPasswordHasher<User> passwordHasher,
        TimeProvider timeProvider, RecoverySessionRevoker revoker)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(passwordHasher);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(revoker);
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _timeProvider = timeProvider;
        _revoker = revoker;
    }

    public async Task<ChangePasswordResult> ChangePasswordAsync(SessionIdentity identity,
        ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(identity);
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.CurrentPassword);
        ArgumentNullException.ThrowIfNull(command.NewPassword);
        ArgumentNullException.ThrowIfNull(command.Confirmation);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(identity.UserId);
        await using IDbContextTransaction transaction = await _dbContext.Database
            .BeginTransactionAsync(cancellationToken);
        var accounts = new AccountCredentialStore(_dbContext);
        User? user = await accounts.LockAccountAsync(identity.UserId, cancellationToken);
        if (user?.Credential is null || user.State != DatabaseValues.AccountStates.Active)
        {
            return ChangePasswordResult.AccountUnavailable;
        }
        if (!VerifyCurrentPassword(user, command.CurrentPassword))
        {
            return ChangePasswordResult.IncorrectCurrentPassword;
        }
        if (!PasswordPolicy.IsValid(command.NewPassword))
        {
            return ChangePasswordResult.InvalidNewPassword;
        }
        if (!string.Equals(command.NewPassword, command.Confirmation, StringComparison.Ordinal))
        {
            return ChangePasswordResult.ConfirmationMismatch;
        }
        ChangePasswordResult result = await UpdateCredentialAsync(user, command.NewPassword,
            cancellationToken);
        if (result != ChangePasswordResult.Changed)
        {
            return result;
        }
        List<long> sessionIds = await _revoker.RevokeSessionsAsync(_dbContext, identity.UserId,
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await _revoker.DisconnectAsync(identity.UserId, sessionIds, passwordChanged: true);
        return result;
    }

    private bool VerifyCurrentPassword(User user, string password)
    {
        if (!PasswordPolicy.HasValidUnicode(password))
        {
            return false;
        }
        PasswordVerificationResult result;
        try
        {
            result = _passwordHasher.VerifyHashedPassword(user,
                user.Credential!.PasswordHash, password);
        }
        catch (FormatException)
        {
            result = PasswordVerificationResult.Failed;
        }
        return result != PasswordVerificationResult.Failed;
    }

    private async Task<ChangePasswordResult> UpdateCredentialAsync(User user, string newPassword,
        CancellationToken cancellationToken)
    {
        string originalHash = user.Credential!.PasswordHash;
        string newHash = _passwordHasher.HashPassword(user, newPassword);
        DateTime changedAt = _timeProvider.GetUtcNow().UtcDateTime;
        int updated = await _dbContext.Credentials
            .Where(credential => credential.UserId == user.UserId
                && EF.Functions.Collate(credential.PasswordHash, HashComparisonCollation)
                    == originalHash)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(credential => credential.PasswordHash, newHash)
                .SetProperty(credential => credential.PasswordChangedAt, changedAt),
                cancellationToken);
        if (updated > 0)
        {
            await _dbContext.AuthenticationCodes.Where(code => code.UserId == user.UserId
                && code.CodeType == LoginVerificationOptions.Purpose && code.UsedAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(code => code.UsedAt, changedAt),
                    cancellationToken);
        }
        return updated > 0 ? ChangePasswordResult.Changed : ChangePasswordResult.CredentialChanged;
    }
}
