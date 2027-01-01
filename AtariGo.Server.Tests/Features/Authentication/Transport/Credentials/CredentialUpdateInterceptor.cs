using System.Data.Common;

using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AtariGo.Server.Tests.Features.Authentication.Transport.Credentials;

internal sealed class CredentialUpdateInterceptor : DbCommandInterceptor
{
    public bool FailUpdate
    {
        get; set;
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (command.CommandText.Contains("UPDATE", StringComparison.Ordinal)
            && command.CommandText.Contains("[Credentials]", StringComparison.Ordinal))
        {
            if (FailUpdate)
            {
                throw new CredentialWriteFailureException();
            }
        }
        return ValueTask.FromResult(result);
    }
}
