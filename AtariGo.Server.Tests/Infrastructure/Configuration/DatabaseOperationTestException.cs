using System.Data.Common;

namespace AtariGo.Server.Tests.Infrastructure.Configuration;

internal sealed class DatabaseOperationTestException : DbException
{
    public DatabaseOperationTestException() : base("PRIVATE_DATABASE_VALUE")
    {
    }
}
