using System.Data.Common;

namespace AtariGo.Server.Tests.Features.Authentication.Transport.Credentials;

internal sealed class CredentialWriteFailureException : DbException
{
    public CredentialWriteFailureException() : base("Private test database detail.")
    {
    }
}
