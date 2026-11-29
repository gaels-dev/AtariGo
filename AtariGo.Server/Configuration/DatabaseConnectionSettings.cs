using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

using AtariGo.Contracts;
using AtariGo.Server.Data;

namespace AtariGo.Server.Configuration
{
    public static class DatabaseConnectionSettings
    {
        public const string ConnectionName = "AtariGoConnection";
        private const int ProbeTimeoutSeconds = 10;

        public static async Task<string?> CheckDatabaseAsync(
            AtariGoDbContext context, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(context);
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(ProbeTimeoutSeconds));
            var settings = new SqlConnectionStringBuilder(context.Database.GetConnectionString())
            {
                ConnectTimeout = ProbeTimeoutSeconds,
                ConnectRetryCount = 0
            };
            await using var connection = new SqlConnection(settings.ConnectionString);
            try
            {
                await connection.OpenAsync(timeout.Token);
                HashSet<string> columns = await ReadColumnsAsync(connection, timeout.Token);
                return HasRequiredColumns(context, columns)
                    ? null : GrpcFailureCodes.DatabaseSchemaMissing;
            }
            catch (SqlException)
            {
                return GrpcFailureCodes.DatabaseUnavailable;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return GrpcFailureCodes.DatabaseUnavailable;
            }
        }

        public static bool Validate(IConfiguration configuration, ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            bool isValid = true;
            try
            {
                GetConnectionString(configuration);
            }
            catch (InvalidOperationException exception)
            {
                logger.LogError("Server configuration is invalid: {ConfigurationError}",
                    exception.Message);
                isValid = false;
            }

            return isValid;
        }

        public static string GetConnectionString(IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);

            string? connectionString = configuration.GetConnectionString(ConnectionName);
            if (string.IsNullOrWhiteSpace(connectionString) || connectionString.Trim() == "...")
            {
                throw new InvalidOperationException(
                    "Configure ConnectionStrings:AtariGoConnection in user secrets "
                        + "or the server environment before starting the server.");
            }

            SqlConnectionStringBuilder settings = ParseConnectionString(connectionString);
            if (string.IsNullOrWhiteSpace(settings.DataSource)
                || string.IsNullOrWhiteSpace(settings.InitialCatalog))
            {
                throw new InvalidOperationException(
                    "The SQL Server connection must specify both Server and Database.");
            }

            return connectionString;
        }

        private static async Task<HashSet<string>> ReadColumnsAsync(
            SqlConnection connection, CancellationToken cancellationToken)
        {
            const string sql = "SELECT TABLE_SCHEMA, TABLE_NAME, COLUMN_NAME "
                + "FROM INFORMATION_SCHEMA.COLUMNS";
            await using var command = new SqlCommand(sql, connection)
            {
                CommandTimeout = ProbeTimeoutSeconds
            };
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            HashSet<string> columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (await reader.ReadAsync(cancellationToken))
            {
                columns.Add($"{reader.GetString(0)}.{reader.GetString(1)}.{reader.GetString(2)}");
            }
            return columns;
        }

        private static bool HasRequiredColumns(AtariGoDbContext context, HashSet<string> columns)
        {
            foreach (IEntityType entity in context.Model.GetEntityTypes())
            {
                StoreObjectIdentifier table = StoreObjectIdentifier.Table(entity.GetTableName()!,
                    entity.GetSchema());
                foreach (IProperty property in entity.GetProperties())
                {
                    string? column = property.GetColumnName(table);
                    if (column is not null
                        && !columns.Contains($"{table.Schema ?? "dbo"}.{table.Name}.{column}"))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private static SqlConnectionStringBuilder ParseConnectionString(string connectionString)
        {
            try
            {
                return new SqlConnectionStringBuilder(connectionString);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException(
                    "The SQL Server connection string is invalid. "
                        + "Review the private configuration; its value has not been logged.",
                    exception);
            }
        }
    }
}
